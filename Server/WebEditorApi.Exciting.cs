using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandleExcitingApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/exciting/config")
        {
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                External = ExcitingBalanceConfig.External,
                Version = _state.Version,
                ProfileKeys = LootBalanceConfig.ProfileKeys,
                Config = _state.Current.Exciting,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/exciting/save")
        {
            var req = await ReadJsonAsync<ExcitingBalanceConfig>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            _state.SetExcitingConfig(req);
            await WriteJsonAsync(ctx, 200, new
            {
                External = ExcitingBalanceConfig.External,
                Ok = true,
                Version = _state.Version,
                Config = _state.Current.Exciting,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/exciting/reset")
        {
            _state.ResetAllExciting();
            await WriteJsonAsync(ctx, 200, new
            {
                External = ExcitingBalanceConfig.External,
                Ok = true,
                Version = _state.Version,
                Config = _state.Current.Exciting,
            }).ConfigureAwait(false);
            return true;
        }

        return false;
    }
}
