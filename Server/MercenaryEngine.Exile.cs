using System.Runtime.CompilerServices;
using static BalanceStudio.InGameText;

namespace BalanceStudio;

public sealed partial class MercenaryEngine
{
    IDisposable? _exileCommand;
    readonly ConditionalWeakTable<Player, Choice> _choices = new();
    // A natural run is placed once per area. Replaying the event, even with a new DTO, must not spend another charge.
    readonly ConditionalWeakTable<GameArea, HashSet<string>> _naturalRuns = new();
    readonly SemaphoreSlim[] _rosterLocks = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
    SemaphoreSlim Gate(string name) => _rosterLocks[StringComparer.OrdinalIgnoreCase.GetHashCode(name) & 63];

    internal sealed record Choice(GameArea Area, MercenaryEncounterInfo Offer, MercenaryExiledAttribute[] Roster,
        byte? Replace, int Duration, long Until, string? OfferId = null);
    internal static bool ExileConflict => Program.ServerMods.IsLoaded("mercenaries326");
    internal static bool ExileApiPresent => GameEvents.MercenaryEncounterInspect.Any && GameEvents.MercenaryEncounterAction.Any
        && GameEvents.MercenaryExiledAttributesRead.Any && GameEvents.MercenaryExiledAttributesWrite.Any;
    static bool HasRoster(Player player) => ExileApiPresent && GameEvents.MercenaryExiledAttributesRead.Subscribers(player).Any()
        && GameEvents.MercenaryExiledAttributesWrite.Subscribers(player).Any()
        && GameEvents.MercenaryEncounterInspect.Subscribers(player).Any() && GameEvents.MercenaryEncounterAction.Subscribers(player).Any();

    // MercenaryGear.Attributes maps Str+Dex+Int to zero. A missing choice is null, never zero.
    static readonly string[] Masks = ["Str+Dex+Int", "Str", "Dex", "Str+Dex", "Int", "Str+Int", "Dex+Int"];
    static string Mask(byte value) => $"{value} ({Masks[value]})";
    internal static bool ValidRoster(IReadOnlyList<MercenaryExiledAttribute> list) =>
        list.Count <= 3 && list.All(x => x.AttributeMask < Masks.Length && x.RemainingEncounters > 0)
        && list.Select(x => x.AttributeMask).Distinct().Count() == list.Count;

    internal static MercenaryExiledAttribute[]? Victory(IReadOnlyList<MercenaryExiledAttribute> list,
        byte mask, byte? replace, int duration)
    {
        if (!ValidRoster(list) || mask >= Masks.Length || duration is < 1 or > MercenaryConfig.MaxExileDuration) return null;
        var next = list.ToList();
        int index = next.FindIndex(x => x.AttributeMask == mask);
        if (index < 0 && list.Count == 3)
        {
            index = next.FindIndex(x => x.AttributeMask == replace);
            if (index < 0) return null;
        }
        else if (replace.HasValue) return null;
        var pair = new MercenaryExiledAttribute(mask, (byte)duration);
        if (index < 0) next.Add(pair);
        else next[index] = pair;
        return [.. next];
    }

    internal static void ExcludeActive(EncounterSpawnRequest request, IReadOnlyList<MercenaryExiledAttribute> list)
    {
        if (!ValidRoster(list)) return;
        foreach (var pair in list) request.ExcludeAttributeMask(pair.AttributeMask);
    }

    internal static MercenaryExiledAttribute[] Advance(IReadOnlyList<MercenaryExiledAttribute> list) =>
        [.. list.Where(x => x.RemainingEncounters > 1)
            .Select(x => new MercenaryExiledAttribute(x.AttributeMask, (byte)(x.RemainingEncounters - 1)))];

    static string Status(IReadOnlyList<MercenaryExiledAttribute> list) => list.Count == 0
        ? L("Нет активных изгнаний.", "No active exiles.")
        : L("Осталось встреч · ", "Encounters left · ") + string.Join(", ", list.Select(x => $"{Mask(x.AttributeMask)} ×{x.RemainingEncounters}"));

