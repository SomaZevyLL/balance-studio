using System.Diagnostics;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    // Editor listener only, after CheckAuthorization. The guest FilterApi stays separate.
    async Task<bool> TryHandleLootAnalysisAsync(StudioHttpContext ctx, string method, string path)
    {
        if (path is not ("/api/loot/analysis/explain" or "/api/loot/analysis/shares")) return false;
        bool explain = path == "/api/loot/analysis/explain";
        var request = ctx.Request;
        if (method != "POST" || request.ContentType?.Split(';')[0] != "application/json"
            || request.ContentLength64 < 1 || request.ContentLength64 > (explain ? 1048576 : 65536))
        {
            await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "analysis_input" });
            return true;
        }
        object result;
        int status = 200;
        try
        {
            var current = _state.Current;
            long version = _state.Version, generation = ModHost.ReloadGeneration;
            var data = DropDataProvider.Default.Current;
            long overlays = DropDataProvider.Default.Overlays.Revision;
            if (explain)
            {
                var req = await ReadJsonAsync<FilterRequest>(ctx) ?? throw new InvalidDataException();
                var external = ExternalFilterAnalysis.Parse(req.Input);
                var config = req.Config ?? new();
                var studio = new LootFilterEngine(config, LootFilterCatalog.Prepare(FilterRows(), config));
                var sample = await SimulateFilter(req, readExternalSettings: false);
                long start = Stopwatch.GetTimestamp();
                var rows = sample.Select(drop =>
                {
                    var trace = external.Decide(drop, start);
                    var reference = studio.Explain(drop);
                    return new
                    {
                        drop.BaseType, drop.StackSize, drop.Rarity, trace.Show, trace.Protection, trace.Chain,
                        Studio = reference.Show, Changed = reference.Show != trace.Show
                    };
                }).ToArray();
                result = new { Ok = true, Blocks = external.Count, external.UnsupportedLine, Rows = rows };
            }
            else
            {
                var req = await ReadJsonAsync<CurrencyShares.Request>(ctx) ?? throw new InvalidDataException();
                result = CurrencyShares.Preview(req, current.Loot, _lootHooks);
            }
            if (!ReferenceEquals(current, _state.Current) || version != _state.Version || generation != ModHost.ReloadGeneration
                || !ReferenceEquals(data, DropDataProvider.Default.Current) || overlays != DropDataProvider.Default.Overlays.Revision)
                result = new { Ok = false, Code = "simulation_changed" };
        }
        catch (ExternalFilterAnalysis.Invalid ex)
        {
            result = new { Ok = false, Code = ex.Message, ex.Line };
            status = 400;
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or ArgumentException or NullReferenceException)
        {
            result = new { Ok = false, Code = "analysis_input" };
            status = 400;
        }
        await WriteJsonAsync(ctx, status, result);
        return true;
    }
}
