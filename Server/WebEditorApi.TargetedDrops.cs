using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    object TargetedPayload()
    {
        var (snapshot, version) = _state.ReadVersioned();
        return new
        {
            Ok = true, Version = version, Config = snapshot.EffectiveTargeted, External = TargetedDropsConfig.External,
            Suffixes = BlightDrops.Suffixes, Chests = BlightDrops.Catalog,
            Bosses = LegacyBossDrops.Rows.Select(r => new
            {
                r.Key, r.VarietyId, r.Unique, r.Area, r.Status, r.Supported, r.ReferencePct,
                Art = IconCatalog.ForUnique(r.Unique, r.BaseTypeId)
            }).ToArray(),
            Art = new
            {
                Rotting = IconCatalog.ForUnique("Rotting Legion"), Alliance = IconCatalog.ForUnique(ShippingDrops.Alliance),
                Tale = IconCatalog.ForUnique(ShippingDrops.Tale), Masterwork = IconCatalog.ForUnique(ShippingDrops.Masterwork)
            }
        };
    }

    // A tab owns one slice. Require every field of that slice, never overwrite its siblings.
    static TargetedDropsConfig TargetedSection(TargetedDropsConfig current, JsonElement body, string section)
    {
        string[] fields = section switch
        {
            "blight" => ["blightEnabled", "blightMultipliers", "rottingEnabled", "rottingChancePct"],
            "bosses" => ["bossesEnabled", "bossChances"],
            "shipping" => ["shippingEnabled", "allianceChancePct", "taleChancePct", "masterworkChancePct"],
            _ => throw new InvalidDataException("section")
        };
        if (body.ValueKind != JsonValueKind.Object || body.EnumerateObject().Count() != fields.Length
            || fields.Any(k => !body.TryGetProperty(k, out var value) || value.ValueKind == JsonValueKind.Null))
            throw new InvalidDataException("invalid");
        foreach (var field in body.EnumerateObject())
            if (field.Value.ValueKind == JsonValueKind.Object)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var row in field.Value.EnumerateObject())
                    if (!seen.Add(row.Name) || row.Value.ValueKind != JsonValueKind.Number)
                        throw new InvalidDataException("invalid");
            }
        var cfg = body.Deserialize<TargetedDropsConfig>(JsonOptions) ?? throw new InvalidDataException("invalid");
        return section switch
        {
            "blight" => current with { BlightEnabled = cfg.BlightEnabled, BlightMultipliers = cfg.BlightMultipliers,
                RottingEnabled = cfg.RottingEnabled, RottingChancePct = cfg.RottingChancePct },
            "bosses" => current with { BossesEnabled = cfg.BossesEnabled, BossChances = cfg.BossChances },
            _ => current with { ShippingEnabled = cfg.ShippingEnabled, AllianceChancePct = cfg.AllianceChancePct,
                TaleChancePct = cfg.TaleChancePct, MasterworkChancePct = cfg.MasterworkChancePct }
        };
    }

    async Task<bool> TryHandleTargetedDropsAsync(StudioHttpContext ctx, string method, string path)
    {
        if (path != "/api/admin/targeted-drops") return false;
        ctx.Response.Headers["Cache-Control"] = "no-store";
        try
        {
            if (method != "GET")
            {
                if (method != "POST" || ctx.Request.Headers["X-BS-Targeted-Drops"] != "1"
                    || ctx.Request.ContentLength64 is < 1 or > 65536) throw new InvalidDataException("invalid");
                var data = await ReadJsonAsync<JsonElement>(ctx);
                if (data.ValueKind != JsonValueKind.Object || data.EnumerateObject().Count() != 3
                    || !data.TryGetProperty("version", out var stamp) || stamp.ValueKind != JsonValueKind.Number
                    || !stamp.TryGetInt64(out long version) || !data.TryGetProperty("config", out var body)
                    || !data.TryGetProperty("section", out var key) || key.ValueKind != JsonValueKind.String)
                    throw new InvalidDataException("invalid");
                var next = TargetedSection(_state.Current.EffectiveTargeted, body, key.GetString()!);
                if (!_state.SetTargeted(next, version)) throw new InvalidDataException("stale");
            }
            await WriteJsonAsync(ctx, 200, TargetedPayload());
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException or IOException or UnauthorizedAccessException)
        {
            string code = ex is InvalidDataException { Message: "section" or "stale" } ? ex.Message
                : ex is InvalidDataException or JsonException ? "invalid" : "save_failed";
            await WriteJsonAsync(ctx, code == "stale" ? 409 : code == "save_failed" ? 500 : 422, new { Ok = false, Code = code });
        }
        return true;
    }
}