    internal static bool Eligible(MercenaryEncounterInfo? offer, string name, string area, uint gold) =>
        offer is { Stage: MercenaryEncounterStage.Talk, AttributeMask: <= 6, WagerCost: >= 10 }
        && !string.IsNullOrWhiteSpace(name) && string.Equals(offer.OwnerName, name, StringComparison.OrdinalIgnoreCase)
        && offer.AreaId == area && gold >= offer.WagerCost;

    static bool Ready(Player p) => !p.Closed && !p.LeavingArea && p.Connection.PlayerSent && !p.RageRetired
        && !string.IsNullOrWhiteSpace(p.Character.Name);

    async Task ExileCommand(Player player, string[] args)
    {
        if (IsDisposed || !Ready(player)) return;
        var gate = Gate(player.Character.Name!);
        await gate.WaitAsync();
        string message;
        try { message = await HandleExile(player, args); }
        finally { gate.Release(); }
        if (!IsDisposed && Ready(player)) await Program.PlayerOf(player).Tell(message);
    }

    internal async Task<string> HandleExile(Player player, string[] args)
    {
        if (!Ready(player) || IsDisposed) return L("Игрок недоступен.", "Player unavailable.");
        if (ExileConflict) return L("Изгнания BS приостановлены · mercenaries326.", "BS exiles paused · mercenaries326.");
        if (!HasRoster(player)) return L("Модуль Mercenary недоступен.", "Mercenary module unavailable.");
        var list = GameEvents.GetMercenaryExiledAttributes(player);
        if (!ValidRoster(list)) return L("Некорректный список изгнаний.", "Invalid exile roster.");
        if (Volatile.Read(ref _activeConfig) is not { ExileDuel: true } cfg)
            return L("Изгнания на паузе. ", "Exiles paused. ") + Status(list);
        if (args is [] or ["status"]) return Status(list) + " · /bs_merc exile";
        bool confirm = args is ["confirm"];
        byte? replace = null;
        if (args is ["exile", "replace", var raw] && byte.TryParse(raw, out byte mask) && mask < Masks.Length) replace = mask;
        else if (!confirm && args is not ["exile"]) return "/bs_merc status | exile [replace 0–6] | confirm";

        var current = GameEvents.InspectMercenaryEncounter(player);
        if (current == null || player.PlayerLife == 0 || !Eligible(current, player.Character.Name!, player.Layout.Id, uint.MaxValue))
            return L("Начните разговор с наёмником своей встречи.", "Talk to the mercenary in your own encounter.");
        if (Game.PersonalStashOf(player).Gold < current.WagerCost)
            return L("Недостаточно золота · ", "Insufficient gold · ") + current.WagerCost;

        if (!confirm)
        {
            _choices.Remove(player);
            if (Victory(list, current.AttributeMask, replace, cfg.ExileDuration) is null)
                return Status(list) + L(" · выберите действующую маску для замены или уберите замену", " · choose a current mask or omit replacement")
                    + " · /bs_merc exile replace <0–6>";
            _choices.Add(player, new(player.Area, current, [.. list], replace, cfg.ExileDuration, Environment.TickCount64 + 30000));
            return L("Изгнать ", "Exile ") + Mask(current.AttributeMask)
                + (replace is byte old ? L(" вместо ", " replacing ") + Mask(old) : "")
                + L($" на {cfg.ExileDuration} встреч. Ставка {current.WagerCost} золота. ",
                    $" for {cfg.ExileDuration} encounters. Wager {current.WagerCost} gold. ") + "/bs_merc confirm";
        }
        if (!_choices.TryGetValue(player, out var choice) || choice.OfferId != null
            || !Matches(choice, player.Area, current, list, cfg.ExileDuration, Environment.TickCount64)
            || !ReferenceEquals(cfg, Volatile.Read(ref _activeConfig)) || ExileConflict)
            return L("Выбор устарел. Повторите /bs_merc exile.", "Selection expired. Repeat /bs_merc exile.");
        var pending = choice with { OfferId = "bs.exile." + Guid.NewGuid().ToString("N") };
        _choices.AddOrUpdate(player, pending);
        var request = new MercenaryEncounterRequest(player, MercenaryEncounterOfferKind.Custom)
        {
            CustomOfferId = pending.OfferId, CustomWinVoiceEvent = "Banish", JoinImmediately = false
        };
        var result = await GameEvents.RequestMercenaryEncounterAction(request);
        if (result == MercenaryEncounterActionResult.Accepted) return L("Дуэль начата.", "Duel started.");
        _choices.Remove(player);
        return L("Ядро отклонило дуэль. Проверьте встречу и золото.", "Duel declined. Check the encounter and gold.");
    }

