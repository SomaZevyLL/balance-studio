using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandleConvenienceApiAsync(HttpListenerContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/qol/config")
        {
            await WriteJsonAsync(ctx, 200, BuildConveniencePayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && (path == "/api/qol/save" || path == "/api/qol/config"))
        {
            var req = await ReadJsonAsync<ConvenienceConfig>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            _convenience.ApplyConfig(req);
            var payload = BuildConveniencePayload(ok: true);
            await WriteJsonAsync(ctx, 200, payload).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/qol/reset")
        {
            _convenience.ResetConfig();
            var payload = BuildConveniencePayload(ok: true);
            await WriteJsonAsync(ctx, 200, payload).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    object BuildConveniencePayload(bool ok = true)
    {
        var cfg = _state.Current.EffectiveConvenience;
        return new
        {
            Ok = ok,
            Version = _state.Version,
            Config = cfg,
            Meta = new
            {
                ShroudWalkerAdapterAvailable = _convenience.ShroudWalkerAdapterAvailable,
                AutoDoorsMode = _convenience.AutoDoorsMode,
                AutoDoorRadius = ConvenienceService.AutoDoorRadius,
                AutoLevelGemsCheckIntervalSeconds = AutoLevelGemsEngine.CheckIntervalSeconds,
                ConfigFilePath = BalanceStudioState.ConvenienceFilePath,
            },
        };
    }
}
