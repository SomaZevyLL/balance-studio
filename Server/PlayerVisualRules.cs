using System.Globalization;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>Per-character visual choices. Neither rule changes a base class, map item or hideout device.</summary>
internal sealed class PlayerVisualRules(BalanceStudioState state, Action<string> log) : IDisposable
{
    internal const string ModelKey = "balance-studio:visual-class";
    internal const string CounterKey = "balance-studio:killcounter-off";
    static readonly string[] ModelNames = ["Marauder", "Witch", "Scion", "Ranger", "Duelist", "Shadow", "Templar"];
    static readonly string[] ModelNamesRu = ["Дикарь", "Ведьма", "Дворянка", "Охотница", "Гладиатор", "Бандит", "Жрец"];
    readonly object _gate = new();
    string _owner = "";
    IDisposable? _counter, _counterCommand, _model, _modelCommand;
    volatile CharacterModelConfig? _models;
    volatile ConvenienceConfig? _counters;
    volatile bool _disposed;

    internal void Register(string owner)
    {
        lock (_gate)
        {
            if (_disposed || _owner.Length != 0) return;
            _owner = owner;
            state.CosmeticsChanged += SyncModels;
            state.ConvenienceChanged += SyncCounters;
            SyncModels();
            SyncCounters();
        }
    }

    void SyncCounters()
    {
        lock (_gate)
        {
            if (_disposed) return;
            var next = state.Current.EffectiveConvenience;
            var old = _counters;
            if (old is null && !next.UniversalMapKillCounter) return;
            if (next.UniversalMapKillCounter && old is not null && old.LargeMapKillCounter == next.LargeMapKillCounter
                && old.AllowKillCounterCommand == next.AllowKillCounterCommand) return;
            _counters = next.UniversalMapKillCounter ? next : null;
            bool command = _counters?.AllowKillCounterCommand == true;
            bool changed = command != (_counterCommand is not null);
            if (_counters is not null) _counter ??= GameEvents.PlayerEntered.Add(_owner, OnCounterEntered);
            else Interlocked.Exchange(ref _counter, null)?.Dispose();
            if (command) _counterCommand ??= GameEvents.Command(_owner, "killcounter", "/killcounter on|off", CounterCommand, "on", "off");
            else Interlocked.Exchange(ref _counterCommand, null)?.Dispose();
            PlayerRuleRefresh.Online(p =>
            {
                if (changed) Program.ForgetCommands(p);
                return SyncMap(p);
            }, log);
        }
    }

    internal static int CounterType(ConvenienceConfig c) => c.LargeMapKillCounter ? 57 : 56;

    static bool WantsCounter(ConvenienceConfig c, string character) => !c.AllowKillCounterCommand
        || !Saves.IsOpen || string.IsNullOrWhiteSpace(character) || CharacterSaves.ModuleData(character, CounterKey) != "1";

    // PlayerEntered runs after PlayerSent. AreaStats belongs to the instance and
    // is shared by every party member (including copies made for a Mirage).
    internal Task OnCounterEntered(Player player) =>
        _disposed || _counters is null ? Task.CompletedTask : SyncMap(player);

    internal byte[]? CounterPacket(Player p)
    {
        if (p.Closed || p.LeavingArea || !p.Connection.PlayerSent || Game.IsNonCombatHub(p)) return null;
        var map = Game.MapRunOf(p);
        var stats = p.Instance?.KeptAreaStats;
        if (map is null && (stats is null || stats.GetValueOrDefault(Stat.MapTier) <= 0
            || !MirageRestoredEngine.IsRecreatedMirageStats(stats))) return null;
        int original = stats?.GetValueOrDefault(Stat.MapDeviceType, map?.MapDeviceType ?? 0) ?? map?.MapDeviceType ?? 0;
        var cfg = _counters;
        int device = cfg is not null && WantsCounter(cfg, Program.CharacterName(p)) ? CounterType(cfg) : original;
        return InstanceProtocol.AreaStatUpdate((ushort)Stat.MapDeviceType, device);
    }

    Task SyncMap(Player p) => CounterPacket(p) is { } bytes
        ? Program.Send(p, bytes, "map kill counter") : Task.CompletedTask;

    static string L(string ru, string en) => InGameText.L(InGameText.IsRu, ru, en);

    async Task CounterCommand(Player p, string[] args)
    {
        if (_disposed || _counters is not { AllowKillCounterCommand: true } || p.Closed || !Saves.IsOpen) return;
        var who = Program.PlayerOf(p);
        string? arg = args.Length == 1 ? args[0].ToLowerInvariant() : null;
        if (arg is not ("on" or "off"))
        {
            await who.Tell(L("Счётчик на картах: /killcounter on|off", "Map counter: /killcounter on|off"));
            return;
        }
        var data = Program.WorldOf(p).CharacterData;
        if (arg == "off") data.Change(CounterKey, _ => "1");
        else data.Remove(CounterKey);
        await SyncMap(p);
        await who.Tell(arg == "on"
            ? L("Счётчик убийств на картах включён.", "Map kill counter enabled.")
            : L("На картах восстановлен исходный тип устройства.", "Maps now use the original device type."));
    }

