using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    CadiroFatedCatalogBridge EffectiveCadiroFatedCatalog =>
        _cadiroFatedCatalog ??= new CadiroFatedCatalogBridge(_lootCatalog);

    object BuildCadiroFatedConfigPayload()
    {
        var cfg = _state.Current.EffectiveCadiroFated;
        var catalog = EffectiveCadiroFatedCatalog;
        var tierCounts = catalog.RegularTierCounts();

        bool hasActiveFated = catalog.HasAnyActiveFated(cfg);
        bool hasActiveRegular = catalog.HasAnyActiveRegularTier(cfg);
        bool hasActiveCurrency = catalog.CurrencyOffers.Count > 0;

        var (fatedPct, regularPct, currencyPct) = CadiroFatedConfig.ComputeCategoryChances(
            cfg, hasActiveFated, hasActiveRegular, hasActiveCurrency);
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
            double effChancePct = totalFatedWeight > 0.0 && effWeight > 0.0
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
                Enabled = effWeight > 0.0,
            });
        }

        var tiers = CadiroFatedConfig.ValidTiers.Select(t => new
        {
            Tier = t,
            Weight = cfg.GetTierWeight(t),
            ChancePct = tierChances.GetValueOrDefault(t, 0.0),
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
            FatedItems = fatedItems,
            Catalog = new
            {
                FatedTotalCount = catalog.FatedUniques.Count,
                FatedEnabledCount = enabledFatedCount,
                RegularUniqueCount = tierCounts.Values.Sum(),
                CurrencyOfferCount = catalog.CurrencyOffers.Count,
                GuardVarietyCount = catalog.GuardMonsterIds.Count,
                GoldChestTypeCount = catalog.GoldChestIds.Count,
                CadiroNpcAvailable = catalog.CadiroNpcAvailable,
                GoldCurrencyAvailable = catalog.GoldCurrencyAvailable,
            },
        };
    }

    async Task<bool> TryHandleCadiroFatedApiAsync(HttpListenerContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/restored/cadiro-fated/config")
        {
            await WriteJsonAsync(ctx, 200, BuildCadiroFatedConfigPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/restored/cadiro-fated/config")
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
