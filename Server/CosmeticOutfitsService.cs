using System.Security.Cryptography;
using GameServer.Core.Protocol.Instance;
using static BalanceStudio.InGameText;

namespace BalanceStudio;

internal sealed partial class CosmeticOutfitsService : IDisposable
{
    internal sealed record Row(string Name, int Count);
    internal sealed record Result(string Status, Row[]? Rows = null, Detail[]? Pieces = null, string? Code = null,
        string? Character = null, long? RemainingMs = null);
    sealed record Owner(WeakReference<Player> Player, string Account, string Name, Guid Id, string? League, long Until)
    {
        internal bool Matches(Player p) => Player.TryGetTarget(out var who) && ReferenceEquals(p, who)
            && p.Character.Account == Account && p.Character.Name == Name && p.Character.Id == Id && p.Character.League == League
            && Ready(p) && Environment.TickCount64 < Until;
    }

    readonly BalanceStudioState state;
    readonly FeatureConflict conflict;
    readonly string mod;
    readonly object gate = new();
    readonly Dictionary<string, Owner> pins = [], sessions = [];
    readonly HashSet<Guid> busy = [];
    IDisposable? command, leave;
    volatile bool disposed;
    const string Usage = "/outfit list | link | save <name> | preview <name> | wear <name> | export <name> | import <name> <code> | delete <name>";

    internal CosmeticOutfitsService(BalanceStudioState state, string mod)
    {
        this.state = state;
        this.mod = mod;
        conflict = new(mod, CosmeticOutfitsConfig.Donor, Sync);
        state.OutfitsChanged += Sync;
        Sync();
    }

    internal bool Enabled => !disposed && state.Current.EffectiveOutfits.Enabled && !conflict.Active;
    static bool Ready(Player p) => !p.Closed && !p.LeavingArea && p.Connection.PlayerSent && p.Character.Id is Guid id && id != Guid.Empty
        && !string.IsNullOrWhiteSpace(p.Character.Account) && !string.IsNullOrWhiteSpace(p.Character.Name);

    void Sync()
    {
        lock (gate)
        {
            pins.Clear();
            sessions.Clear();
            conflict.Watch(!disposed && state.Current.EffectiveOutfits.Enabled);
            if (Enabled)
            {
                command ??= GameEvents.Command(mod, "outfit", Usage, Chat);
                leave ??= GameEvents.PlayerLeaving.Add(mod, (player, _) =>
                {
                    lock (gate) Prune(player);
                    return Task.CompletedTask;
                });
            }
            else
            {
                command?.Dispose();
                command = null;
                leave?.Dispose();
                leave = null;
            }
        }
    }

    void Prune(Player? revoke = null)
    {
        void Clear(Dictionary<string, Owner> table)
        {
            foreach (var (key, owner) in table)
                if (!owner.Player.TryGetTarget(out var p) || ReferenceEquals(p, revoke) || !owner.Matches(p)) table.Remove(key);
        }
        Clear(pins);
        Clear(sessions);
    }

    // A local administrator session alone cannot claim another player's wardrobe.
    internal string Issue(Player player)
    {
        lock (gate)
        {
            if (!Enabled || !Ready(player)) throw new Rejected("player");
            Prune(player);
            if (pins.Count >= 512) throw new Rejected("busy");
            string pin = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
            pins.Add(pin, new(new(player), player.Character.Account!, player.Character.Name!, player.Character.Id.GetValueOrDefault(),
                player.Character.League, Environment.TickCount64 + 90000));
            return pin;
        }
    }

    internal Player? Resolve(InspectEngine.Session session, string? pin = null)
    {
        lock (gate)
        {
            if (!Enabled || !session.Valid()) throw new Rejected("forbidden");
            Prune();
            if (pin != null)
            {
                if (pin.Length != 16 || !pins.Remove(pin.ToUpperInvariant(), out var owner)) throw new Rejected("link");
                sessions[session.Id] = owner with { Until = Math.Min(session.ExpiresAt, Environment.TickCount64 + 300000) };
            }
            return sessions.TryGetValue(session.Id, out var target) && target.Player.TryGetTarget(out var p) ? p : null;
        }
    }

