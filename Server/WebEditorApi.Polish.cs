using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task HandlePolishAsync(StudioHttpContext ctx, string method)
    {
        ctx.Response.Headers["Cache-Control"] = "no-store";
        if (method is not ("GET" or "POST"))
        {
            ctx.Response.Headers["Allow"] = "GET, POST";
            await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method" });
            return;
        }
        if (method == "POST")
        {
            var data = await ReadJsonAsync<JsonElement>(ctx);
            var (snapshot, stamp) = _state.ReadVersioned();
            var prior = snapshot.EffectivePolish;
            // Each card sends only its own fields. Merge against the latest snapshot under the API mutation gate.
            if (data.ValueKind != JsonValueKind.Object) throw new JsonException();
            var fields = JsonSerializer.SerializeToNode(prior, JsonOptions)!.AsObject();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var prop in data.EnumerateObject())
            {
                if (!fields.ContainsKey(prop.Name) || !seen.Add(prop.Name)
                    || prop.Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False or JsonValueKind.Number))
                    throw new JsonException();
                fields[prop.Name] = System.Text.Json.Nodes.JsonValue.Create(prop.Value);
            }
            if (seen.Count == 0 || fields.Deserialize<PolishConfig>(JsonOptions) is not { } next)
                throw new JsonException();
            if (PolishConfig.Normalize(next) != next)
            {
                await WriteJsonAsync(ctx, 422, new { Ok = false, Code = "out_of_range" });
                return;
            }
            if (prior != next && !_state.SetPolish(next, stamp))
            {
                await WriteJsonAsync(ctx, 409, new { Ok = false, Code = "stale" });
                return;
            }
        }
        var (current, version) = _state.ReadVersioned();
        await WriteJsonAsync(ctx, 200, new { Ok = true, Config = current.EffectivePolish, Version = version });
    }
}
