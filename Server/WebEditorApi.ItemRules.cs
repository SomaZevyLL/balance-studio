using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    static readonly JsonSerializerOptions ItemRulesJson = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    static string[] ItemFields() => JsonSerializer.SerializeToElement(ItemRulesConfig.Default, ItemRulesJson)
        .EnumerateObject().Select(p => p.Name).ToArray();

    object ItemRulesPayload()
    {
        lock (_state.SaveLock)
        {
            var (snapshot, version) = _state.ReadVersioned();
            var runtime = _state.ItemRulesRuntime;
            var limits = JewelLimitScope.Defaults();
            return new
            {
                Ok = true, Version = version, Config = snapshot.EffectiveItemRules,
                Diagnostic = runtime == null ? "rules_unavailable" : runtime.Diagnostic,
                ProcessScope = ProcessSettingsScope.Labels(),
                JewelApi = JewelLimitScope.Available, FoulbornApi = FoulbornOverlays.Available,
                Classes = Program.Items.All.Where(b => b.Supported && !string.IsNullOrWhiteSpace(b.Class))
                    .Select(b => b.Class).Distinct().Order(StringComparer.Ordinal).ToArray(),
                Jewels = limits.Select(p => new { Key = p.Key, Stock = p.Value, Actual = LimitSettings.Default.Get(p.Key, p.Value) }).ToArray(),
                Stats = StandingBonuses.Stats.Keys, Ascendancies = runtime?.Ascendancies ?? [],
                BuilderSources = ItemBuilder.ExtraFamilies
            };
        }
    }

    object FoulbornPayload(string? key)
    {
        if (string.IsNullOrWhiteSpace(key) || _uniqueCatalog.ByKey(key) is not { } desc)
            throw new InvalidDataException("foulborn_input");
        lock (_state.SaveLock)
        {
            var engine = _state.ItemRulesRuntime?.Mutations ?? throw new InvalidDataException("rules_unavailable");
            string name = desc.Name;
            static FoulbornPair[] Pairs(IReadOnlyList<(string Original, string Foulborn)>? pairs) =>
                [.. (pairs ?? []).Select(p => new FoulbornPair(p.Original, p.Foulborn))];
            return new
            {
                Ok = true, Name = UniqueCatalog.NameKey(name), desc.Key, Base = desc.BaseTypeId,
                Conflict = engine.Conflict(name), Stock = Pairs(FoulbornOverlays.Stock(name)),
                Active = Pairs(MutatedUniqueCatalog.PairsOf(name)), Ranges = engine.PublishedRanges(name) ?? [],
                Originals = engine.Originals(name).ToArray(),
                Options = Program.Items.Mods.All.Where(FoulbornOverlays.Allowed).OrderBy(m => m.Id, StringComparer.Ordinal)
                    .Select(m => new { m.Id, Text = _uniqueCatalog.Formatter.FormatMod(m),
                        Stats = m.Stats.Select((s, i) => new { s.Name, m.RangeAt(i).Min, m.RangeAt(i).Max, Locked = m.RangeOverridden(i) }) })
                    .ToArray()
            };
        }
    }

    async Task<bool> TryHandleItemRulesAsync(StudioHttpContext ctx, string method, string path)
    {
        if (path is not ("/api/admin/item-rules" or "/api/admin/item-rules/foulborn")) return false;
        ctx.Response.Headers["Cache-Control"] = "no-store";
        try
        {
            if (method == "GET")
            {
                await WriteJsonAsync(ctx, 200, path.EndsWith("/foulborn", StringComparison.Ordinal)
                    ? FoulbornPayload(ctx.Request.QueryString["key"]) : ItemRulesPayload());
                return true;
            }
            if (path != "/api/admin/item-rules" || method != "POST" || ctx.Request.Headers["X-BS-Item-Rules"] != "1"
                || ctx.Request.ContentLength64 is < 1 or > 262144) throw new InvalidDataException("rules_input");
            if (_state.ItemRulesRuntime == null) throw new InvalidDataException("rules_unavailable");
            var data = await ReadJsonAsync<JsonElement>(ctx);
            var fields = ItemFields();
            if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty("version", out var stamp)
                || stamp.ValueKind != JsonValueKind.Number || !stamp.TryGetInt64(out var version)
                || !data.TryGetProperty("config", out var body) || body.ValueKind != JsonValueKind.Object
                || body.EnumerateObject().Count() != fields.Length
                || fields.Any(k => !body.TryGetProperty(k, out var prop) || prop.ValueKind == JsonValueKind.Null)
                || body.Deserialize<ItemRulesConfig>(ItemRulesJson) is not { } cfg) throw new InvalidDataException("rules_input");
            if (!_state.SetItemRules(cfg, version)) throw new InvalidDataException("conflict");
            await WriteJsonAsync(ctx, 200, ItemRulesPayload());
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException)
        {
            string code = ex is InvalidDataException ? ex.Message : "rules_input";
            await WriteJsonAsync(ctx, code == "conflict" || code.EndsWith("_owner", StringComparison.Ordinal) ? 409 : 422,
                new { Ok = false, Code = code });
        }
        return true;
    }
}
