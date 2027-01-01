using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandleDropFeedApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/drop-feed/config")
        {
            await WriteJsonAsync(ctx, 200, BuildDropFeedConfigPayload(includeCatalog: true)).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/drop-feed/config")
        {
            DropFeedConfig? req;
            try
            {
                req = await ReadJsonAsync<DropFeedConfig>(ctx).ConfigureAwait(false);
            }
            catch (JsonException)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Invalid JSON payload" }).ConfigureAwait(false);
                return true;
            }
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }

            if (_dropFeed is not null)
                _dropFeed.ApplyConfig(req);
            else
                _state.SetDropFeedConfig(req);

            await WriteJsonAsync(ctx, 200, BuildDropFeedConfigPayload(includeCatalog: false)).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/drop-feed/reset")
        {
            if (_dropFeed is not null)
                _dropFeed.ResetConfig();
            else
                _state.ResetDropFeedConfig();

            await WriteJsonAsync(ctx, 200, BuildDropFeedConfigPayload(includeCatalog: false)).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/drop-feed/entries")
        {
            var qs = ctx.Request.QueryString;
            long? sinceVersion = long.TryParse(qs["sinceVersion"], out long sv) && sv > 0 ? sv : null;
            string? category = qs["category"];
            string? league = qs["league"];
            string? q = qs["q"];
            string? source = qs["source"];
            string? tier = qs["tier"];
            string? period = qs["period"];

            var cfg = _state.Current.EffectiveDropFeed;
            var res = _dropFeed?.QueryAdmin(sinceVersion, category, league, q, source, tier, period)
                ?? new DropFeedQueryResult<DropFeedEntry>(1, true, [], 0, []);

            if (!res.Changed)
            {
                await WriteJsonAsync(ctx, 200, new
                {
                    Ok = true,
                    Enabled = cfg.Enabled,
                    Version = res.Version,
                    Changed = false,
                    TotalCount = res.TotalCount,
                    Entries = Array.Empty<DropFeedEntry>(),
                }).ConfigureAwait(false);
                return true;
            }

            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Enabled = cfg.Enabled,
                Version = res.Version,
                Changed = true,
                TotalCount = res.TotalCount,
                Leagues = res.Leagues,
                Entries = res.Entries,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/drop-feed/clear")
        {
            long nextVersion = _dropFeed?.Clear() ?? 1;
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = nextVersion,
            }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    object BuildDropFeedConfigPayload(bool includeCatalog)
    {
        var cfg = _state.Current.EffectiveDropFeed;
        var stats = _dropFeed?.GetStats(publicOnly: false)
            ?? new DropFeedStats(0, 1, new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));

        object? catalog = null;
        if (includeCatalog && _lootCatalog is not null)
        {
            var currencies = new List<object>();
            var cards = new List<object>();
            var scarabs = new List<object>();
            foreach (var item in _lootCatalog.Items)
            {
                var dto = new { item.Id, item.Name };
                switch (item.Category)
                {
                    case "currency": currencies.Add(dto); break;
                    case "card": cards.Add(dto); break;
                    case "scarab": scarabs.Add(dto); break;
                }
            }
            var uniques = new List<object>();
            var seenUniqueNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var u in _lootCatalog.Uniques)
            {
                if (!string.IsNullOrWhiteSpace(u.Name) && seenUniqueNames.Add(u.Name))
                    uniques.Add(new { Id = u.BaseTypeId, u.Name });
            }
            catalog = new
            {
                Uniques = uniques,
                Currencies = currencies,
                Cards = cards,
                Scarabs = scarabs,
            };
        }

        return new
        {
            Ok = true,
            Version = _state.Version,
            FeedVersion = stats.Version,
            Config = cfg,
            Stats = stats,
            Categories = DropFeedService.ValidCategories,
            Defaults = new
            {
                Unique = DropFeedConfig.DefaultUniqueAllowlist,
                Currency = DropFeedConfig.DefaultCurrencyAllowlist,
                Card = DropFeedConfig.DefaultCardAllowlist,
                Scarab = DropFeedConfig.DefaultScarabAllowlist,
                ChatExcluded = DropFeedConfig.DefaultChatExcludedCategories,
            },
            Catalog = catalog,
            ConfigFilePath = BalanceStudioState.DropFeedConfigFilePath,
            HistoryFilePath = _dropFeed?.HistoryFilePath ?? DropFeedService.DropFeedFilePath,
        };
    }

    object BuildPortalDropFeedPayload(StudioHttpContext ctx)
    {
        var cfg = _state.Current.EffectiveDropFeed;
        long curVersion = _dropFeed?.Version ?? 1;
        if (!cfg.Enabled || !cfg.ShowOnPortal)
        {
            return new
            {
                Ok = true,
                Enabled = cfg.Enabled,
                ShowOnPortal = cfg.ShowOnPortal,
                Version = curVersion,
                Changed = true,
                TotalCount = 0,
                Leagues = Array.Empty<string>(),
                Entries = Array.Empty<PublicDropFeedEntry>(),
            };
        }

        var qs = ctx.Request.QueryString;
        long? sinceVersion = long.TryParse(qs["sinceVersion"], out long sv) && sv > 0 ? sv : null;
        string? category = qs["category"];
        string? league = qs["league"];
        string? q = qs["q"];
        string? source = qs["source"];
        string? tier = qs["tier"];
        string? period = qs["period"];

        var res = _dropFeed?.QueryPortal(sinceVersion, category, league, q, source, tier, period)
            ?? new DropFeedQueryResult<PublicDropFeedEntry>(curVersion, true, [], 0, []);

        if (!res.Changed)
        {
            return new
            {
                Ok = true,
                Enabled = true,
                ShowOnPortal = true,
                Version = res.Version,
                Changed = false,
                Entries = Array.Empty<PublicDropFeedEntry>(),
            };
        }

        return new
        {
            Ok = true,
            Enabled = true,
            ShowOnPortal = true,
            Version = res.Version,
            Changed = true,
            TotalCount = res.TotalCount,
            Leagues = res.Leagues,
            Entries = qs["view"] == "overview" ? res.Entries.Take(6).ToArray() : res.Entries,
        };
    }
}
