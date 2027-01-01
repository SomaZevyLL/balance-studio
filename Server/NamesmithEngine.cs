using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using static BalanceStudio.InGameText;

namespace BalanceStudio;

internal sealed class NamesmithEngine : IDisposable
{
    internal const string Key = "bs.namesmith";
    readonly BalanceStudioState state;
    readonly FeatureConflict conflict;
    readonly string mod;
    readonly Lazy<NamesmithWords?> words;
    readonly object gate = new();
    IDisposable? command, ground, currency, monsters;
    volatile bool disposed;

    internal NamesmithEngine(BalanceStudioState state, string mod, string folder, Action<string> log)
    {
        this.state = state;
        this.mod = mod;
        conflict = new(mod, NamesmithConfig.Donor, Sync);
        words = new(() =>
        {
            try { return new NamesmithWords(folder); }
            catch (Exception ex)
            {
                log($"[namesmith] Cannot load Data/namesmith.json ({ex.GetType().Name}).");
                return null;
            }
        });
        state.NamesmithChanged += Sync;
        Sync();
    }

    NamesmithConfig Config => state.Current.EffectiveNamesmith;
    internal bool Enabled => !disposed && Config.Enabled && !conflict.Active;
    void Sync()
    {
        lock (gate)
        {
            var config = Config;
            conflict.Watch(!disposed && config.Enabled);
            bool active = Enabled;
            if (active && config.AllowItemRename)
                command ??= GameEvents.Command(mod, "rename", "/rename <name> | clear | random", Rename);
            else Stop(ref command);
            if (active && config.NameRareItems && config.ItemChancePct > 0)
                ground ??= GameEvents.GroundItemPreparing.Add(mod, OnGround);
            else Stop(ref ground);
            if (active && (config.NameRareItems || config.AllowItemRename))
                currency ??= GameEvents.CurrencyCrafted.Add(mod, OnCrafted);
            else Stop(ref currency);
            if (active && config.NameRareMonsters && config.MonsterChancePct > 0)
                monsters ??= GameEvents.MonsterName.Add(mod, Monster);
            else Stop(ref monsters);
        }
    }

    static void Stop(ref IDisposable? sub) => Interlocked.Exchange(ref sub, null)?.Dispose();

    static bool SafeBase(Item item, ItemCatalog.BaseType? type) =>
        type is { Quest: null, MaxStack: <= 1 } && type.Hash == item.TypeHash && type.Components.Contains("Mods")
        && item.Components.Contains("Mods") && !item.Components.Contains("SanctumRelic")
        && type.Class is not ("SanctumRelic" or "Relic" or "UniqueFragment" or "QuestItem" or "ItemisedSanctum")
        && !type.Id.Contains("SanctumRelic", StringComparison.OrdinalIgnoreCase)
        && item.RelicStyle == null && !item.MercenaryLocked && !item.Stolen && item.Reservation == null
        && (item.HeaderFlags & Item.TradeLockedHeaderFlag) == 0;

    static bool Own(Item item, bool automatic) => item.CustomName != null
        && item.ContentData?.GetValueOrDefault(Key) == (automatic ? "auto/" : "manual/") + item.CustomName;
    static bool Own(Item item) => Own(item, true) || Own(item, false);

    internal static bool Eligible(Item item, ItemCatalog.BaseType? type) =>
        item.Rarity == ItemRarity.Rare && !item.Foreseeing && !item.Mirrored && !item.Corrupted && !item.Vestigial
        && SafeBase(item, type) && (item.CustomName == null || Own(item));

    static Item Set(Item item, string? name, bool automatic)
    {
        var data = item.ContentData == null ? [] : new Dictionary<string, string>(item.ContentData, StringComparer.Ordinal);
        if (name == null) data.Remove(Key);
        else data[Key] = (automatic ? "auto/" : "manual/") + name;
        return item with { CustomName = name, ContentData = data.Count == 0 ? null : data, RequiredLevel = item.RequiredLevel };
    }

    internal Item? Renamed(Item item, ItemCatalog.BaseType? type, string text)
    {
        if (!Enabled || !Config.AllowItemRename || !Eligible(item, type)) return null;
        if (text.Equals("clear", StringComparison.OrdinalIgnoreCase)) return Own(item) ? Set(item, null, false) : null;
        string? name = text.Equals("random", StringComparison.OrdinalIgnoreCase)
            ? words.Value?.Item(type!.Class, IsRu, Random.Shared) : text;
        return StudioPlainName.Valid(name) ? Set(item, name, false) : null;
    }

