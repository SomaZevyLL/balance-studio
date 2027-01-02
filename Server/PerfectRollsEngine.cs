using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal enum RollSource { Drops, Currency, Bench, Gamble }

/// <summary>Last drop pass after synthesis and tier selection, before Smart ID.</summary>
internal sealed class PerfectRollsEngine(BalanceStudioState state, SocketsEngine sockets, Action<string> log) : IDisposable
{
    readonly ConditionalWeakTable<Player, InventoryItem> _bench = new();
    readonly List<IDisposable> _subscriptions = [];
    readonly object _gate = new();
    IDisposable? _benchSub;
    string _owner = "";
    volatile bool _disposed;

    internal void Register(string owner)
    {
        lock (_gate)
        {
            if (_disposed || _subscriptions.Count != 0) return;
            _owner = owner;
            _subscriptions.Add(GameEvents.Drops.Add(owner, OnDrops));
            _subscriptions.Add(GameEvents.ChestDrops.Add(owner, OnChests));
            _subscriptions.Add(GameEvents.GroundItemPreparing.Add(owner, OnGround));
            _subscriptions.Add(GameEvents.CurrencyCrafted.Add(owner, OnCurrency));
            _subscriptions.Add(GameEvents.Gambles.Add(owner, OnGambles));
            state.ExcitingChanged += SyncBench;
            SyncBench();
        }
    }

    void SyncBench()
    {
        lock (_gate)
        {
            if (_disposed) return;
            if (Accepts(state.Current.Exciting.PerfectRolls, RollSource.Bench))
                _benchSub ??= GameEvents.MessagesHandled.Add(_owner, OnMessages);
            else
            {
                Interlocked.Exchange(ref _benchSub, null)?.Dispose();
                _bench.Clear();
            }
        }
    }

    internal static bool Accepts(PerfectRollsConfig cfg, RollSource source) => cfg.IsActive && source switch
    {
        RollSource.Gamble => cfg.ApplyToGamble,
        RollSource.Drops => cfg.ApplyToGroundDrops,
        RollSource.Currency => cfg.ApplyToCurrencyCrafting,
        RollSource.Bench => cfg.ApplyToCraftingBench && cfg.PerfectExplicitMods,
        _ => false,
    };

    internal static bool CanEdit(Item item, int level) => item.ItemLevel >= level
        && !item.Mirrored && !item.Corrupted && !item.Vestigial && !item.Foreseeing;

    static bool Existing(Item before, ItemMod line)
    {
        foreach (var old in before.Mods)
            if (old.Hash == line.Hash && old.Section == line.Section
                && (ReferenceEquals(old, line) || old.Values.SequenceEqual(line.Values))) return true;
        return false;
    }

    internal static Item Apply(PerfectRollsConfig cfg, RollSource source, Player player, Item item,
        Item? before = null, string? currency = null, bool uniqueBias = false)
    {
        if (!Accepts(cfg, source) || !CanEdit(item, cfg.MinItemLevel)
            || source == RollSource.Currency && currency == CurrencyEffects.HinekorasLock) return item;
        var catalog = Game.ItemsFor(player);
        if (catalog.ByHash(item.TypeHash) is not { Quest: null, MaxStack: <= 1 } type
            || !type.Components.Contains("Mods")
            || type.Class is "Map" or "MapFragment" or "QuestItem" or "AtlasRelic" or "SanctumRelic"
            || type.Components.Contains("SkillGem")) return item;

        bool unique = item.Rarity == ItemRarity.Unique;
        if (source == RollSource.Bench && (unique || before is null)) return item;
        bool armour = cfg.MaxBaseDefencePercentile && item.DefenceBaseRoll < Item.MaximumDefenceBaseRoll
            && (source is RollSource.Drops or RollSource.Gamble || currency == CurrencyEffects.SacredOrb)
            && type.Components.Contains("Armour") && catalog.Defences(type) is not null;
        var result = armour ? item with { DefenceBaseRoll = Item.MaximumDefenceBaseRoll } : item;
        if (currency == CurrencyEffects.SacredOrb || item.Mods.Count == 0
            || (unique ? !cfg.PerfectUniqueRolls : !cfg.PerfectExplicitMods && !cfg.PerfectImplicitMods)) return result;

        // Unique definitions can override the same Mods row with a narrower or a wider range.
        var own = unique ? Game.UniquesFor(player).RollsOf(item) : null;
        if (unique && own is null) return result;
        ItemMod[]? changed = null;
        int explicitIndex = 0;
        for (int pos = 0; pos < item.Mods.Count; pos++)
        {
            var line = item.Mods[pos];
            if (line.Section == ModSection.Explicit)
            {
                if (explicitIndex++ < item.FracturedCount || currency == CurrencyEffects.BlessedOrb
                    || !unique && !cfg.PerfectExplicitMods) continue;
            }
            else if (line.Section == ModSection.Implicit)
            {
                if (currency == CurrencyEffects.DivineOrb || source == RollSource.Bench
                    || !unique && !cfg.PerfectImplicitMods) continue;
            }
            else continue;
            if (catalog.Mods.ByHash(line.Hash) is not { } mod || mod.Domain != 9 && source == RollSource.Bench) continue;
            // Only the changed affix, never a prior multimod craft, socket-only operation or identification.
            if (before is not null && currency is not (CurrencyEffects.DivineOrb or CurrencyEffects.BlessedOrb)
                && Existing(before, line)) continue;
            var improved = Improve(line, mod, own, unique && uniqueBias);
            if (ReferenceEquals(line, improved)) continue;
            changed ??= item.Mods.ToArray();
            changed[pos] = improved;
        }
        return changed is null ? result : result with { Mods = changed };
    }