    internal async Task<Result> Browser(InspectEngine.Session session, string action, string name, string code)
    {
        if (action == "unlink")
        {
            lock (gate) sessions.Remove(session.Id);
            return new("unlinked");
        }
        var player = Resolve(session, action == "link" ? code : null);
        if (player == null) return action == "list" ? new("unlinked") : throw new Rejected("link");
        var result = await Run(player, action == "link" ? "list" : action, name, code, session);
        lock (gate)
        {
            if (!session.Valid() || !sessions.TryGetValue(session.Id, out var binding) || !binding.Matches(player))
                throw new Rejected("forbidden");
            return result with { RemainingMs = binding.Until - Environment.TickCount64 };
        }
    }

    async Task<Result> Run(Player player, string action, string name, string code, InspectEngine.Session? session)
    {
        var cfg = state.Current.EffectiveOutfits;
        if (!Enabled || !Ready(player)) throw new Rejected("player");
        var frames = player.Frames;
        if (!frames.Running || frames.Area == null) throw new Rejected("player");
        var area = frames.Area;
        var owner = new Owner(new(player), player.Character.Account!, player.Character.Name!, player.Character.Id.GetValueOrDefault(),
            player.Character.League, Environment.TickCount64 + 15000);
        bool Current() => owner.Matches(player) && ReferenceEquals(cfg, state.Current.EffectiveOutfits) && Enabled
            && ReferenceEquals(player.Frames, frames) && ReferenceEquals(area, frames.Area) && area.Owned && frames.Running
            && Game.CurrentGameWork && player.LeagueModule?.Modules.Contains("Cosmetics") == true
            && (session == null || ReferenceEquals(Resolve(session), player));
        return await frames.Run(async () =>
        {
            if (!Current() || !Saves.IsOpen || Game.Mtx == null || Game.MtxEffects == null || Game.Cosmetics == null)
                throw new Rejected("player");
            lock (gate) if (!busy.Add(owner.Id)) throw new Rejected("busy");
            try { return await Execute(player, action, name, code, Current); }
            finally { lock (gate) busy.Remove(owner.Id); }
        });
    }

