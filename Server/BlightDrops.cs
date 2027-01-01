using System.Collections;
using GameServer.Core.Protocol.Instance;
using ClientTables = GameServer.Core.ClientTables;

namespace BalanceStudio;

internal static class BlightDrops
{
    internal const string Folder = "Metadata/Chests/";
    internal const string Reward = "Rotting Legion";
    internal sealed record Chest(string Suffix, string Ru, string En);

    // Chests.Name has only three shared names. Labels alone never authorize a key.
    static IEnumerable<Chest> Descriptions()
    {
        foreach (var (name, ru, en) in new[] { ("Armour", "Броня", "Armour"), ("Weapon", "Оружие", "Weapons") })
        {
            string key = "Blight" + name;
            yield return new(key + "Generic", ru, en);
            yield return new(key + "20Quality", ru + " · 20% качества", en + " · 20% quality");
            yield return new(key + "5Linked", ru + " · 5 связанных гнёзд", en + " · 5 links");
            yield return new(key + "6Linked", ru + " · 6 связанных гнёзд", en + " · 6 links");
            yield return new(key + "Unique", ru + " · уникальные", en + " · unique");
            yield return new(key + "Fractured", ru + " · расколотые", en + " · fractured");
            yield return new(key + "Veiled", ru + " · завуалированные", en + " · veiled");
            yield return new(key + "DoubleVeiled", ru + " · два завуалированных свойства", en + " · double veiled");
        }
        yield return new("BlightCurrencyLow", "Валюта низкого уровня", "Low-tier currency");
        yield return new("BlightCurrencyMid", "Валюта среднего уровня", "Mid-tier currency");
        yield return new("BlightCurrencyHigh", "Валюта высокого уровня", "High-tier currency");
        yield return new("BlightDivinationCardsStackedDeck", "Колоды карт", "Stacked Decks");
        yield return new("BlightEssences", "Сущности", "Essences");
        yield return new("BlightEssenceCorrupted", "Осквернённые сущности", "Corrupted essences");
        yield return new("BlightFragments", "Фрагменты", "Fragments");
        yield return new("BlightGems6To9Quality", "Камни · 6–9% качества", "Gems · 6–9% quality");
        yield return new("BlightGems10To14Quality", "Камни · 10–14% качества", "Gems · 10–14% quality");
        yield return new("BlightGems15To20Quality", "Камни · 15–20% качества", "Gems · 15–20% quality");
        yield return new("BlightGemsHighLevel", "Камни высокого уровня", "High-level gems");
        yield return new("BlightGemsHighQuality", "Камни высокого качества", "High-quality gems");
        yield return new("BlightGemsHighLevelQuality", "Камни высокого уровня и качества", "High-level quality gems");
        yield return new("BlightGemsGCPGem", "Камни и призмы камнереза", "Gems and Gemcutter’s Prisms");
        yield return new("BlightMaps", "Карты", "Maps");
        yield return new("BlightMapsCorruptedRare8Mods", "Осквернённые карты с 8 свойствами", "Corrupted maps · 8 modifiers");
        yield return new("BlightMapsUnique", "Уникальные карты", "Unique maps");
        yield return new("BlightMushrunes", "Масла Скверны", "Blight oils");
        yield return new("BlightScarabs", "Скарабеи", "Scarabs");
        yield return new("BlightTrinkets", "Украшения", "Trinkets");
        yield return new("BlightTrinketsJewels", "Украшения · самоцветы", "Trinkets · jewels");
        yield return new("BlightTrinketsFractured", "Расколотые украшения", "Fractured trinkets");
        yield return new("BlightTrinketsFracturedJewel", "Расколотые самоцветы", "Fractured jewels");
        yield return new("BlightTrinketsVeiled", "Завуалированные украшения", "Veiled trinkets");
        yield return new("BlightTrinketsDoubleVeiled", "Украшения с двумя завуалированными свойствами", "Double-veiled trinkets");
        yield return new("BlightTrinketsUniques", "Уникальные украшения", "Unique trinkets");
        yield return new("BlightUniqueItem", "Уникальный предмет", "Unique item");
        yield return new("BlightGenericCurrencyLow", "Общие · простая валюта", "Generic · low-tier currency");
        yield return new("BlightGenericCurrencyMid", "Общие · средняя валюта", "Generic · mid-tier currency");
        yield return new("BlightGenericCurrencyHigh", "Общие · редкая валюта", "Generic · high-tier currency");
        yield return new("BlightGenericQualityCurrencyLow", "Общие · валюта качества", "Generic · quality currency");
        yield return new("BlightGenericGemQuality", "Общие · камни с качеством", "Generic · quality gems");
        yield return new("BlightGenericMap", "Общие · карты", "Generic · maps");
        yield return new("BlightGenericTrinkets", "Общие · украшения", "Generic · trinkets");
        yield return new("BlightGenericArmour", "Общие · броня", "Generic · armour");
        yield return new("BlightGenericWeapons", "Общие · оружие", "Generic · weapons");
    }

    // RewardPoolRow lives in Storage, outside the mod SDK. Read the public gateway
    // snapshot like CurrencyShares. An absent, disabled or empty pool confirms no keys.
    internal static HashSet<string> ActivePool(object data)
    {
        var active = new HashSet<string>(StringComparer.Ordinal);
        if (data.GetType().GetProperty("RewardPoolsOrEmpty")?.GetValue(data) is IDictionary pools
            && pools["blight_chest_types"] is IEnumerable rows)
            foreach (object row in rows)
            {
                var type = row.GetType();
                if (type.GetProperty("Enabled")?.GetValue(row) is true
                    && type.GetProperty("Weight")?.GetValue(row) is double weight && weight > 0 && double.IsFinite(weight)
                    && type.GetProperty("EntryId")?.GetValue(row) is string key) active.Add(key);
            }
        return active;
    }

