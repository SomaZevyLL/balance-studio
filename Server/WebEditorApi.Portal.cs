namespace BalanceStudio;

// Small read models of /api/portal/summary. Never serialize a player record,
// raw server configuration or the editor's diagnostic payload on the guest origin.
public sealed partial class WebEditorServer
{
    object PortalHighlights(BalanceSnapshot snap)
    {
        bool published = snap.Ladder.Enabled && _ladderService is not null;
        List<LadderCharacterRow> roster = published
            ? _ladderService!.BuildAllRows(includeHidden: false, includeShadowBanned: false) : [];
        var leagues = roster.Select(c => c.League).Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase).Take(2).ToList();
        var campaign = snap.Difficulty.Campaign;
        var fast = snap.FastCampaign;
        var mirage = snap.EffectiveMirageRestored;
        return new
        {
            League = leagues.Count == 1 ? leagues[0] : null,
            LeagueStartUtc = published && roster.Count > 0
                ? _ladderService!.GetEffectiveLeagueStartUtc(roster).ToString("O") : null,
            Online = published ? roster.Count(c => c.IsOnline) : (int?)null,
            Characters = published ? roster.Count : (int?)null,
            Leaders = roster.OrderByDescending(c => c.EffectiveLevel).ThenByDescending(c => c.Experience)
                .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase).Take(3)
                .Select(c => new { c.Name, c.ClassName, c.AscendancyName, c.Level, c.ParagonLevel }).ToArray(),
            ActsXp = campaign.Enabled ? campaign.ActsXpMultiplier : 1,
            FastCampaignXp = fast.Enabled && fast.Experience > 1 && _campaignEngine?.OriginalFastCampaignActive != true
                ? fast.Experience : 1,
            LootQuantity = snap.Loot.Global.Quantity,
            ActiveLeagueGroups = CountActiveLeagueGroups(snap.Leagues),
            Mirage = mirage.Enabled ? new
            {
                mirage.BaseChancePct, mirage.GuaranteeOnMaps, mirage.MinAreaLevel, mirage.WishChoicesCount,
                mirage.AstralChainCount, mirage.RewardMultiplier
            } : null
        };
    }

    object PortalWishes(BalanceSnapshot snap)
    {
        var cfg = snap.EffectiveMirageRestored;
        var pool = MirageRestoredEngine.GetActiveWishCatalog(cfg);
        return new
        {
            cfg.Enabled, cfg.BaseChancePct, cfg.GuaranteeOnMaps, cfg.MinAreaLevel,
            cfg.AstralChainCount, cfg.WishChoicesCount, cfg.RewardMultiplier,
            cfg.EnableExtendedWishes, cfg.EnableSpecialEncounters, cfg.SigilWeightBonusPct,
            Wishes = MirageRestoredEngine.WishCatalog.Select(w =>
            {
                var sigil = MirageRestoredEngine.GetSigilInfo(w.Sigil);
                return new
                {
                    w.Id, w.NameRu, w.NameEn, w.EffectRu, w.EffectEn, w.MinAreaLevel,
                    SigilNameRu = sigil?.NameRu, SigilNameEn = sigil?.NameEn,
                    IconArt = IconCatalog.ByBaseId(w.GuaranteedItemId),
                    CoinArt = IconCatalog.ByBaseId(sigil?.CoinItemId),
                    Available = cfg.Enabled && pool.Contains(w) && MirageRestoredEngine.AllowedWish(cfg, w, 0)
                };
            }).ToArray()
        };
    }

    object PortalUniques(BalanceSnapshot snap)
    {
        var overrides = _uniqueCatalog.ResolveOverrideMap(snap.UniquesByKey);
        return new
        {
            Uniques = _uniqueCatalog.All.Select(u =>
            {
                var source = _lootCatalog.UniqueByKey(u.Key);
                double weight = source?.BaseWeight ?? _lootCatalog.StockUniqueWeight(u.Name);
                double factor = snap.Loot.UniqueWeights.GetValueOrDefault(u.Key)?.GlobalFactor ?? 1;
                double boost = LootCatalogBridge.TierMult("unique", weight, snap.Loot.TierBoosts);
                return new
                {
                    u.Key, u.Name, u.BaseName, u.Category, u.DefaultRequiredLevel,
                    IconArt = IconCatalog.ForUnique(u.Name, u.BaseTypeId, u.BaseName),
                    Tier = LootCatalogBridge.TierOf(weight * factor * boost),
                    Boss = u.StockDefinition.EncounterOnly,
                    Modified = overrides.ContainsKey(u.Key) || factor != 1 || boost != 1
                };
            }).ToArray()
        };
    }
}
