using System.Net;
using System.Text.Json;
using GameServer.Core.Chat;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    sealed record ChatBroadcastRequest(string? Message);

    async Task<bool> TryHandleChatApiAsync(HttpListenerContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/chat/config")
        {
            await WriteJsonAsync(ctx, 200, BuildChatHubPayload(ok: true)).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/chat/config")
        {
            ChatHubConfig? req;
            try
            {
                req = await ReadJsonAsync<ChatHubConfig>(ctx).ConfigureAwait(false);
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

            if (_chatHub is not null)
                _chatHub.ApplyConfig(req);
            else
                _state.SetChatHubConfig(req);

            await WriteJsonAsync(ctx, 200, BuildChatHubPayload(ok: true)).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/chat/reset")
        {
            if (_chatHub is not null)
                _chatHub.ResetConfig();
            else
                _state.ResetChatHubConfig();

            await WriteJsonAsync(ctx, 200, BuildChatHubPayload(ok: true)).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/chat/broadcast")
        {
            ChatBroadcastRequest? req;
            try
            {
                req = await ReadJsonAsync<ChatBroadcastRequest>(ctx).ConfigureAwait(false);
            }
            catch (JsonException)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Invalid JSON payload" }).ConfigureAwait(false);
                return true;
            }
            string raw = req?.Message ?? "";
            string clean = ChatWire.Clean(raw).Trim();
            if (clean.Length == 0)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Message cannot be empty" }).ConfigureAwait(false);
                return true;
            }
            if (raw.Length > ChatWire.MaxText)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = $"Message exceeds {ChatWire.MaxText} characters" }).ConfigureAwait(false);
                return true;
            }

            int recipients = _chatHub is not null
                ? await _chatHub.BroadcastSystemLineAsync(clean).ConfigureAwait(false)
                : 0;
            await WriteJsonAsync(ctx, 200, new { Ok = true, Recipients = recipients }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    object BuildChatHubPayload(bool ok = true)
    {
        var cfg = _state.Current.EffectiveChatHub;
        var status = _chatHub?.GetStatus()
            ?? new ChatHubStatus(cfg.Enabled, false, 0, 0, 0, 0, 0, 0);
        return new
        {
            Ok = ok,
            Version = _state.Version,
            Config = cfg,
            Status = status,
            ConfigFilePath = BalanceStudioState.ChatHubFilePath,
        };
    }
}
