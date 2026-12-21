using System.Net;
using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record FastCampaignConfig(bool Enabled = false, int Experience = 5, int Speed = 50)
{
    [JsonIgnore]
    public bool InRange => Experience is >= 1 and <= 100 && Speed is >= 0 and <= 300;

    public FastCampaignConfig Normalized() => this with
    {
        Experience = Math.Clamp(Experience, 1, 100),
        Speed = Math.Clamp(Speed, 0, 300),
    };
}

public sealed partial class CampaignProgressionEngine
{
    readonly object _speedLock = new();
    string _ownerId = "";
    bool _speedStateInitialized;
    bool _lastFastSpeedActive;
    int _lastFastSpeedValue;
    long _originalRevision = -1;
    bool _originalLoaded;

    // The official 1.2.0 mod owns both Experience and Stats. Hook revisions also change on hot unload.
    // Only check the host when the subscriptions change, never on every kill or stat calculation.
    public bool OriginalFastCampaignActive
    {
        get
        {
            long revision = GameEvents.Experience.Revision + GameEvents.Stats.Revision + GameEvents.PlayerStatSources.Revision;
            if (Volatile.Read(ref _originalRevision) != revision)
            {
                _originalLoaded = Program.ServerMods.IsLoaded("fastcampaign");
                Volatile.Write(ref _originalRevision, revision);
            }
            return _originalLoaded;
        }
    }

    internal static uint ScaleKillXp(uint xp, double acts, int fast) =>
        (uint)Math.Clamp(Math.Round(xp * acts * fast), 0d, uint.MaxValue);

    public void SyncFastCampaign()
    {
        lock (_speedLock)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            var cfg = _state.Current.FastCampaign;
            bool active = cfg.Enabled && cfg.Speed > 0;
            int speed = active ? cfg.Speed : 0;
            if (!_speedStateInitialized)
            {
                _speedStateInitialized = true;
                _lastFastSpeedActive = active;
                _lastFastSpeedValue = speed;
                if (active) SourceRevisionClock.Bump();
                return;
            }
            if (_lastFastSpeedActive != active || _lastFastSpeedValue != speed)
            {
                _lastFastSpeedActive = active;
                _lastFastSpeedValue = speed;
                SourceRevisionClock.Bump();
            }
        }
    }

    public async Task UpdateFastCampaignAsync(Func<FastCampaignConfig, FastCampaignConfig> update)
    {
        _state.UpdateFastCampaign(update);
        SyncFastCampaign();
        await RefreshOnlinePlayersAsync(progression: false).ConfigureAwait(false);
    }

    // Keep /fast, /fast_xp and /fast_speed available to the original mod even if it loads later.
    public void RegisterFastCommands(string ownerId, AccessControl access)
    {
        foreach (string name in new[] { "bs_fast", "bs_fast_xp", "bs_fast_speed" })
        {
            string usage = name switch
            {
                "bs_fast_xp" => "/bs_fast_xp <1-100>",
                "bs_fast_speed" => "/bs_fast_speed <0-300>",
                _ => "/bs_fast [status|on|off]",
            };
            GameEvents.Command(ownerId, name, usage, async (player, args) =>
            {
                var who = Program.PlayerOf(player);
                if (!access.CanRunBalanceStudioCommand(player, name, strictAdminOnly: true))
                {
                    await who.Tell("Только для администраторов. / Admins only.");
                    return;
                }
                if (name != "bs_fast" || (args.Length != 0 && !(args.Length == 1 && args[0].Equals("status", StringComparison.OrdinalIgnoreCase))))
                {
                    string arg = args.Length == 1 ? args[0].ToLowerInvariant() : "";
                    bool number = int.TryParse(arg, out int value);
                    Func<FastCampaignConfig, FastCampaignConfig>? update = name switch
                    {
                        "bs_fast" when arg is "on" or "off" => c => c with { Enabled = arg == "on" },
                        "bs_fast_xp" when number && value is >= 1 and <= 100 => c => c with { Experience = value },
                        "bs_fast_speed" when number && value is >= 0 and <= 300 => c => c with { Speed = value },
                        _ => null,
                    };
                    if (update is null) { await who.Tell(usage); return; }
                    try { await UpdateFastCampaignAsync(update); }
                    catch (BalanceSaveException) { await who.Tell("Ошибка сохранения. / Save failed."); return; }
                }

                var cfg = _state.Current.FastCampaign;
                string status = !cfg.Enabled ? "выкл. / off" : OriginalFastCampaignActive
                    ? "приостановлено / paused (fastcampaign)" : "вкл. / on";
                await who.Tell($"[Balance Studio] {status} · XP ×{cfg.Experience} · скорость / speed +{cfg.Speed}%"
                    + "\n/bs_fast on|off · /bs_fast_xp 1–100 · /bs_fast_speed 0–300 · /skipcampaign status");
            });
        }
    }
}

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandleFastCampaignApiAsync(HttpListenerContext ctx, string method, string path)
    {
        if (method == "POST" && path == "/api/fastcampaign/save")
        {
            var req = await ReadJsonAsync<FastCampaignConfig>(ctx).ConfigureAwait(false);
            if (req is null || !req.InRange)
            {
                await WriteJsonAsync(ctx, 400, new { Code = "fast_range", Error = "XP must be 1–100 and speed 0–300." });
                return true;
            }
            await _campaignEngine.UpdateFastCampaignAsync(_ => req).ConfigureAwait(false);
        }
        else if (method != "GET" || path != "/api/fastcampaign/config") return false;

        await WriteJsonAsync(ctx, 200, new
        {
            Ok = true,
            Config = _state.Current.FastCampaign,
            OriginalActive = _campaignEngine.OriginalFastCampaignActive,
        }).ConfigureAwait(false);
        return true;
    }
}