    internal static bool Matches(Choice choice, GameArea area, MercenaryEncounterInfo offer,
        IReadOnlyList<MercenaryExiledAttribute> list, int duration, long now) =>
        ReferenceEquals(choice.Area, area) && choice.Until >= now && choice.Offer == offer && choice.Duration == duration
        && choice.Roster.SequenceEqual(list);

    internal static bool SameDuel(Choice choice, MercenaryDuelOutcome outcome) =>
        outcome.OfferKind == MercenaryEncounterOfferKind.Custom && choice.OfferId != null && outcome.CustomOfferId == choice.OfferId
        && choice.Offer.AttributeMask == outcome.AttributeMask && choice.Offer.AreaId == outcome.AreaId
        && choice.Offer.ClassRow == outcome.ClassRow && choice.Offer.BuildRow == outcome.BuildRow && choice.Offer.Level == outcome.Level;

    async Task ResolveExile(MercenaryDuelOutcome outcome)
    {
        var player = outcome.Player;
        if (player.Character.Name is not { Length: > 0 } name) return;
        var gate = Gate(name);
        await gate.WaitAsync();
        try
        {
            if (!_choices.TryGetValue(player, out var choice) || !SameDuel(choice, outcome)) return;
            _choices.Remove(player);
            if (!outcome.Won || !ReferenceEquals(choice.Area, player.Area)
                || !string.Equals(choice.Offer.OwnerName, name, StringComparison.OrdinalIgnoreCase) || !CanWrite(player)) return;
            var list = GameEvents.GetMercenaryExiledAttributes(player);
            if (!choice.Roster.SequenceEqual(list) || Victory(list, outcome.AttributeMask, choice.Replace, choice.Duration) is not { } next)
            {
                _log("[mercenary] Exile selection is stale. Roster unchanged.");
                return;
            }
            await SaveExiles(player, next);
        }
        finally { gate.Release(); }
    }

    bool CanWrite(Player player) => !IsDisposed && Volatile.Read(ref _activeConfig)?.ExileDuel == true
        && !ExileConflict && HasRoster(player);

    internal bool FirstNatural(GameArea area, string name, MercenaryEncounterInfo info)
    {
        if (info.IsWarrantCall || info.Stage != MercenaryEncounterStage.Met || !string.Equals(info.OwnerName, name, StringComparison.OrdinalIgnoreCase))
            return false;
        var seen = _naturalRuns.GetValue(area, static _ => new(StringComparer.OrdinalIgnoreCase));
        lock (seen) return seen.Add(name);
    }

    async Task AdvanceExiles(Player player, MercenaryEncounterInfo info)
    {
        if (player.Character.Name is not { Length: > 0 } name || info.AreaId != player.Layout.Id
            || !FirstNatural(player.Area, name, info)) return;
        var gate = Gate(name);
        await gate.WaitAsync();
        try
        {
            if (!CanWrite(player)) return;
            var list = GameEvents.GetMercenaryExiledAttributes(player);
            if (list.Count == 0 || !ValidRoster(list)) return;
            if (list.Any(x => x.AttributeMask == info.AttributeMask))
                _log("[mercenary] Excluded attribute rolled. The core can fall back to the full pool when no candidates remain.");
            await SaveExiles(player, Advance(list));
        }
        finally { gate.Release(); }
    }

    async Task SaveExiles(Player player, MercenaryExiledAttribute[] next)
    {
        if (!CanWrite(player)) return;
        if (!await GameEvents.SetMercenaryExiledAttributes(player, next)
            || !GameEvents.GetMercenaryExiledAttributes(player).SequenceEqual(next))
        {
            _log("[mercenary] Exile roster write could not be confirmed.");
            if (Ready(player)) await Program.PlayerOf(player).Tell(L("Не удалось подтвердить запись изгнаний.", "Could not confirm the exile roster update."));
        }
    }
}
