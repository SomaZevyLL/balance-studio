using System.Net;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    CurrencyExchangeCatalogBridge EffectiveCurrencyExchangeCatalog =>
        _currencyExchangeCatalog ??= new CurrencyExchangeCatalogBridge();

    object ActiveMarket()
    {
        var market = ExchangeRateStore.Options;
        return new { market.PatientRange, market.PatientSpeed, market.CatchUpHours, market.MaxRateAgeDays,
            market.GoldFee, market.OrderSlots, market.VolumeShare, market.SpreadScale,
            StudioOwnsOptions = _currencyExchange?.HasActiveExchangeOptions == true,
            Market = _v14Engine?.Rates?.Market(market) ?? RatesEngine.Unknown(market) };
    }

    object BuildFaustusCatalogPayload()
    {
        var catalog = EffectiveCurrencyExchangeCatalog;
        var cfg = _state.Current.EffectiveCurrencyExchange;
        return new
        {
            Ok = true,
            Version = _state.Version,
            Config = cfg,
            ProcessScope = ProcessSettingsScope.Labels(),
            ActiveMarket = ActiveMarket(),
            TotalItems = catalog.Items.Count,
            Categories = catalog.Categories,
            Items = catalog.Items,
            Presets = catalog.Presets,
        };
    }

    async Task<bool> TryHandleCurrencyExchangeApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/faustus/catalog")
        {
            await WriteJsonAsync(ctx, 200, BuildFaustusCatalogPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/faustus/save")
        {
            CurrencyExchangeConfig? req;
            try
            {
                req = await ReadJsonAsync<CurrencyExchangeConfig>(ctx).ConfigureAwait(false);
            }
            catch (JsonException)
            {
                req = null;
            }

            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }

            var saved = _state.SetCurrencyExchangeConfig(req);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Config = saved,
                ActiveMarket = ActiveMarket(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/faustus/reset")
        {
            _state.ResetCurrencyExchangeConfig();
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Config = _state.Current.EffectiveCurrencyExchange,
                ActiveMarket = ActiveMarket(),
            }).ConfigureAwait(false);
            return true;
        }

        return false;
    }
}