    sealed record Index(object Snapshot, Chest[] Chests, string[] Suffixes, Dictionary<string, string> ById);
    static Index? _index;
    static Index Current
    {
        get
        {
            var data = DropDataProvider.Default.Current;
            var index = Volatile.Read(ref _index);
            if (index != null && ReferenceEquals(index.Snapshot, data)) return index;
            var known = ClientTables.TableOrEmpty("BlightChestTypes").Select(row => row.Int("ChestsKey")).ToHashSet();
            var labels = Descriptions().ToDictionary(c => c.Suffix, StringComparer.Ordinal);
            var active = ActivePool(data);
            var dedicated = ClientTables.TableOrEmpty("BlightRewardTypes")
                .Select(row => row.Text("Id")).Where(id => id?.StartsWith("HardMode", StringComparison.Ordinal) == true)
                .Select(id => "BlightChest" + id).ToHashSet(StringComparer.Ordinal);
            dedicated.UnionWith(["BlightMushrunesBlightRavaged", "BlightFaridunChest", "BlightFaridunBossChest"]);

            Dictionary<string, string> byId = new(StringComparer.Ordinal);
            foreach (var row in ClientTables.TableOrEmpty("Chests"))
            {
                if (row.Text("Id") is not { } id || !id.StartsWith(Folder + "Blight", StringComparison.Ordinal)) continue;
                string key = id[Folder.Length..];
                if (known.Contains(row.Index) && active.Contains(key) && labels.ContainsKey(key)) byId[id] = key;
                else if (known.Contains(row.Index) && dedicated.Contains(key)
                    || key is "BlightTowerChestRank1" or "BlightTowerChestRank2" or "BlightTowerChestRank3" or "BlightTowerChestRank4")
                    byId[id] = ""; // fixed rewards inherit the general league multiplier
            }
            string[] suffixes = [.. byId.Values.Where(k => k.Length > 0).Order(StringComparer.Ordinal)];
            index = new(data, [.. suffixes.Select(k => labels[k])], suffixes, byId);
            Volatile.Write(ref _index, index);
            return index;
        }
    }

    internal static IReadOnlyList<Chest> Catalog => Current.Chests;
    internal static IReadOnlyList<string> Suffixes => Current.Suffixes;
    internal static bool Known(string suffix) => Array.BinarySearch(Current.Suffixes, suffix, StringComparer.Ordinal) >= 0;

    internal static bool Resolve(TargetedDropsConfig rules, string kind, string id, ref double multiplier)
    {
        if ((!rules.BlightActive && !rules.RottingActive) || kind != "chest" || string.IsNullOrEmpty(id)
            || !Current.ById.TryGetValue(id, out var key)) return false;
        if (rules.BlightActive && key.Length > 0 && rules.BlightMultipliers.TryGetValue(key, out double factor))
            multiplier = factor;
        return true;
    }

    // Game.MapModsOf uses KeptAreaStats first, then the map opening, on the matching
    // layout only. Decline the encounter's non-map fallback when the source is ambiguous.
    internal static int MapLevel(Player player)
    {
        if (Game.MapRunOf(player) is not { } run || string.IsNullOrEmpty(run.Area.Id)
            || run.Area.Id != player.Layout.Id || Game.MapModsOf(player)?.Stats is not { } stats
            || stats.GetValueOrDefault(Stat.IsBlightedMap) <= 0 && stats.GetValueOrDefault(Stat.IsUberBlightedMap) <= 0)
            return 0;
        int level = stats.GetValueOrDefault(Stat.MapItemLevelOverride);
        if (level <= 0) level = run.Area.Level;
        if (level <= 0)
        {
            // ServerLevels returns 1 even when WorldAreas has no such id.
            if (!ServerLevels.IsMapArea(run.Area.Id)) return 0;
            level = ServerLevels.AreaLevel(run.Area.Id);
            if (level <= 1) return 0;
        }
        return Math.Clamp(level, 0, 100);
    }

    internal static bool ProtectExisting(Player player, List<ItemDrops.Drop> drops)
    {
        bool found = false;
        foreach (var d in drops)
            if (d.Item.Rarity == ItemRarity.Unique && Game.UniquesFor(player).DefinitionOf(d.Item)?.Name == Reward)
            {
                ItemDropPipeline.ProtectTargeted(d.Item);
                found = true;
            }
        return found;
    }

    internal static void Roll(LootBalanceHooks hooks, LootBalanceConfig loot, Player player,
        List<ItemDrops.Drop> drops, DropContext context, double chance, Random rng)
    {
        if (drops.Count == 0 || ProtectExisting(player, drops)) return;
        int level = MapLevel(player);
        if (level == 0 || Game.UniquesFor(player).Find(Reward) is not { } def
            || !TargetedReward.Allowed(hooks, loot, player, def, context) || rng.NextDouble() * 100 >= chance) return;
        if (Game.UniquesFor(player).Create(def with { ItemLevel = (byte)level }, rng) is not { } raw
            || Game.ItemsFor(player).ByHash(raw.TypeHash) is not { Supported: true } type) return;
        var item = raw with { ItemLevel = (byte)level, Identified = false };
        ItemDropPipeline.ProtectTargeted(item);
        drops.Add(new(item, type));
    }
}
