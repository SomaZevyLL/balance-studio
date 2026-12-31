using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record AccessConfig
{
    public static readonly string[] DefaultWhitelist =
    [
        "oos",
        "played",
        "whois",
        "remaining",
        "age",
        "deaths",
        "passives",
        "atlaspassives",
        "hideout",
        "kingsmarch",
        "menagerie",
        "delve",
        "heist",
        "guild",
        "dnd",
        "afk",
        "autoreply",
        "help",
        "cosmetics",
        "pet",
        "idols",
        "wildwood",
        "synth_reroll",
        "harvest",
        "paragon",
        "claim",
        "bs_claim",
        "challenges",
        "bs_stats",
        "bs_affliction",
        "bs_gemcap",
        "bs_gemlock",
        "bs_autolevel",
        "skipcampaign",
        "bs_unequip_ring3", "model", "killcounter", "bs_score",
        "saresh",
        "barya",
    ];

    public static readonly string[] DefaultBlacklist =
    [
        "bs_",
        "mod",
        "module",
        "reload",
        "lastpackets",
        "gm",
        "item",
        "spawn",
        "level",
        "tp",
        "teleport",
        "quest",
        "currency",
        "scon", "overlay", "botinvite", "botleave",
    ];

    public static readonly string[] ProtectedCoreDevCommands =
    [
        "atlas_unlock",
        "atlas_complete",
        "atlas_reset",
        "atlas_scry",
        "delve_crawler",
        "sulphite",
        "delve_chart",
    ];

    public bool CommandFirewallEnabled { get; init; } = false;
    public bool AllowLockoutWithEmptyAdmins { get; init; } = false;
    public string FirewallMode { get; init; } = "whitelist"; // "whitelist" | "blacklist"
    public List<string> AdminAccounts { get; init; } = [];
    public List<string> WhitelistCommands { get; init; } = [.. DefaultWhitelist];
    public List<string> BlacklistCommands { get; init; } = [.. DefaultBlacklist];

    // Web panel authentication (stored only as PBKDF2-SHA256 hash + salt)
    public string PasswordHash { get; init; } = "";
    public string PasswordSalt { get; init; } = "";
    public int PasswordIterations { get; init; } = 100_000;
    public bool BypassPasswordOnLocalhost { get; init; } = true;

    // Network & Guest Portal
    public bool ListenExternal { get; init; } = false;
    public bool PortalPortEnabled { get; init; } = true;
    public int PortalPort { get; init; } = 7076;
    public string PortalTitle { get; init; } = "LocalExile";
    public string PortalWelcome { get; init; } = "";
    public string PublicHostHint { get; init; } = "";
    // Inherit existing rules until the administrator chooses a dedicated policy.
    public string BugCommandAccess { get; init; } = "firewall"; // "firewall" | "off" | "admins" | "all"

    public string RespecCommandAccess { get; init; } = "off"; // "off" | "admins" | "all"
    public string InGameLanguage { get; init; } = "en"; // "en" (default) | "ru"

    [JsonIgnore]
    public bool HasPassword => !string.IsNullOrEmpty(PasswordHash) && !string.IsNullOrEmpty(PasswordSalt);

    [JsonIgnore]
    public bool EmptyAdminsSafetyActive => CommandFirewallEnabled && (AdminAccounts is null || AdminAccounts.Count == 0) && !AllowLockoutWithEmptyAdmins;
}

public sealed record AccessLogEntry(
    string Timestamp,
    string Account,
    string Character,
    string Command,
    string Status,
    string Reason);

public sealed record CommandCheckResult(
    bool Allowed,
    bool IsAdmin,
    string CommandName,
    string Reason);