    void SyncModels()
    {
        lock (_gate)
        {
            if (_disposed) return;
            var cfg = state.Current.Cosmetics.CharacterModel;
            var old = _models;
            if (!cfg.Enabled && old is null || old == cfg) return;
            _models = cfg.Enabled ? cfg : null;
            bool command = _models?.AllowPlayerCommand == true;
            bool changed = command != (_modelCommand is not null);
            if (_models is not null) _model ??= GameEvents.PlayerVisualClassRow.Add(_owner, VisualClass);
            else Interlocked.Exchange(ref _model, null)?.Dispose();
            if (command) _modelCommand ??= GameEvents.Command(_owner, "model", "/model 0..6|class|default|reset", ModelCommand);
            else Interlocked.Exchange(ref _modelCommand, null)?.Dispose();
            PlayerRuleRefresh.Online(async p =>
            {
                if (changed) Program.ForgetCommands(p);
                if (!_disposed && cfg.InstantReloadInHub) await TryReload(p);
            }, log);
        }
    }

    internal static int? ParseModel(string? value)
    {
        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int row))
            return row is >= 0 and <= 6 ? row : null;
        for (int i = 0; i < ModelNames.Length; i++)
            if (string.Equals(value, ModelNames[i], StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, ModelNamesRu[i], StringComparison.OrdinalIgnoreCase)) return i;
        return null;
    }

    internal int? VisualClass(Player p, int previous)
    {
        if (_disposed || _models is not { } cfg) return null;
        if (!cfg.AllowPlayerCommand || !Saves.IsOpen || string.IsNullOrWhiteSpace(p.Character.Name)) return cfg.DefaultModel;
        var choice = CharacterSaves.ModuleData(p.Character.Name, ModelKey);
        if (choice == "default") return null;
        return ParseModel(choice) ?? cfg.DefaultModel;
    }

    internal static bool SafeHub(Player p) => !p.Closed && !p.LeavingArea && p.PendingTransfer is null
        && p.Connection.PlayerSent && p.InstanceNumber != 0 && p.PlayerLife > 0 && !p.Paused
        && !Game.HardcoreProgressBlocked(p) && Game.MapRunOf(p) is null && Game.IsNonCombatHub(p);

    internal (int? Choice, int Resolved) ModelStatus(Player p) =>
        (VisualClass(p, p.Character.ClassRow), GameEvents.ResolvePlayerVisualClassRow(p));

    static string ModelSummary((int? Choice, int Resolved) status)
    {
        var names = InGameText.IsRu ? ModelNamesRu : ModelNames;
        string Row(int row) => row >= 0 && row < names.Length ? $"{row} {names[row]}" : $"#{row}";
        string local = status.Choice is int row ? Row(row) : L("без подмены", "no override");
        return $"BS · {local} · " + L("Результат сервера · ", "Server result · ") + Row(status.Resolved);
    }

    static async Task<bool> TryReload(Player p, int? resolved = null)
    {
        if (!SafeHub(p) || Game.WornMorph(p) is not null || p.ResolvedVisualClassRow == (resolved ?? GameEvents.ResolvePlayerVisualClassRow(p))) return false;
        await Game.ChangeArea(p, Game.SameInstanceReload(p), "balance-studio model");
        return p.PendingTransfer is not null || p.LeavingArea;
    }

    async Task ModelCommand(Player p, string[] args)
    {
        if (_disposed || _models is not { AllowPlayerCommand: true } cfg || p.Closed || !Saves.IsOpen) return;
        var who = Program.PlayerOf(p);
        string arg = args.Length == 1 ? args[0].Trim().ToLowerInvariant() : "";
        var data = Program.WorldOf(p).CharacterData;
        if (arg == "reset") data.Remove(ModelKey);
        else if (arg == "default") data.Change(ModelKey, _ => "default");
        else if (ParseModel(arg) is int row) data.Change(ModelKey, _ => row.ToString(CultureInfo.InvariantCulture));
        else
        {
            var names = InGameText.IsRu ? ModelNamesRu : ModelNames;
            await who.Tell("/model " + string.Join(", ", names.Select((name, i) => $"{i} {name}"))
                + L(" · default — снять подмену BS, другие моды могут менять модель · reset — настройка BS",
                    " · default skips BS, other mods may still change the model · reset follows BS settings")
                + " · " + ModelSummary(ModelStatus(p)));
            return;
        }
        var status = ModelStatus(p);
        await who.Tell(ModelSummary(status) + (Game.WornMorph(p) is not null
            ? L(". Снимите облик и смените зону.", ". Remove the morph and change areas.")
            : L(". Вступит в силу при загрузке зоны.", ". Applies on area load.")));
        if (!p.Closed && cfg.InstantReloadInHub) await TryReload(p, status.Resolved);
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            state.CosmeticsChanged -= SyncModels;
            state.ConvenienceChanged -= SyncCounters;
            bool map = _counters is not null, commands = _modelCommand is not null || _counterCommand is not null;
            _models = null;
            _counters = null;
            _modelCommand?.Dispose();
            _counterCommand?.Dispose();
            _model?.Dispose();
            _counter?.Dispose();
            if (map || commands) PlayerRuleRefresh.Online(p =>
            {
                if (commands) Program.ForgetCommands(p);
                return map ? SyncMap(p) : Task.CompletedTask;
            }, log);
        }
    }
}
