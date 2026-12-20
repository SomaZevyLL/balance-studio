using GameServer.Core;

namespace BalanceStudio;

public sealed record ExchangeItemEntry(
    string Id,
    uint Hash,
    string Name,
    string CategoryId,
    string CategoryName,
    string SubCategoryId,
    string SubCategoryName,
    uint GoldFee,
    bool ItemsPerGold,
    string? IconArt);

public sealed record ExchangeCategoryEntry(
    string Id,
    string Name,
    int Count);

public sealed record ExchangeAllowlistPreset(
    string Id,
    string NameRu,
    string NameEn,
    string DescriptionRu,
    string DescriptionEn,
    string[] ItemIds,
    string[] PayItemIds);

/// <summary>
/// Read-only bridge over client.db CurrencyExchange, CurrencyExchangeCategories, and BaseItemTypes.
/// Provides O(1) lookup between item HASH32 and BaseItemTypes.Id for zero-alloc packet checks.
/// </summary>
public sealed class CurrencyExchangeCatalogBridge
{
    static readonly string[] BasicSsfCurrencyIds =
    [
        "Metadata/Items/Currency/CurrencyIdentification",
        "Metadata/Items/Currency/CurrencyPortal",
        "Metadata/Items/Currency/CurrencyUpgradeToMagic",
        "Metadata/Items/Currency/CurrencyAddModToMagic",
        "Metadata/Items/Currency/CurrencyRerollMagic",
        "Metadata/Items/Currency/CurrencyUpgradeRandomly",
        "Metadata/Items/Currency/CurrencyUpgradeMagicToRare",
        "Metadata/Items/Currency/CurrencyUpgradeToRare",
        "Metadata/Items/Currency/CurrencyUpgradeToRareAndSetSockets",
        "Metadata/Items/Currency/CurrencyRerollRare",
        "Metadata/Items/Currency/CurrencyConvertToNormal",
        "Metadata/Items/Currency/CurrencyPassiveRefund",
        "Metadata/Items/Currency/CurrencyAtlasPassiveRefund",
        "Metadata/Items/Currency/CurrencyCorrupt",
        "Metadata/Items/Currency/CurrencyRerollSocketColours",
        "Metadata/Items/Currency/CurrencyRerollSocketNumbers",
        "Metadata/Items/Currency/CurrencyRerollSocketLinks",
        "Metadata/Items/Currency/CurrencyRerollImplicit",
        "Metadata/Items/Currency/CurrencyInstillingOrb",
        "Metadata/Items/Currency/CurrencyEnkindlingOrb",
        "Metadata/Items/Currency/CurrencyArmourQuality",
        "Metadata/Items/Currency/CurrencyWeaponQuality",
        "Metadata/Items/Currency/CurrencyFlaskQuality",
        "Metadata/Items/Currency/CurrencyGemQuality",
        "Metadata/Items/Currency/CurrencyMapQuality",
        "Metadata/Items/Currency/CurrencyRerollMapType",
        "Metadata/Items/Currency/CurrencyAddModToRare",
        "Metadata/Items/Currency/CurrencyRemoveMod",
        "Metadata/Items/Currency/CurrencyModValues",
    ];

    static readonly string[] CraftingOrbsOnlyIds =
    [
        "Metadata/Items/Currency/CurrencyUpgradeToMagic",
        "Metadata/Items/Currency/CurrencyAddModToMagic",
        "Metadata/Items/Currency/CurrencyRerollMagic",
        "Metadata/Items/Currency/CurrencyUpgradeMagicToRare",
        "Metadata/Items/Currency/CurrencyUpgradeToRare",
        "Metadata/Items/Currency/CurrencyRerollRare",
        "Metadata/Items/Currency/CurrencyConvertToNormal",
        "Metadata/Items/Currency/CurrencyCorrupt",
        "Metadata/Items/Currency/CurrencyRerollSocketColours",
        "Metadata/Items/Currency/CurrencyRerollSocketNumbers",
        "Metadata/Items/Currency/CurrencyRerollSocketLinks",
        "Metadata/Items/Currency/CurrencyRerollImplicit",
        "Metadata/Items/Currency/CurrencyInstillingOrb",
        "Metadata/Items/Currency/CurrencyEnkindlingOrb",
        "Metadata/Items/Currency/CurrencyAddModToRare",
        "Metadata/Items/Currency/CurrencyRemoveMod",
        "Metadata/Items/Currency/CurrencyModValues",
        "Metadata/Items/Currency/CurrencyEldritchRerollRare",
        "Metadata/Items/Currency/CurrencyEldritchAddModToRare",
        "Metadata/Items/Currency/CurrencyEldritchRemoveMod",
        "Metadata/Items/Currency/CurrencyFractureRare",
        "Metadata/Items/Currency/CurrencyRerollRareVeiledChaos",
        "Metadata/Items/Currency/CurrencyRerollRareVeiled",
    ];

