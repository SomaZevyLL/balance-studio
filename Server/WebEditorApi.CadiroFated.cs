using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    CadiroFatedCatalogBridge EffectiveCadiroFatedCatalog =>
        _cadiroFatedCatalog ??= new CadiroFatedCatalogBridge(_lootCatalog);

    object BuildCadiroFatedConfigPayload(CadiroFatedConfig? draft = null)
    {
        var cfg = draft ?? _state.Current.EffectiveCadiroFated;
        var catalog = EffectiveCadiroFatedCatalog;
        var tierCounts = catalog.RegularTierCounts();

        var pool = catalog.OfferPool(cfg);
        var (fatedPct, regularPct, currencyPct) = pool.Percent();
        var tierChances = CadiroFatedConfig.ComputeTierChances(cfg, tierCounts);

        double totalFatedWeight = 0.0;
        var effectiveWeights = new double[catalog.FatedUniques.Count];
        for (int i = 0; i < catalog.FatedUniques.Count; i++)
        {
            double w = catalog.EffectiveFatedWeight(cfg, catalog.FatedUniques[i]);
            effectiveWeights[i] = w;
            if (w > 0.0) totalFatedWeight += w;
        }

        var fatedItems = new List<object>(catalog.FatedUniques.Count);
        int enabledFatedCount = 0;
        for (int i = 0; i < catalog.FatedUniques.Count; i++)
        {
            var e = catalog.FatedUniques[i];
            var ov = catalog.TryGetOverride(cfg, e);
            double effWeight = effectiveWeights[i];
            if (effWeight > 0.0) enabledFatedCount++;
            double effChancePct = pool.Fated > 0 && totalFatedWeight > 0.0 && effWeight > 0.0
                ? Math.Round(effWeight / totalFatedWeight * 100.0, 2)
                : 0.0;
            int baseGold = catalog.EffectiveFatedBasePrice(cfg, e);
            long effGold = cfg.ApplyPriceMultiplier(baseGold);
            fatedItems.Add(new
            {
                e.Id,
                e.Name,
                e.BaseUniqueName,
                e.BaseTypeId,
                e.BaseTypeName,
                e.RequiredLevel,
                e.DefaultWeight,
                EffectiveWeight = effWeight,
                EffectiveChancePct = effChancePct,
                e.DefaultGoldPrice,
                OverrideGoldPrice = ov?.GoldPrice,
                BaseGoldPrice = baseGold,
                EffectiveGoldPrice = effGold,
                Enabled = pool.Fated > 0 && effWeight > 0.0,
            });
        }

        var tiers = CadiroFatedConfig.ValidTiers.Select(t => new
        {
            Tier = t,
            Weight = cfg.GetTierWeight(t),
            ChancePct = pool.Regular > 0 ? tierChances.GetValueOrDefault(t, 0.0) : 0,
            BaseGoldPrice = cfg.GetTierGoldPrice(t),
            EffectiveGoldPrice = cfg.ApplyPriceMultiplier(cfg.GetTierGoldPrice(t)),
            PoolCount = tierCounts.GetValueOrDefault(t, 0),
        }).ToArray();

        return new
        {
            Ok = true,
            Config = cfg,
            CategoryChances = new
            {
                FatedPct = fatedPct,
                RegularUniquePct = regularPct,
                CurrencyPct = currencyPct,
            },
            Tiers = tiers,
            MaxGoldPrice = CadiroFatedConfig.MaxGoldPrice,
            CurrencyOffers = catalog.CurrencyOffers.Select(c => new
            {
                c.Id, c.Name, c.StackSize, c.DefaultGoldPrice,
                EffectiveGoldPrice = cfg.ApplyPriceMultiplier(c.DefaultGoldPrice),
            }).ToArray(),
            FatedItems = fatedItems,
            Catalog = new
            {
                FatedTotalCount = catalog.FatedUniques.Count,
                FatedWeightedCount = enabledFatedCount,
                FatedEnabledCount = pool.Fated > 0 ? enabledFatedCount : 0,
                RegularUniqueCount = tierCounts.Values.Sum(),
                CurrencyOfferCount = catalog.CurrencyOffers.Count,
                GuardVarietyCount = catalog.GuardMonsterIds.Count,
                GoldChestTypeCount = catalog.GoldChestIds.Count,
                CadiroNpcAvailable = catalog.CadiroNpcAvailable,
                GoldCurrencyAvailable = catalog.GoldCurrencyAvailable,
            },
        };
    }

    async Task<bool> TryHandleCadiroFatedApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/restored/cadiro-fated/config")
        {
            await WriteJsonAsync(ctx, 200, BuildCadiroFatedConfigPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path is "/api/restored/cadiro-fated/config" or "/api/restored/cadiro-fated/preview")
        {
            CadiroFatedConfig? req;
            try
            {
                req = await ReadJsonAsync<CadiroFatedConfig>(ctx).ConfigureAwait(false);
            }
            catch
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Invalid JSON payload" }).ConfigureAwait(false);
                return true;
            }
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            if (path == "/api/restored/cadiro-fated/preview")
            {
                await WriteJsonAsync(ctx, 200, BuildCadiroFatedConfigPayload(CadiroFatedConfig.Normalize(req)));
                return true;
            }
            _state.SetCadiroFatedConfig(req);
            await WriteJsonAsync(ctx, 200, BuildCadiroFatedConfigPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/restored/cadiro-fated/reset")
        {
            _state.ResetCadiroFatedConfig();
            await WriteJsonAsync(ctx, 200, BuildCadiroFatedConfigPayload()).ConfigureAwait(false);
            return true;
        }

        return false;
    }
}
