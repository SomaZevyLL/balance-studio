using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class MirageRestoredEngine
{
    string? _skillCoinOwner;
    IDisposable? _skillCoinCommand;

    void RegisterSkillCoins(string owner)
    {
        lock (_coinClaims)
        {
            if (_disposed != 0 || _skillCoinOwner != null) return;
            _skillCoinOwner = owner;
            _state.V14Changed += SyncSkillCoins;
        }
        SyncSkillCoins();
    }

    void SyncSkillCoins()
    {
        lock (_coinClaims)
        {
            if (_disposed != 0 || _skillCoinOwner is not { } owner) return;
            if (CurrencyConfig.SkillCoinsEnabled(_state.Current))
                _skillCoinCommand ??= GameEvents.Command(owner, "bs_reroll_imbue",
                    "/bs_reroll_imbue [red|green|blue] — imbue the active gem on the cursor", HandleSkillCoinCommandAsync);
            else
                DetachSkillCoins();
        }
    }

    void DisposeSkillCoins()
    {
        lock (_coinClaims)
        {
            _state.V14Changed -= SyncSkillCoins;
            _skillCoinOwner = null;
            DetachSkillCoins();
            _coinClaims.Clear();
        }
    }

    // A profile can be switched off and back on while Gateway still owns the pending payment.
    // Keep that weak claim until the immutable input is replaced or the native attempt is cancelled.
    void DetachSkillCoins() => Interlocked.Exchange(ref _skillCoinCommand, null)?.Dispose();

    static readonly HashSet<string> ExcludedImbues = new(StringComparer.OrdinalIgnoreCase)
    {
        "Metadata/Items/Gems/SupportGemFlamewood", "Metadata/Items/Gems/SupportGemShockwave",
        "Metadata/Items/Gems/SupportGemImpendingDoom", "Metadata/Items/Gems/SupportGemImpendingDoomRoyale",
        "Metadata/Items/Gems/SupportGemKineticInstability", "Metadata/Items/Gems/SupportGemLivingLightning",
        "Metadata/Items/Gems/SupportGemDeathmark", "Metadata/Items/Gems/SupportGemPrismaticBurst",
        "Metadata/Items/Gems/SupportGemSacredWisps", "Metadata/Items/Gems/SupportGemWindburst",
        "Metadata/Items/Gems/SupportGemCastOnDamageTaken",
    };

    static int SkillCoinColour(string? id) => id switch
    {
        CoinPowerRedId => 1, CoinSkillGreenId => 2, CoinKnowledgeBlueId => 3, _ => 0,
    };

    internal static List<(string Name, int Index)> CompatibleSkillSupports(ItemCatalog catalog, GemSupports supports,
        int effect, int colour, int previous, Player? player, int level = 1)
    {
        var pool = new List<(string Name, int Index)>();
        if (supports.Of(effect) is not { CannotBeSupported: false, Support: false } active) return pool;
        var skills = player is null ? null : Game.SkillsFor(player);
        var rules = player is null ? null : Program.LeagueFor(player).Rules;
        var types = skills == null ? active.Types.ToHashSet() : null;
        foreach (var (id, index) in GemSources.ImbuedSupports(catalog))
        {
            if (index is <= 0 or > ushort.MaxValue || index == previous
                || ExcludedImbues.Contains(id) || id.Contains("Royale", StringComparison.OrdinalIgnoreCase)
                || catalog.ById(id) is not { Supported: true } support
                || catalog.Gem(support) is not { IsSupport: true, IsVaalOrAwakened: false } gem
                || gem.Colour != colour || rules?.AllowsGemBase(id) == false) continue;

            var effects = supports.RandomSupportEffects(index);
            if (effects.Count == 0 || effects.Any(e => supports.Of(e) is not { Support: true }
                || skills != null && rules?.AllowsGemEffect(skills.EffectId(e)) == false)) continue;
            bool compatible = skills != null
                ? supports.Resolve(effect, effects.Select(e => new GemSupports.Candidate(e, 1, 0, 0)), skills, activeLevel: level).Count > 0
                : effects.Any(e => GemSupports.Compatible(supports.Of(e)!, types!, active.MinionTypes, weapon: null));
            if (compatible) pool.Add((support.Name, index));
        }
        return pool;
    }

    // ItemMoves.Use preserves the inventory ID. Claim one immutable input per attempt. Keep the context
    // until the old input disappears, even across GC between the event and Gateway's payment.
    sealed record CoinClaim(CurrencyUseContext? Native);
    readonly ConditionalWeakTable<Item, CoinClaim> _coinClaims = new();

    bool ClaimCoinTarget(Item target, CurrencyUseContext? native)
    {
        lock (_coinClaims)
        {
            if (_coinClaims.TryGetValue(target, out var prior))
            {
                if (prior.Native is null or { Result: not null, Refusal: null }) return false;
                _coinClaims.Remove(target);
            }
            if (_disposed != 0) return false;
            _coinClaims.Add(target, new(native));
            return true;
        }
    }

    static bool MatchesPrediction(Item? prediction, Item result) => prediction != null
        && prediction.TypeHash == result.TypeHash && prediction.GemVariant == result.GemVariant
        && prediction.GemExperience == result.GemExperience && prediction.SupportGemIndex == result.SupportGemIndex
        && prediction.Corrupted == result.Corrupted;

    // Gateway can substitute a cached Lock preview at commit. Never accept one from a prior rule set
    // if it would change the predicted support or corruption of this exact currency/target pair.
    static bool StaleSkillPreview(CurrencyUseContext ctx, Item result)
    {
        if (ctx.Preview || !ctx.Target.Foreseeing || ctx.Player.ForesightRequest is not { } cached
            || cached.Seed != ctx.Target.ForeseeSeed || MatchesPrediction(cached.Preview, result)) return false;
        var items = Game.ItemsOf(ctx.Player);
        var stash = Game.StashOf(ctx.Player);
        return ReferenceEquals(ctx.Target, Game.Locate(items, stash, cached.TargetInventoryId, cached.TargetId).Item?.Item)
            && ReferenceEquals(ctx.Currency, Game.Locate(items, stash, cached.InventoryId, cached.CurrencyId).Item?.Item);
    }

    static bool SpendableCoin(Item coin) => coin.StackSize >= 1 && !coin.Stolen && coin.Reservation is null
        && !coin.MercenaryLocked && !coin.Vestigial && !coin.Mirrored;

    internal sealed record CoinRequest(BalanceSnapshot Snapshot, InventoryItem Gem, ItemMoves.Spot Source,
        Item Currency, int Colour);

    internal sealed record CoinReceipt(InventoryItem? Left, InventoryItem? Changed, string? Message, string? Error = null);

    static bool CanUseTab(Player player, AccountStash stash, int tab) =>
        Game.StashItemsUsable(player) && ReferenceEquals(Game.StashOf(player), stash)
        && Game.HasTabSent(player, stash, tab) && PersonalStashRouter.IsEligibleTab(stash, tab);

    static bool CanUseRow(Player player, byte row) =>
        row is PlayerInventories.MainInventory or PlayerInventories.ExpandedInventory && !GameEvents.HoldsItems(player, row);

    internal CoinRequest? FindSkillCoin(Player player, InventoryItem gem, int wanted, BalanceSnapshot snapshot)
    {
        var items = Game.ItemsOf(player);
        var catalog = Game.ItemsFor(player);
        bool Matches(InventoryItem entry, out int colour)
        {
            colour = SkillCoinColour(catalog.ByHash(entry.Item.TypeHash)?.Id);
            return colour > 0 && (wanted == 0 || colour == wanted) && SpendableCoin(entry.Item);
        }
        foreach (byte row in new byte[] { PlayerInventories.MainInventory, PlayerInventories.ExpandedInventory })
        {
            if (!CanUseRow(player, row)) continue;
            foreach (var entry in items.Items(row))
                if (!items.IsOffered(entry.Id) && Matches(entry, out int colour))
                    return new(snapshot, gem, new(null, row, entry.Id), entry.Item, colour);
        }

        var stash = Game.PersonalStashOf(player);
        if (!Game.StashItemsUsable(player)) return null;
        for (int tab = 0; tab < stash.Count; tab++)
        {
            if (!CanUseTab(player, stash, tab)) continue;
            foreach (var entry in stash.Inventory(tab).Items)
                if (Matches(entry, out int colour))
                    return new(snapshot, gem, new(tab, 0, entry.Id), entry.Item, colour);
        }
        return null;
    }

    bool ValidateCoinRequest(Player player, PlayerInventories items, AccountStash stash, CoinRequest request)
    {
        if (Volatile.Read(ref _disposed) != 0 || !ReferenceEquals(request.Snapshot, _state.Current)
            || !CurrencyConfig.SkillCoinsEnabled(request.Snapshot) || Program.ServerMods.IsLoaded("qolcheats")
            || player.Closed || player.LeavingArea || player.PlayerLife == 0 || !player.Connection.PlayerSent
            || GameEvents.HoldsItems(player, PlayerInventories.Cursor)) return false;
        var cursor = items.Items(PlayerInventories.Cursor);
        if (cursor.Count != 1 || cursor[0].Id != request.Gem.Id || !ReferenceEquals(cursor[0].Item, request.Gem.Item)
            || items.IsOffered(request.Gem.Id)) return false;
        var source = request.Source;
        if (request.Colour is < 1 or > 3 || !SpendableCoin(request.Currency)
            || SkillCoinColour(Game.ItemsFor(player).ByHash(request.Currency.TypeHash)?.Id) != request.Colour) return false;
        bool Same(InventoryItem entry) => entry.Id == source.Id && ReferenceEquals(entry.Item, request.Currency);
        return source.Tab is int tab
            ? CanUseTab(player, stash, tab) && stash.Inventory(tab).Items.Any(Same)
            : CanUseRow(player, source.Row) && !items.IsOffered(source.Id) && items.Items(source.Row).Any(Same);
    }

    internal CoinReceipt CommitSkillCoin(Player player, CoinRequest request)
    {
        var items = Game.ItemsOf(player);
        var stash = Game.PersonalStashOf(player);
        var target = request.Gem.Item;
        bool reserved = false;
        CoinReceipt? receipt = null;
        try
        {
            receipt = Saves.Atomically<CoinReceipt>(() =>
            {
                CoinReceipt Refuse(string error) => new(null, null, null, error);
                if (!ValidateCoinRequest(player, items, stash, request)) return Refuse("skill_coin_changed");
                var currency = request.Currency;
                if (GameEvents.FirstCurrencyRefusal(player, target, currency.TypeHash) != null) return Refuse("blocked");
                var rng = target.Foreseeing ? ItemRolls.ForeseeRandom(target, currency.TypeHash) : Game.AreaRng(player);
                var applied = TryApplyWishCoin(Game.ItemsFor(player), Game.UniquesFor(player), Game.RollsFor(player),
                    Game.Supports, currency, target, request.Snapshot.EffectiveMirageRestored, rng, true, player);
                if (!applied.Ok || applied.Result is not { } result) return Refuse(applied.RefusalReason ?? "invalid_target");
                if (target.Foreseeing && player.ForesightRequest is { } cached && cached.TargetId == request.Gem.Id
                    && cached.Seed == target.ForeseeSeed && cached.CurrencyId == request.Source.Id
                    && cached.TargetInventoryId == PlayerInventories.InventoryId(PlayerInventories.Cursor)
                    && cached.InventoryId == SourceInventory(stash, request.Source)
                    && !MatchesPrediction(cached.Preview, result)) return Refuse("skill_coin_changed");

                if (!ValidateCoinRequest(player, items, stash, request) || !ClaimCoinTarget(target, null))
                    return Refuse("skill_coin_changed");
                reserved = true;
                var moved = ItemMoves.Use(items, stash, request.Source,
                    new(null, PlayerInventories.Cursor, request.Gem.Id), result, held: null);
                if (moved is not { Changed: { } changed } payment) return Refuse("skill_coin_changed");
                return new CoinReceipt(payment.Left, changed, applied.Detail);
            });
            if (receipt.Changed != null && target.Foreseeing) player.ForesightRequest = null;
            return receipt;
        }
        finally
        {
            if (reserved && receipt?.Changed is null) _coinClaims.Remove(target);
        }
    }

    static uint SourceInventory(AccountStash stash, ItemMoves.Spot source) =>
        source.Tab is int tab ? stash.InventoryOf(tab) : PlayerInventories.InventoryId(source.Row);

    internal async Task HandleSkillCoinCommandAsync(Player player, string[] args)
    {
        if (_disposed != 0 || player.Closed || player.LeavingArea || player.PlayerLife == 0 || !player.Connection.PlayerSent) return;
        var snapshot = _state.Current;
        if (!CurrencyConfig.SkillCoinsEnabled(snapshot) || Program.ServerMods.IsLoaded("qolcheats"))
        {
            await TellAsync(player, InGameText.L("Повторный ролл отключён или уже занят qolcheats.",
                "Skill Coin rerolls are disabled or handled by qolcheats."));
            return;
        }
        int colour = args.Length == 0 ? 0 : args.Length != 1 ? -1 : args[0].ToLowerInvariant() switch
        {
            "red" => 1, "green" => 2, "blue" => 3, _ => -1,
        };
        var items = Game.ItemsOf(player);
        var cursor = items.Items(PlayerInventories.Cursor);
        if (colour < 0 || cursor.Count != 1)
        {
            await TellAsync(player, InGameText.L("Возьмите на курсор активный камень и введите ",
                "Hold an active gem on the cursor and use ") + "/bs_reroll_imbue [red|green|blue]");
            return;
        }
        if (FindSkillCoin(player, cursor[0], colour, snapshot) is not { } request)
        {
            await TellAsync(player, InGameText.L("Нет подходящей монеты в инвентаре или открытом личном сундуке.",
                "No matching coin in your inventory or open personal stash."));
            return;
        }

        var receipt = CommitSkillCoin(player, request);
        if (receipt.Changed is not { } gem)
        {
            await NotifyWishCoinRefusalAsync(player, receipt.Error ?? "skill_coin_changed", snapshot.EffectiveMirageRestored);
            return;
        }
        var source = request.Source;
        var stash = Game.PersonalStashOf(player);
        uint inventory = SourceInventory(stash, source);
        List<InventoryItem> remaining = receipt.Left is { } left ? [left] : [];
        if (source.Tab is int tab)
            await Game.SendTabChange(player, stash, tab, [source.Id], remaining, "Skill Coin consumed");
        else
            await Program.Send(player, InstanceItems.InventoryChange(inventory, items.NextRevision(source.Row),
                [source.Id], remaining), "Skill Coin consumed");
        await Program.Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.Cursor),
            items.NextRevision(PlayerInventories.Cursor), [gem.Id], [gem]), "Skill gem imbued");
        await Program.Send(player, InstanceItems.ItemUsed(request.Currency.TypeHash, inventory, source.Id), "Skill Coin used");
        await TellAsync(player, InGameText.L("Списана 1 монета. ", "Spent 1 coin. ") + receipt.Message);
    }
}
