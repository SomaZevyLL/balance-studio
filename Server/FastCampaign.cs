using System.Collections.Frozen;
using System.Runtime.CompilerServices;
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
    // WorldAreas (3.29.3c/d), grouped by act. Unknown layouts must stay off.
    // WaveThree checks this list against the loaded client table, including its flags.
    static readonly FrozenSet<string> ActCombatIds = new string[]
    {
        "1_1_1", "1_1_2", "1_1_2a", "1_1_3", "1_1_3a", "1_1_4_0", "1_1_4_1", "1_1_5",
        "1_1_6", "1_1_7_1", "1_1_7_2", "1_1_8", "1_1_9", "1_1_9a", "1_1_11_1", "1_1_11_2",
        "1_2_1", "1_2_2", "1_2_2a", "1_2_3", "1_2_5_1", "1_2_5_2", "1_2_6_1", "1_2_6_2",
        "1_2_4", "1_2_7", "1_2_8", "1_2_9", "1_2_10", "1_2_11", "1_2_12", "1_2_13",
        "1_2_14_2", "1_2_14_3", "1_2_15",
        "1_3_1", "1_3_2", "1_3_3_1", "1_3_5", "1_3_6", "1_3_7", "1_3_8_1", "1_3_8_2",
        "1_3_9", "1_3_10_1", "1_3_13", "1_3_14_1", "1_3_14_2", "1_3_15", "1_3_17_1", "1_3_17_2",
        "1_3_18_1", "1_3_18_2",
        "1_4_1", "1_4_2", "1_4_3_1", "1_4_3_2", "1_4_3_3", "1_4_4_1", "1_4_4_3", "1_4_5_1",
        "1_4_5_2", "1_4_6_1", "1_4_6_2", "1_4_6_3", "1_4_7",
        "1_5_1", "1_5_2", "1_5_3", "1_5_3b", "1_5_4", "1_5_4b", "1_5_5", "1_5_6",
        "1_5_7", "1_5_8",
        "2_6_1", "2_6_2", "2_6_3", "2_6_4", "2_6_5", "2_6_6", "2_6_7_1", "2_6_7_2",
        "2_6_8", "2_6_9", "2_6_10", "2_6_11", "2_6_12", "2_6_13", "2_6_14", "2_6_15",
        "2_7_1", "2_7_2", "2_7_3", "2_7_4", "2_7_5_1", "2_7_5_2", "2_7_5_map", "2_7_6",
        "2_7_7", "2_7_8", "2_7_9", "2_7_10", "2_7_11", "2_7_12_1", "2_7_12_2",
        "2_8_1", "2_8_2_1", "2_8_2_2", "2_8_3", "2_8_4", "2_8_5", "2_8_6", "2_8_7_1_",
        "2_8_7_2", "2_8_8", "2_8_9", "2_8_10", "2_8_11", "2_8_12_1", "2_8_12_2", "2_8_13",
        "2_8_14",
        "2_9_1", "2_9_2", "2_9_3", "2_9_4", "2_9_5", "2_9_6", "2_9_7", "2_9_8",
        "2_9_9", "2_9_SubareaRefinery", "2_9_10_1", "2_9_10_2",
        "2_10_1", "2_10_2", "2_10_3", "2_10_4", "2_10_5", "2_10_6", "2_10_7", "2_10_8",
        "2_10_9",
    }.ToFrozenSet(StringComparer.Ordinal);

    internal static bool IsFastCampaignActCombatArea(string? id) =>
        id is not null && ActCombatIds.Contains(id);

    static bool InFastCampaignArea(Player player) =>
        IsFastCampaignActCombatArea(player.Layout?.Id) && Game.MapRunOf(player) is null;

    sealed class EntryState { public bool InCombat; }
    readonly ConditionalWeakTable<Player, EntryState> _entries = new();

    // EquipmentStatSources caches the inputs BEFORE WithPlayerStatSources.
    // Only the player's frame graph needs dirtying when a layout is reused.
    internal async Task RefreshFastCampaignAreaAsync(Player player)
    {
        bool combat = InFastCampaignArea(player);
        var entry = _entries.GetOrCreateValue(player);
        if (entry.InCombat == combat) return;
        entry.InCombat = combat;
        var fast = _state.Current.FastCampaign;
        if (!fast.Enabled || fast.Speed <= 0 || OriginalFastCampaignActive) return;
        Game.InvalidatePlayerStatSources(player);
        if (!player.Closed && !player.LeavingArea && player.Connection.PlayerSent)
            await Game.SendPlayerStatSnapshot(player, () => Game.PlayerStatsOffFrames(player), null).ConfigureAwait(false);
    }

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
                    await who.Tell(InGameText.L("Только для администраторов.", "Admins only."));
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
                    catch (BalanceSaveException) { await who.Tell(InGameText.L("Ошибка сохранения.", "Save failed.")); return; }
                }

                bool ru = InGameText.IsRu;
                var cfg = _state.Current.FastCampaign;
                string status = !cfg.Enabled
                    ? InGameText.L(ru, "выкл.", "off")
                    : OriginalFastCampaignActive
                        ? InGameText.L(ru, "приостановлено (fastcampaign)", "paused (fastcampaign)")
                        : !InFastCampaignArea(player)
                            ? InGameText.L(ru, "вне боевых зон актов 1–10", "outside Act 1–10 combat areas")
                            : cfg.Experience == 1 && cfg.Speed == 0
                                ? InGameText.L(ru, "без бонусов", "no bonuses")
                                : InGameText.L(ru, "действует здесь", "active here");
                await who.Tell(InGameText.L(ru,
                    $"[Balance Studio] {status} · XP ×{cfg.Experience} · скорость +{cfg.Speed}%\n/bs_fast on|off · /bs_fast_xp 1–100 · /bs_fast_speed 0–300 · /skipcampaign status",
                    $"[Balance Studio] {status} · XP ×{cfg.Experience} · speed +{cfg.Speed}%\n/bs_fast on|off · /bs_fast_xp 1–100 · /bs_fast_speed 0–300 · /skipcampaign status"));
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