    internal static ItemMod Improve(ItemMod line, ModCatalog.Mod mod, UniqueCatalog.StatRoll? own, bool uniqueBias = false)
    {
        if (AffixTierWindowEngine.OutsideRollRange(line, mod, own)) return line;
        int[]? values = null;
        for (int i = 0; i < line.Values.Count; i++)
        {
            if (uniqueBias ? PolishLoot.IsChoice(mod, i) : StatBounds.IsProtectedStat(mod, i)) continue;
            var stat = mod.Stats[i];
            if (stat.Name.StartsWith("local_display_", StringComparison.Ordinal)
                || stat.Name.StartsWith("local_has_", StringComparison.Ordinal) && stat.Name.Contains("socket", StringComparison.Ordinal))
                continue;
            var (a, b) = own?.Invoke(mod, line.Section, i) ?? mod.RangeAt(i);
            if (a == b) continue;
            var (min, max) = StatBounds.Range(mod, i, a, b);
            bool low = uniqueBias ? !PolishLoot.HigherIsBetter(stat) : ExcitingEngine.LessIsBetter(stat.Name);
            int best = low ? min : max;
            if (best < Math.Min(a, b) || best > Math.Max(a, b)
                || (low ? best >= line.Values[i] : best <= line.Values[i])) continue;
            values ??= line.Values.ToArray();
            values[i] = best;
        }
        return values is null ? line : line with { Values = values };
    }

    internal void OnCurrency(CurrencyCraftedContext ctx)
    {
        if (_disposed) return;
        var cfg = state.Current.Exciting.PerfectRolls;
        if (!Accepts(cfg, RollSource.Currency)) return;
        var items = Game.ItemsFor(ctx.Player);
        string? id = items.ByHash(ctx.CurrencyTypeHash)?.Id
            ?? (ctx.Currency is { } currency ? items.ByHash(currency.TypeHash)?.Id : null);
        if (id is null or CurrencyEffects.HinekorasLock) return;
        // No RNG, persistence or notifications: foresight and the actual craft must agree.
        ctx.Result = Apply(cfg, RollSource.Currency, ctx.Player, ctx.Result, ctx.Before, id,
            state.Current.EffectivePolish.UniqueModifierBiasPct != 0);
    }

    internal void OnGambles(GambleWindow window)
    {
        if (_disposed || !Accepts(state.Current.Exciting.PerfectRolls, RollSource.Gamble)) return;
        WrapOffers(window);
    }

    void WrapOffers(GambleWindow window)
    {
        var player = window.Player;
        for (int i = 0; i < window.Offers.Count; i++)
        {
            if (window.Offers[i] is not { Roll: { } original } offer) continue;
            window.Offers[i] = offer with
            {
                Roll = rng =>
                {
                    var rolled = original(rng);
                    return _disposed || rolled is null ? rolled
                        : Apply(state.Current.Exciting.PerfectRolls, RollSource.Gamble, player, rolled,
                            uniqueBias: state.Current.EffectivePolish.UniqueModifierBiasPct != 0);
                }
            };
        }
    }

    internal void OnDrops(DropRoll roll)
    {
        if (!_disposed && (Accepts(state.Current.Exciting.PerfectRolls, RollSource.Drops) || sockets.DropRules is not null))
            Attach(roll);
    }

    void Attach(DropRoll roll)
    {
        var player = roll.Player;
        roll.AddTransform((drops, rng) => PrepareList(player, drops, OriginalDrop.Monster, rng));
    }

    internal void OnChests(Player p, string kind, string id, List<ItemDrops.Drop> drops)
    {
        if (_disposed || !Accepts(state.Current.Exciting.PerfectRolls, RollSource.Drops) && sockets.DropRules is null)
            return;
        PrepareList(p, drops, ItemDropPipeline.Chest(kind, id));
    }