    internal async Task<Result> Execute(Player player, string action, string name, string code, Func<bool> current)
    {
        if (!Enabled || !current() || !Ready(player)) throw new Rejected("player");
        string account = player.Character.Account!;
        int limit = state.Current.EffectiveOutfits.MaxOutfitsPerAccount;
        if (action != "list" && !ValidName(name)) throw new Rejected("name");
        static Row[] Index(Saved[] value) => value.Select(r => new Row(r.Name, Decode(r.Code).Length)).ToArray();
        if (action == "list") return new("list", Index(Store(account, limit)), Character: player.Character.Name);
        if (action == "delete") return new("deleted", Index(Store(account, limit, name, delete: true)));
        if (action is "save" or "import")
        {
            var pieces = action == "save" ? Capture(player) : Decode(code);
            if (pieces.Length == 0) throw new Rejected("empty");
            var plan = Plan(player, pieces);
            if (!current()) throw new Rejected("player");
            return new(action == "save" ? "saved" : "imported", Index(Store(account, limit, name, Encode(pieces))), plan);
        }
        var row = Store(account, limit).FirstOrDefault(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase))
            ?? throw new Rejected("missing");
        var parts = Decode(row.Code);
        if (!current()) throw new Rejected("player");
        return action switch
        {
            "export" => new("exported", Code: row.Code),
            "preview" => new("preview", Pieces: Plan(player, parts)),
            "wear" => new("worn", Pieces: await Wear(player, parts, current)),
            _ => throw new Rejected("action")
        };
    }

    async Task Chat(Player player, string[] args)
    {
        if (!Enabled || !Ready(player)) return;
        var recipient = player.Character.Id;
        // The default Tell callback includes the entire line in the Gateway log.
        Task Reply(string text) => Program.SendPrivateImmediate(player,
            () => Enabled && Ready(player) && player.Character.Id == recipient ? InstanceChat.ChatLine(text) : null, log: null);
        try
        {
            if (args is ["link"])
            {
                await Reply(L("Код для локальной панели на 90 секунд · ", "Local panel code, valid for 90 seconds · ") + Issue(player));
                return;
            }
            if (args is not ["list"] && args is not ["save" or "wear" or "preview" or "export" or "delete", _, ..]
                && args is not ["import", _, _, ..])
            {
                await Reply(L("/outfit list | link | save, preview, wear, export, delete <название> | import <название> <код>", Usage));
                return;
            }
            bool import = args[0] == "import";
            var result = await Run(player, args[0], string.Join(' ', args[1..(import ? ^1 : ^0)]), import ? args[^1] : "", null);
            if (result.Code is { } code)
            {
                foreach (var block in code.Chunk(180)) await Reply(new string(block));
                return;
            }
            if (args[0] == "list" && result.Rows is { Length: > 0 } rows)
            {
                foreach (var group in rows.Chunk(4)) await Reply(string.Join(" · ", group.Select(r => $"{r.Name} ({r.Count})")));
                return;
            }
            if (result.Status == "worn" && result.Pieces is { } summary)
                await Reply($"{Message("applied")} · {summary.Count(d => d.Status == "applied")} · " +
                    $"{Message("same")} · {summary.Count(d => d.Status == "same")} · " +
                    $"{Message("unowned")} · {summary.Count(d => d.Status == "unowned")}");
            else await Reply(Message(result.Status));
            if (result.Pieces is { } details)
                foreach (var d in details.Where(d => args[0] == "preview" || d.Status is not ("ready" or "same" or "applied")))
                    await Reply($"{Label(d)} · {Message(d.Status)}");
        }
        catch (Rejected ex) { await Reply(Message(ex.Reason)); }
        catch (Exception) { await Reply(Message("storage")); }
    }

    static string Label(Detail d)
    {
        var p = d.Piece;
        string slot = p.Slot switch
        {
            Skill => L("Камень ", "Gem ") + p.Gem.ToString("X8") + "/" + p.SkillType,
            Extra => L("Доп. эффект", "Extra effect"),
            _ => L("Слот ", "Slot ") + p.Slot
        };
        return slot + " · " + (p.Hash == 0 ? L("Случайный портал ", "Random portal ") + p.Option : d.Name);
    }

    static string Message(string key) => key switch
    {
        "list" => L("Образов нет.", "No saved outfits."),
        "saved" => L("Образ сохранён.", "Outfit saved."),
        "imported" => L("Образ импортирован.", "Outfit imported."),
        "deleted" => L("Образ удалён.", "Outfit deleted."),
        "preview" => L("Состав образа", "Outfit preview"),
        "applied" => L("Надето", "Applied"),
        "name" => L("Название · от 1 до 32 символов без разметки.", "Use 1–32 characters without markup."),
        "exists" => L("Название занято.", "Name already in use."),
        "quota" => L("Достигнут лимит образов.", "Outfit limit reached."),
        "empty" => L("Нет надетой косметики.", "No equipped cosmetics."),
        "missing" => L("Образ не найден.", "Outfit not found."),
        "size" => L("В образе должно быть от 1 до 96 элементов.", "An outfit must have 1–96 pieces."),
        "code" or "duplicate" or "hash" or "slot" or "option" or "gem" => L("Недопустимый код, слот или MTX.", "Invalid code, slot or MTX."),
        "player" or "changed" => L("Игрок, область или набор изменились. Повторите.", "Player, area or outfit changed. Retry."),
        "busy" => L("Дождитесь завершения операции.", "Please wait for the current action."),
        "ready" => L("Доступно", "Ready"),
        "same" => L("Уже надето", "Already equipped"),
        "unowned" => L("Нет этого MTX", "MTX not owned"),
        "locked" => L("Уровень эффекта закрыт", "Effect tier locked"),
        "socket" => L("Нет подходящего камня в гнезде", "No matching socketed gem"),
        "model" => L("Не подходит модели или снаряжению", "Incompatible model or equipment"),
        "target" => L("Нет проверяемой активной цели для этого слота", "No verifiable active target for this slot"),
        "pet" => L("Несовместимый питомец", "Incompatible pet"),
        "petApi" => L("Нет открытого API обновления питомцев", "Pet refresh API unavailable"),
        "capacity" => L("Дополнительные слоты заняты", "Extra slots full"),
        "portal" => L("Вариант портала недоступен", "Portal variation unavailable"),
        "restored" => L("Ошибка синхронизации. Исходный образ восстановлен.", "Sync failed. Previous outfit restored."),
        "sync" => L("Не удалось подтвердить обновление. Проверьте образ после входа.", "Could not confirm sync. Check the outfit on re-entry."),
        _ => L("Не удалось выполнить операцию с образом.", "Outfit operation failed.")
    };

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            state.OutfitsChanged -= Sync;
            Sync();
        }
    }
}