    public IReadOnlyList<ExchangeItemEntry> Items { get; }
    public IReadOnlyList<ExchangeCategoryEntry> Categories { get; }
    public IReadOnlyDictionary<uint, ExchangeItemEntry> ByHash { get; }
    public IReadOnlyDictionary<string, ExchangeItemEntry> ById { get; }
    public IReadOnlyDictionary<string, uint> HashById { get; }
    public IReadOnlyList<ExchangeAllowlistPreset> Presets { get; }

    public CurrencyExchangeCatalogBridge()
    {
        var items = new List<ExchangeItemEntry>();
        var byHash = new Dictionary<uint, ExchangeItemEntry>();
        var byId = new Dictionary<string, ExchangeItemEntry>(StringComparer.OrdinalIgnoreCase);
        var hashById = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);

        if (ClientTables.Has("CurrencyExchange") && ClientTables.Has("BaseItemTypes"))
        {
            var exchangeRows = ClientTables.Table("CurrencyExchange");
            var baseTypes = ClientTables.Table("BaseItemTypes");
            var categories = ClientTables.Has("CurrencyExchangeCategories")
                ? ClientTables.Table("CurrencyExchangeCategories")
                : null;

            for (int i = 0; i < exchangeRows.Count; i++)
            {
                var row = exchangeRows[i];
                if (row.IsNull("Item")) continue;
                if (!row.Bool("EnabledInStandardLeague") && !row.Bool("EnabledInChallengeLeague")) continue;

                int itemRowIdx = row.Int("Item");
                if (itemRowIdx < 0 || itemRowIdx >= baseTypes.Count) continue;

                var bit = baseTypes[itemRowIdx];
                string? id = bit.TextOrNull("Id");
                if (string.IsNullOrWhiteSpace(id)) continue;

                string name = bit.TextOrNull("Name") ?? id;
                uint hash = bit.UInt("HASH32");
                if (hash == 0) hash = ItemCatalog.ComputeHash32(id);
                if (hash == 0 || byHash.ContainsKey(hash)) continue;

                string catId = "Other";
                string catName = "Other";
                if (categories is not null && !row.IsNull("Category"))
                {
                    int catIdx = row.Int("Category");
                    if (catIdx >= 0 && catIdx < categories.Count)
                    {
                        catId = categories[catIdx].TextOrNull("Id") ?? catId;
                        catName = categories[catIdx].TextOrNull("Name") ?? catId;
                    }
                }

                string subId = catId;
                string subName = catName;
                if (categories is not null && !row.IsNull("SubCategory"))
                {
                    int subIdx = row.Int("SubCategory");
                    if (subIdx >= 0 && subIdx < categories.Count)
                    {
                        subId = categories[subIdx].TextOrNull("Id") ?? subId;
                        subName = categories[subIdx].TextOrNull("Name") ?? subId;
                    }
                }

                uint goldFee = row.UInt("GoldPurchaseFee");
                bool itemsPerGold = row.Bool("__col6");
                string? iconArt = IconCatalog.ByBaseId(id);

                var entry = new ExchangeItemEntry(
                    Id: id,
                    Hash: hash,
                    Name: name,
                    CategoryId: catId,
                    CategoryName: catName,
                    SubCategoryId: subId,
                    SubCategoryName: subName,
                    GoldFee: goldFee,
                    ItemsPerGold: itemsPerGold,
                    IconArt: iconArt);

                items.Add(entry);
                byHash[hash] = entry;
                byId.TryAdd(id, entry);
                hashById.TryAdd(id, hash);
            }
        }

