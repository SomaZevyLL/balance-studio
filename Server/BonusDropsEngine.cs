using System.Collections;
using System.Runtime.CompilerServices;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal sealed class BonusDropsEngine : IDisposable
{
    readonly BalanceStudioState _state;
    readonly RatesEngine _rates;
    readonly LootBalanceHooks _loot;
    readonly IDisposable _picked, _drops;
    int _disposed;

    internal BonusDropsEngine(BalanceStudioState state, string owner, Action<string> log, RatesEngine rates, LootBalanceHooks loot)
    {
        _state = state;
        _rates = rates;
        _loot = loot;
        _picked = GameEvents.GroundItemPicked.Add(owner, OnPicked);
        try { _drops = GameEvents.Drops.Add(owner, OnDrops); }
        catch { _picked.Dispose(); throw; }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _picked.Dispose();
        _drops.Dispose();
    }

    internal static bool Currency(ItemCatalog.BaseType? type) =>
        type is { Supported: true, Stackable: true, Class: "StackableCurrency", Quest: null }
        && !FullStackDropsEngine.IsGold(type) && !type.Components.Contains("Quest") && !ItemDrops.IsRetired(type.Id);

    // Resolve published rows once per data reload, never reflect on the per-kill path.
    static readonly ConditionalWeakTable<DropDataProvider.Snapshot, CurrencyLimits> Limits = new();
    internal sealed class CurrencyLimits
    {
        readonly Dictionary<string, int> _levels = new(StringComparer.Ordinal);
        readonly Dictionary<string, double> _ruthless;

        internal CurrencyLimits(object data)
        {
            _ruthless = CurrencyShares.RuthlessScales(data);
            if (data.GetType().GetProperty("CurrencyWeights")?.GetValue(data) is not IDictionary rows) return;
            foreach (DictionaryEntry row in rows)
                if (row.Key is string id && row.Value is { } value)
                {
                    var entry = LootCatalogBridge.CurrencyRow(value);
                    _levels[id] = entry.Weight > 0 ? entry.Level : int.MaxValue;
                }
        }

        internal bool Allows(ItemCatalog.BaseType type, int level, bool hardMode) =>
            level >= Math.Max(type.DropLevel, _levels.GetValueOrDefault(type.Id))
            && (!hardMode || _ruthless.GetValueOrDefault(type.Id, 1) > 0);
    }

    internal static string? PickupMessage(AutomationConfig config, ItemCatalog.BaseType type, int quantity,
        RatesEngine.QuoteBook market)
    {
        if (!config.PickupValue || quantity <= 0 || !Currency(type) || market.Find(type.Id) is not { } price)
            return null;
        decimal total = (decimal)price.Chaos * quantity;
        return config.English
            ? FormattableString.Invariant($"[BS] Picked up {quantity} × {type.Name} ≈ {total:0.########} chaos")
            : FormattableString.Invariant($"[BS] Подобрано {quantity} × {type.Name} ≈ {total:0.########} сфер хаоса");
    }

    Task OnPicked(Player player, Item item, int quantity)
    {
        var config = _state.Current.EffectiveAutomation;
        if (!config.PickupValue || Volatile.Read(ref _disposed) != 0 || quantity <= 0 ||
            player.Closed || player.LeavingArea || !player.Listed || player.Character.Ssf ||
            Program.ServerMods.IsLoaded("qol")) return Task.CompletedTask;
        var league = Program.LeagueFor(player);
        if (!MatchesLeague(player, league) ||
            LeagueCatalog.Startup.FindLoaded(league.Id) is not { Ssf: false, Disabled: false, Ended: false } ||
            Game.ItemsFor(player).ByHash(item.TypeHash) is not { } type || !Currency(type)) return Task.CompletedTask;
        // WorldPopupIcon accepts an integer and a client-defined icon, with no verified chaos unit.
        var text = PickupMessage(config, type, quantity, _rates.Quotes(league.Id));
        return text == null ? Task.CompletedTask : Program.PlayerOf(player).Tell(text);
    }

    static bool MatchesLeague(Player player, LeagueRuntime league) =>
        (string.IsNullOrEmpty(player.Character.League) ? LeagueCatalog.Standard : player.Character.League) == league.Id;

    internal static bool LateCampaign(string area) => area.StartsWith("2_8_", StringComparison.Ordinal)
        || area.StartsWith("2_9_", StringComparison.Ordinal) || area.StartsWith("2_10_", StringComparison.Ordinal);

    internal static int Roll(double rate, int remaining, Random rng)
    {
        if (remaining < 1 || !double.IsFinite(rate) || rate <= 0) return 0;
        rate = Math.Min(rate, remaining);
        int whole = (int)rate;
        return whole + (rate > whole && rng.NextDouble() < rate - whole ? 1 : 0);
    }

    internal static bool Eligible(DropRoll kill, AutomationConfig config)
    {
        if (!(config.CurrencyBonus && config.CurrencyRate > 0 || config.CampaignMaps && config.MapChance > 0) ||
            kill.Cancel || !(kill.Quantity > 0) || kill.Context is not { Source: DropSourceMask.MonsterKill } context ||
            kill.Player.Closed || kill.Player.LeavingArea || kill.Player.Layout.Id != context.AreaId) return false;
        var league = Program.LeagueFor(kill.Player);
        return context.LeagueId == league.Id && context.HardMode == league.HardMode && MatchesLeague(kill.Player, league);
    }

    void OnDrops(DropRoll kill)
    {
        if (Volatile.Read(ref _disposed) != 0 || !Eligible(kill, _state.Current.EffectiveAutomation)) return;
        var league = Program.LeagueFor(kill.Player);
        if (!(league.Rules.ItemDropMultiplier > 0) ||
            LeagueCatalog.Startup.FindLoaded(league.Id) is not { Disabled: false, Ended: false }) return;
        Attach(kill);
    }

    void Attach(DropRoll kill) => kill.AddTransform((list, rng) =>
    {
        var snapshot = _state.Current;
        var config = snapshot.EffectiveAutomation;
        if (Volatile.Read(ref _disposed) != 0 || !Eligible(kill, config)) return;
        var player = kill.Player;
        var settings = SystemSettings.Default;
        bool currency = config.CurrencyBonus && config.CurrencyRate > 0 && !Program.ServerMods.IsLoaded("currencyloot")
            && settings.DropWeightCurrency > 0 && settings.GetOrDefault("drop_multiplier_currency", 1) > 0;
        bool maps = config.CampaignMaps && config.MapChance > 0 && LateCampaign(player.Layout.Id)
            && !Program.ServerMods.IsLoaded("mapdrop") && settings.GetOrDefault("drop_multiplier_maps", 1) > 0
            && settings.DropCampaignMapChanceMultiplier > 0
            && Game.MapRunOf(player) == null && (Game.MapModsOf(player)?.Get(Stat.MapMonsterNoMapDrops) ?? 0) <= 0;
        if (!currency && !maps) return;
        var atlas = !maps ? null : kill.Context is { HardMode: true } ? Game.HardModeAtlas : Game.MapDevices?.Atlas;
        Apply(kill, list, config, snapshot.Loot, _loot, currency, atlas, rng);
    });

    // Core assembles its ordinary loot, Items, Stacks, RolledItems and Made before running transforms.
    // Use an isolated Items-only roll here so the complete reward list is known before spending its budget.
    // ModdedDrops materializes the supplied ids without raising Drops or rolling ordinary rewards again.
    internal static void Apply(DropRoll kill, List<ItemDrops.Drop> list, AutomationConfig config, LootBalanceConfig rules,
        LootBalanceHooks loot, bool allowCurrency, AtlasCatalog? campaignAtlas, Random rng)
    {
        if (kill.Cancel || rules.Global.Quantity <= 0) return;
        int remaining = rules.Global.MaxRandomDropsPerKill - list.Count;
        if (remaining <= 0) return;
        var player = kill.Player;
        var catalog = Game.ItemsFor(player);
        int level = kill.Monster.Level;
        bool Allowed(ItemCatalog.BaseType type)
        {
            if (level < type.DropLevel || !kill.AllowsBossReward(type.Id) || kill.Weights.Item(type.Id) <= 0 ||
                loot.IsItemBlocked(rules, type.Id)) return false;
            foreach (var existing in list)
                if (existing.Type.Hash == type.Hash || type.Class == "MapKey" && existing.Type.Class is "Map" or "MapKey")
                    return false;
            return true;
        }

        DropRoll? bonus = null;
        if (allowCurrency && config.CurrencyBonus && config.CurrencyRate > 0 &&
            rules.Categories.Currency > 0 && LootBalanceHooks.EffectiveIndependent(rules).Currency > 0 &&
            kill.Weights.Currency > 0 && kill.Weights.CurrencyMore > 0 &&
            catalog.ById(config.CurrencyId) is { } type && Currency(type) && Allowed(type)
            && Limits.GetValue(DropDataProvider.Default.Current, static data => new(data))
                .Allows(type, level, kill.Context is { HardMode: true }))
        {
            int count = Roll(config.CurrencyRate, Math.Min(10, remaining), rng);
            if (count > 0)
            {
                bonus = new(player, kill.Monster) { Context = kill.Context };
                for (int i = 0; i < count; i++) bonus.Items.Add(type.Id);
                remaining -= count;
            }
        }
        if (remaining > 0 && config.CampaignMaps && config.MapChance > 0 && kill.MapRelated > 0 && rules.Global.Maps > 0
            && LateCampaign(player.Layout.Id)
            && campaignAtlas?.KeyOfTier(1) is uint key && !campaignAtlas.IsSpecialKey(key)
            && catalog.ByHash(key) is { Supported: true, Class: "MapKey", Quest: null } map
            && level >= (map.DropLevel > 0 ? map.DropLevel : 58) // ItemDrops.MinCampaignMapDropLevel
            && !ItemDrops.IsRetired(map.Id) && Allowed(map) && Roll(config.MapChance / 100, 1, rng) == 1)
        {
            bonus ??= new(player, kill.Monster) { Context = kill.Context };
            bonus.Items.Add(map.Id);
        }
        if (bonus != null)
            list.AddRange(Game.ModdedDrops(player, bonus, [], level, kill.Monster.Rarity, 0, 1, rng));
    }
}