    void PrepareList(Player p, List<ItemDrops.Drop> drops, OriginalDrop source, Random? rng = null)
    {
        if (_disposed) return;
        var perfect = state.Current.Exciting.PerfectRolls;
        var rules = sockets.DropRules;
        if (!Accepts(perfect, RollSource.Drops) && rules is null) return;
        // Even opted-out chest drops must not fall through to the league ground handler.
        if (source != OriginalDrop.Monster && rules is { ApplyToChests: false }) rules = null;
        for (int i = 0; i < drops.Count; i++)
        {
            var drop = drops[i];
            var item = Prepare(p, drop.Item, perfect, rules, source, rng);
            if (!ReferenceEquals(item, drop.Item)) drops[i] = drop with { Item = item };
        }
    }

    internal Item OnGround(Player p, Item item)
    {
        if (_disposed) return item;
        var perfect = state.Current.Exciting.PerfectRolls;
        var rules = sockets.DropRules is { ApplyToLeagueDrops: true } drops ? drops : null;
        return !Accepts(perfect, RollSource.Drops) && rules is null ? item : Prepare(p, item, perfect, rules, OriginalDrop.Ground);
    }

    Item Prepare(Player p, Item item, PerfectRollsConfig perfect, DropSocketsConfig? rules, OriginalDrop origin, Random? rng = null)
    {
        var receipt = state.DropPipeline.Get(item, origin);
        var result = item;
        if (receipt.Enter(DropStage.Perfect)) result = Apply(perfect, RollSource.Drops, p, item,
            uniqueBias: state.Current.EffectivePolish.UniqueModifierBiasPct != 0);
        // A chest opt-out is final even if league ground rules are active.
        if (receipt.Enter(DropStage.Sockets) && rules is not null
            && (receipt.Source is not (OriginalDrop.Strongbox or OriginalDrop.Chest) || rules.ApplyToChests))
            result = DropSocketsEngine.Apply(Game.ItemsFor(p), result, rules, rng ?? Game.AreaRng(p));
        return state.DropPipeline.Transfer(item, result);
    }

    internal Task OnMessages(Player player, IReadOnlyList<ushort> ids)
    {
        if (_disposed || !Accepts(state.Current.Exciting.PerfectRolls, RollSource.Bench) || !Saves.IsOpen
            || player.Closed || player.LeavingArea) return Task.CompletedTask;
        bool craft = false, moved = false;
        for (int i = 0; i < ids.Count; i++)
        {
            switch (ids[i])
            {
                case InstanceBench.CraftId: craft = true; break;
                case InstanceBench.CloseId: _bench.Remove(player); return Task.CompletedTask;
                case InstanceBench.MoveId:
                case InstanceItems.PlaceItemId:
                case InstanceItems.PickUpItemId: moved = true; break;
            }
        }
        if (!craft && !moved) return Task.CompletedTask;
        if (!player.BenchOpen || Game.ItemsOf(player).Items(PlayerInventories.CraftingBench).FirstOrDefault() is not { } target)
        {
            _bench.Remove(player);
            return Task.CompletedTask;
        }
        _bench.TryGetValue(player, out var before);
        _bench.AddOrUpdate(player, target);
        if (!craft || moved || before is null || before.Id != target.Id || ReferenceEquals(before.Item, target.Item))
            return Task.CompletedTask;
        return UpdateBench(player, before, target);
    }

    async Task UpdateBench(Player player, InventoryItem previous, InventoryItem target)
    {
        const byte row = PlayerInventories.CraftingBench;
        var result = Apply(state.Current.Exciting.PerfectRolls, RollSource.Bench, player, target.Item, previous.Item);
        if (ReferenceEquals(result, target.Item) || _disposed || player.PendingTransfer is not null) return;
        var items = Game.ItemsOf(player);
        InventoryItem? updated;
        try
        {
            updated = Saves.Atomically(() => items.Change(row, target.Id, current =>
                ReferenceEquals(current, target.Item) ? result : current));
        }
        catch (Exception ex)
        {
            _bench.Remove(player);
            log($"[perfect-rolls] Bench update rolled back: {ex.Message}");
            return;
        }
        if (updated is null || !ReferenceEquals(updated.Item, result) || _disposed) return;
        _bench.AddOrUpdate(player, updated);
        if (player.Connection.PlayerSent && !player.Closed && !player.LeavingArea)
            await Program.Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(row),
                items.NextRevision(row), [updated.Id], [updated]), "bench numeric rolls");
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            state.ExcitingChanged -= SyncBench;
            Interlocked.Exchange(ref _benchSub, null)?.Dispose();
            foreach (var sub in _subscriptions) sub.Dispose();
            _subscriptions.Clear();
            _bench.Clear();
        }
    }
}