        items.Sort((a, b) =>
        {
            int c = StringComparer.OrdinalIgnoreCase.Compare(a.CategoryName, b.CategoryName);
            if (c != 0) return c;
            int sc = StringComparer.OrdinalIgnoreCase.Compare(a.SubCategoryName, b.SubCategoryName);
            if (sc != 0) return sc;
            return StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
        });

        var catCounts = new Dictionary<string, (string Name, int Count)>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            if (catCounts.TryGetValue(item.CategoryId, out var existing))
                catCounts[item.CategoryId] = (existing.Name, existing.Count + 1);
            else
                catCounts[item.CategoryId] = (item.CategoryName, 1);
        }

        var catList = catCounts
            .Select(kv => new ExchangeCategoryEntry(kv.Key, kv.Value.Name, kv.Value.Count))
            .OrderBy(c => c.Id == "Currency" ? 0 : c.Id == "Scarabs" ? 1 : 2)
            .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        Items = items;
        Categories = catList;
        ByHash = byHash;
        ById = byId;
        HashById = hashById;
        Presets = BuildPresets(items, byId);
    }

    static IReadOnlyList<ExchangeAllowlistPreset> BuildPresets(
        List<ExchangeItemEntry> items,
        Dictionary<string, ExchangeItemEntry> byId)
    {
        string[] FilterExisting(IEnumerable<string> ids) =>
            ids.Where(id => byId.ContainsKey(id))
               .Select(id => byId[id].Id)
               .Distinct(StringComparer.OrdinalIgnoreCase)
               .ToArray();

        string[] basic = FilterExisting(BasicSsfCurrencyIds);
        string[] scarabs = items
            .Where(i => string.Equals(i.CategoryId, "Scarabs", StringComparison.OrdinalIgnoreCase))
            .Select(i => i.Id)
            .ToArray();
        string[] basicPlusScarabs = basic.Concat(scarabs).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        string[] craftOnly = FilterExisting(CraftingOrbsOnlyIds);

        return
        [
            new ExchangeAllowlistPreset(
                Id: "ssf_basic",
                NameRu: "SSF Базовая валюта",
                NameEn: "SSF Basic Currency",
                DescriptionRu: "Основные орбы для SSF: Хаос, Алхимия, Альтерации, Очищение, Раскаяние, Ваал, Соединения, Гнёзда, Цвет, Флаконы, Возвышение, Божественная.",
                DescriptionEn: "Core SSF orbs: Chaos, Alchemy, Alteration, Scouring, Regret, Vaal, Fusing, Jeweller's, Chromatic, Flask orbs, Exalted, Divine.",
                ItemIds: basic,
                PayItemIds: []),
            new ExchangeAllowlistPreset(
                Id: "ssf_currency_scarabs",
                NameRu: "Валюта + Скарабеи",
                NameEn: "Currency + Scarabs",
                DescriptionRu: "Базовая валюта SSF и все скарабеи Атласа для таргет-фарма карт.",
                DescriptionEn: "Basic SSF currency plus all Atlas scarabs for targeted map farming.",
                ItemIds: basicPlusScarabs,
                PayItemIds: []),
            new ExchangeAllowlistPreset(
                Id: "ssf_craft_only",
                NameRu: "Только крафт-орбы",
                NameEn: "Crafting Orbs Only",
                DescriptionRu: "Только крафтовые сферы (включая Элдрич, Раскол и Вуаль), без карт, скарабеев и фрагментов.",
                DescriptionEn: "Crafting orbs only (including Eldritch, Fracturing, and Veiled orbs), without cards, scarabs, or fragments.",
                ItemIds: craftOnly,
                PayItemIds: []),
        ];
    }
}