    async Task Rename(Player player, string[] args)
    {
        if (!Enabled || !Config.AllowItemRename || !Ready()) return;
        bool Ready() => Game.CurrentGameWork && !player.Closed && !player.LeavingArea && player.Connection.PlayerSent;
        var who = Program.PlayerOf(player);
        string text = string.Join(' ', args);
        if (!StudioPlainName.Valid(text))
        {
            await who.Tell(L("/rename <имя> | clear | random · 1–40 символов без разметки.", "/rename <name> | clear | random · 1–40 plain characters."));
            return;
        }
        var inventory = Game.ItemsOf(player);
        if (inventory.Items(PlayerInventories.Cursor) is not [var expected])
        {
            await who.Tell(L("Возьмите редкий предмет на курсор.", "Hold one rare item on the cursor."));
            return;
        }
        var config = Config;
        var catalog = Game.ItemsFor(player);
        var result = await Program.WorldOf(player).CraftInSlot(PlayerInventories.Cursor, item =>
        {
            if (!Ready() || !ReferenceEquals(config, Config) || !ReferenceEquals(expected.Item, item)
                || Renamed(item, catalog.ByHash(item.TypeHash), text) is not { } next) return null;
            return new CraftResult(next, []);
        }, "balance-studio namesmith");
        if (Ready()) await who.Tell(result == null
            ? L("Нужен обычный редкий предмет без служебного имени. Снять можно только имя BS.",
                "Use a regular rare item without a reserved name. Only BS names can be cleared.")
            : result.Item.CustomName == null ? L("Имя снято.", "Name removed.") : L("Имя изменено.", "Name changed."));
    }

    static bool Roll(int pct) => pct >= 100 || pct > 0 && Random.Shared.Next(100) < pct;

    internal Item OnGround(Player player, Item item)
    {
        if (item.Rarity != ItemRarity.Rare || item.CustomName != null || !Enabled || !Config.NameRareItems) return item;
        var type = Game.ItemsFor(player).ByHash(item.TypeHash);
        if (!Eligible(item, type) || !Roll(Config.ItemChancePct)) return item;
        return words.Value?.Item(type!.Class, IsRu, Random.Shared) is string name ? Set(item, name, true) : item;
    }

    internal void OnCrafted(CurrencyCraftedContext ctx)
    {
        if (ctx.Preview) return;
        if (!Enabled) return;
        var before = ctx.Before;
        var after = ctx.Result;
        if (before.Rarity is not (ItemRarity.Normal or ItemRarity.Magic or ItemRarity.Rare)
            || after.Rarity is not (ItemRarity.Normal or ItemRarity.Magic or ItemRarity.Rare) || after.TypeHash != before.TypeHash
            || before.CustomName != null && !Own(before) || after.CustomName != null && !Own(after)) return;
        if (after.Rarity != ItemRarity.Rare)
        {
            if (before.Rarity == ItemRarity.Rare && Own(before) && after.ContentData?.GetValueOrDefault(Key) == before.ContentData![Key]
                && (after.CustomName == null || after.CustomName == before.CustomName)
                && SafeBase(after, Game.ItemsFor(ctx.Player).ByHash(after.TypeHash))) ctx.Result = Set(after, null, false);
            return;
        }
        if (!Config.NameRareItems || Own(before, false) || Own(after, false)
            || before.Rarity == ItemRarity.Rare && before.NameWords.SequenceEqual(after.NameWords)) return;
        var type = Game.ItemsFor(ctx.Player).ByHash(after.TypeHash);
        if (!Eligible(after, type) || !Roll(Config.ItemChancePct)) return;
        if (words.Value?.Item(type!.Class, IsRu, Random.Shared) is string name) ctx.Result = Set(after, name, true);
    }

    internal string? Monster(Player player, string variety, MonsterRarity rarity, int level, bool friendly, string? name)
    {
        if (rarity != MonsterRarity.Rare || friendly || !string.IsNullOrEmpty(name) || !Enabled
            || !Config.NameRareMonsters || !Roll(Config.MonsterChancePct)) return null;
        return words.Value?.Monster(variety, IsRu, Random.Shared);
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            state.NamesmithChanged -= Sync;
            Sync();
        }
    }
}
