using System.Net;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    readonly CoreStatusService _coreStatus;

    Task<bool> TryHandleCoreStatusAsync(StudioHttpContext ctx, string method, string path) =>
        TryHandleCoreStatusAsync(ctx, method, path, _coreStatus,
            () => _state.Current,
            readProvider: () => ModCompatibilityRegistry.ReadLoaded(() => Volatile.Read(ref _disposed) != 0 || _shutdown.IsCancellationRequested));

    internal static async Task<bool> TryHandleCoreStatusAsync(
        StudioHttpContext ctx,
        string method,
        string path,
        CoreStatusService service,
        Func<BalanceSnapshot>? snapshotProvider = null,
        Func<IEnumerable<string>>? loadedModsProvider = null,
        Func<ModCompatibilityRegistry.LoadedRead>? readProvider = null)
    {
        if (method == "GET" && path == "/api/core-status/overview")
        {
            await WriteJsonAsync(ctx, 200, service.Read().Overview).ConfigureAwait(false);
            return true;
        }
        if (method == "GET" && path == "/api/core-status/mods")
        {
            var subsystems = snapshotProvider is null
                ? new StudioSubsystemState(false, false, false, false, false, false, false, false, false, false)
                : PublicSubsystems(snapshotProvider());
            var read = readProvider?.Invoke() ?? ModCompatibilityRegistry.Capture(new([], null, false),
                loadedModsProvider ?? (static () => []));
            var report = ModCompatibilityRegistry.Evaluate(read.Ids, subsystems, publicOnly: true) with
            {
                LastSuccessUtc = read.SuccessUtc, ReadFailed = read.Failed,
            };
            await WriteJsonAsync(ctx, 200, report).ConfigureAwait(false);
            return true;
        }
        if (method != "POST" || path != "/api/core-status/check-build") return false;

        using var reader = new StreamReader(ctx.Request.InputStream);
        var buffer = new char[8193];
        int length = await reader.ReadBlockAsync(buffer.AsMemory(), RequestToken.Value).ConfigureAwait(false);
        if (length == buffer.Length)
        {
            await WriteJsonAsync(ctx, 413, new { Code = "too_large" }).ConfigureAwait(false);
            return true;
        }
        var input = new string(buffer, 0, length).Trim();
        string[] terms;
        try
        {
            if (input.StartsWith('{') || input.StartsWith('[') || input.StartsWith('"'))
            {
                using var doc = JsonDocument.Parse(input);
                var value = doc.RootElement;
                if (value.ValueKind == JsonValueKind.Object && !value.TryGetProperty("terms", out value))
                    throw new JsonException();
                input = value.ValueKind == JsonValueKind.Array
                    ? string.Join(",", value.EnumerateArray().Select(x => x.GetString())) : value.GetString() ?? "";
            }
            terms = input.Split([',', '\r', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (terms.Length is 0 or > 64 || terms.Any(t => t.Length > 120)) throw new JsonException();
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            await WriteJsonAsync(ctx, 400, new { Code = "invalid_terms" }).ConfigureAwait(false);
            return true;
        }
        var snapshot = service.Read();
        var results = terms.Select(term => service.Check(snapshot, term)).ToArray();
        await WriteJsonAsync(ctx, 200, new { snapshot.UpdatedUtc, Results = results }).ConfigureAwait(false);
        return true;
    }

    static StudioSubsystemState PublicSubsystems(BalanceSnapshot snapshot)
    {
        // Even the generic v14 flag and active subsystem list must ignore a private-only edit.
        var cfg = MercenaryConfig.ReadFromV14(snapshot.EffectiveV14);
        if (cfg.ExileDuel)
            snapshot = snapshot with { V14 = snapshot.EffectiveV14.WithSection(MercenaryConfig.SectionSlug,
                (cfg with { ExileDuel = false, ExileDuration = 10 }).ToCanonicalJsonElement()) };
        return StudioSubsystemState.FromSnapshot(snapshot) with
        {
            Automation = null, Sentinel = false, Outfits = false, Namesmith = false, Spectres = false, TreeMultipliers = false, StashAffinities = false,
            Commands = StashAction.None
        };
    }
}
