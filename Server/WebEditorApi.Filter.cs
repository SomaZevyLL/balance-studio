using System.Net;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    readonly object filterGate = new();
    BalanceSnapshot? filterState;
    bool filterExternal;
    object? filterData;
    List<FilterRow>? filterRows;

    internal List<FilterRow> FilterRows()
    {
        lock (filterGate)
        {
            var state = _state.Current;
            bool external = AfflictionEngine.External;
            var data = DropDataProvider.Default.Current;
            if (filterRows != null && filterState is { } previous
                && ReferenceEquals(previous.Loot, state.Loot)
                && ReferenceEquals(previous.Awakened, state.Awakened)
                && ReferenceEquals(previous.Affliction, state.Affliction)
                && ReferenceEquals(previous.Cosmetics.Drops, state.Cosmetics.Drops)
                && filterExternal == external
                && ReferenceEquals(filterData, data)) return filterRows;
            filterRows = LootFilterCatalog.Build(state, _lootCatalog, _catalog, _cosmeticsDrops);
            filterState = state;
            filterExternal = external;
            filterData = data;
            return filterRows;
        }
    }

    Task FilterApi(HttpListenerContext ctx) => ServeFilter(ctx, FilterRows, SimulateFilter);

    // Preserve stock ordering and omissions. Identical rows cost only an index.
    internal static object[] StockRefs(List<FilterRow> rows, List<FilterRow> stock)
    {
        var indices = new Dictionary<FilterRow, int>();
        for (int i = 0; i < rows.Count; i++) indices[rows[i]] = i;
        return stock.Select(r => indices.TryGetValue(r, out int i) ? (object)i : r).ToArray();
    }

    // One default response per immutable source. User drafts never enter this cache.
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<List<FilterRow>, FilterResponse> filterJson = new();

    // A version and its payload always belong to the same immutable row list, even across concurrent saves.
    sealed class FilterResponse(List<FilterRow> rows)
    {
        internal readonly string Version = Guid.NewGuid().ToString("N");
        byte[]? bytes;
        internal byte[] Json => LazyInitializer.EnsureInitialized(ref bytes, Build);

        byte[] Build()
        {
            var cfg = new LootFilterConfig();
            var prepared = LootFilterCatalog.Prepare(rows, cfg);
            var stock = LootFilterCatalog.Prepare(rows, cfg with { Balance = false });
            return JsonSerializer.SerializeToUtf8Bytes(new
            {
                Ok = true,
                Version, Config = cfg, Rows = prepared, ShiftCount = prepared.Count(r => r.TierShifted), StockRefs = StockRefs(prepared, stock),
                FilterStyle.Themes, FilterStyle.Colors, FilterStyle.Shapes,
                Palettes = Enumerable.Range(0, 6).Select(FilterStyle.Palette), Fields = LootFilterEngine.Fields.Split()
            }, JsonOptions);
        }
    }

    static FilterResponse ResponseFor(List<FilterRow> rows) => filterJson.GetValue(rows, static r => new(r));
    internal static byte[] FilterCatalogJson(List<FilterRow> source) => ResponseFor(source).Json;

    async Task<List<FilterDrop>> SimulateFilter(FilterRequest req)
    {
        if (req.Tier is <1 or >17 || req.Mode is not ("campaign" or "map" or "boss")) throw new InvalidDataException();
        int tier=req.Mode=="campaign"?0:req.Tier;
        int level=tier==0?35:67+tier;
        List<FilterDrop> items=[];
        if (!await _simulationGate.WaitAsync(0)) throw new InvalidDataException();
        try
        {
            var sim=new LootSimulation(_lootHooks,_lootCatalog,_catalog,_idolSystem,_synthEngine);
            var result=sim.Run(new LootSimulationRequest {Source=req.Mode=="boss"?"map_boss":"rare",AreaLevel=level,
                CharacterLevel=level,MapTier=tier,Rolls=req.Mode=="boss"?3:24},_state.Current,_state.Version,items);
            if (result.GetType().GetProperty("Ok")?.GetValue(result) is false) throw new InvalidDataException();
            return items;
        }
        finally { _simulationGate.Release(); }
    }

    internal static async Task ServeFilter(HttpListenerContext ctx,Func<List<FilterRow>> catalog,
        Func<FilterRequest,Task<List<FilterDrop>>> simulate)
    {
        var request=ctx.Request;
        string op=request.Url!.AbsolutePath["/api/filter/".Length..];
        bool get = op is "catalog" or "version";
        bool read=get || op is "generate" or "simulate" or "patch" or "evaluate";
        if (!read || (get ? request.HttpMethod!="GET" :
            request.HttpMethod!="POST" || request.ContentType?.Split(';')[0]!="application/json") ||
            request.ContentLength64 is <0 or >8388608 && request.HttpMethod=="POST")
        {
            await WriteJsonAsync(ctx,403,new {Code="filter_forbidden"});
            return;
        }
        try
        {
            if (get)
            {
                var responseData = ResponseFor(catalog());
                if (op == "version")
                {
                    await WriteJsonAsync(ctx, 200, new { Ok = true, responseData.Version });
                    return;
                }
                string tag = $"W/\"{responseData.Version}\"";
                ctx.Response.Headers["ETag"] = tag;
                ctx.Response.Headers["Vary"] = "Accept-Encoding";
                if (request.Headers["If-None-Match"] == tag)
                {
                    ctx.Response.StatusCode = 304;
                    ctx.Response.Close();
                    return;
                }
                await WriteResponseAsync(ctx, 200, "application/json; charset=utf-8", responseData.Json);
                return;
            }
            var req=await ReadJsonAsync<FilterRequest>(ctx) ?? throw new InvalidDataException();
            var cfg=req.Config ?? new();
            var source=catalog();
            var rows=LootFilterCatalog.Prepare(source,cfg);
            var engine=new LootFilterEngine(cfg,rows,op=="patch"?req.Groups ?? []:null);
            object response;
            switch (op)
            {
                case "simulate":
                    response=new {Ok=true,Items=(await simulate(req)).Take(250).Select(engine.Evaluate).ToArray()};
                    break;
                case "patch":
                    string block=engine.Generate(true);
                    response=new {Ok=true,Block=block,Text=req.Input==""?"":LootFilterEngine.Patch(req.Input,block)};
                    break;
                case "generate": response=new {Ok=true,Text=engine.Generate()}; break;
                case "evaluate":
                    if (req.Items is not {Length: >0 and <=250}) throw new InvalidDataException();
                    response=new {Ok=true,Items=req.Items.Select(engine.Evaluate).ToArray()};
                    break;
                default: throw new InvalidDataException();
            }
            await WriteJsonAsync(ctx,200,response);
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException or ArgumentException or NullReferenceException)
        {
            await WriteJsonAsync(ctx,400,new {Code="filter_invalid"});
        }
    }
}
