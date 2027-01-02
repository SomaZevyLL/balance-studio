using System.Collections.Concurrent;
using System.Data.Common;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// Manages multiplayer access control, command firewall rules, admin accounts,
/// web panel password/sessions, and audit log. Stored strictly separately from
/// BalanceSnapshot and PresetManager so secrets/admins never leak into presets or patchnotes.
/// </summary>
public sealed class AccessControl
{
    public static readonly string AccessFilePath = Path.Combine("data", "mods", "balance-studio-access.json");
    public const string SessionCookieName = "bs_session";
    const int MaxLogEntries = 50;
    static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(24);
    static readonly HashSet<string> ProtectedCoreDevCommandSet =
        new(AccessConfig.ProtectedCoreDevCommands, StringComparer.OrdinalIgnoreCase);

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    readonly object _saveLock = new();
    readonly object _logLock = new();
    readonly Action<string> _log;
    readonly Queue<AccessLogEntry> _auditLog = new(MaxLogEntries + 1);
    readonly ConcurrentDictionary<string, DateTimeOffset> _sessions = new(StringComparer.Ordinal);
    AccessConfig _current;
    bool _hasValidConfig;

    public AccessControl(Action<string> log)
    {
        _log = log;
        var (loaded, valid) = Load(fallbackValid: null);
        _current = Normalize(loaded);
        _hasValidConfig = valid;
    }

    public AccessConfig Current => Volatile.Read(ref _current);
    public bool IsFailClosed => !_hasValidConfig;

    public static AccessConfig CreateFailClosedConfig() => Normalize(new AccessConfig
    {
        CommandFirewallEnabled = true,
        AllowLockoutWithEmptyAdmins = true,
        FirewallMode = "whitelist",
        AdminAccounts = [],
        WhitelistCommands = [],
        ListenExternal = false,
        PortalPortEnabled = false,
    });

    public AccessConfig ReloadFromDisk()
    {
        lock (_saveLock)
        {
            var (loaded, valid) = Load(_hasValidConfig ? _current : null);
            var next = Normalize(loaded);
            Volatile.Write(ref _current, next);
            if (valid) _hasValidConfig = true;
            return next;
        }
    }

    public AccessConfig Update(Func<AccessConfig, AccessConfig> transform)
    {
        lock (_saveLock)
        {
            var next = Normalize(transform(_current));
            SaveAtomic(next);
            Volatile.Write(ref _current, next);
            _hasValidConfig = true;
            return next;
        }
    }

    public AccessConfig ResetToDefaults(bool keepPassword = true)
    {
        lock (_saveLock)
        {
            var prev = _current;
            var fresh = new AccessConfig();
            if (keepPassword && prev.HasPassword)
            {
                fresh = fresh with
                {
                    PasswordHash = prev.PasswordHash,
                    PasswordSalt = prev.PasswordSalt,
                    PasswordIterations = prev.PasswordIterations,
                };
            }
            var next = Normalize(fresh);
            SaveAtomic(next);
            Volatile.Write(ref _current, next);
            _hasValidConfig = true;
            if (!keepPassword) RevokeAllSessions();
            return next;
        }
    }

    public AccessConfig RestoreNonSecretFromJson(string? rawJson)
    {
        lock (_saveLock)
        {
            var prev = _current;
            var parsed = rawJson is null ? new AccessConfig()
                : JsonSerializer.Deserialize<AccessConfig>(rawJson, JsonOptions) ?? throw new JsonException();

            if (prev.HasPassword)
            {
                parsed = parsed with
                {
                    PasswordHash = prev.PasswordHash,
                    PasswordSalt = prev.PasswordSalt,
                    PasswordIterations = prev.PasswordIterations,
                };
            }
            else
            {
                parsed = parsed with
                {
                    PasswordHash = "",
                    PasswordSalt = "",
                    PasswordIterations = 100_000,
                };
            }

            var next = Normalize(parsed);
            SaveAtomic(next);
            Volatile.Write(ref _current, next);
            _hasValidConfig = true;
            return next;
        }
    }

    // ---- Admin & Command Firewall -------------------------------------------------------------

    public bool IsAdmin(Player? player)
    {
        string? account = player?.Character?.Account;
        return IsAdminAccount(account);
    }

    public bool IsAdminAccount(string? account) => IsAdminAccount(Current, account);

    static bool IsAdminAccount(AccessConfig cfg, string? account)
    {
        if (string.IsNullOrWhiteSpace(account)) return false;
        var admins = cfg.AdminAccounts;
        if (admins is null || admins.Count == 0) return false;
        string trimmed = account.Trim();
        for (int i = 0; i < admins.Count; i++)
        {
            if (string.Equals(admins[i], trimmed, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static string ExtractCommandName(string rawLine)
    {
        if (string.IsNullOrWhiteSpace(rawLine)) return "";
        string trimmed = rawLine.Trim();
        if (!trimmed.StartsWith('/')) return "";
        // Same tokenization as ChatCommands.RunAsync, including whitespace after '/'.
        return trimmed[1..].Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault()?.ToLowerInvariant() ?? "";
    }

    public CommandCheckResult EvaluateCommand(Player player, string rawLine)
    {
        string cmd = ExtractCommandName(rawLine);
        if (string.IsNullOrEmpty(cmd))
            return new CommandCheckResult(true, IsAdmin(player), "", "not_command");

        var cfg = Current;
        bool isAdmin = IsAdminAccount(cfg, player?.Character?.Account);

        if (IsStudioAdminCommand(cmd) && !isAdmin && !IsLocalOwner(cfg, player?.Connection?.Remote))
        {
            RecordLog(player, "/" + cmd, "blocked", "bs_admin_required");
            return new CommandCheckResult(false, false, cmd, "bs_admin_required");
        }

        if (cmd == "bug" && NormalizeBugCommandAccess(cfg.BugCommandAccess) is var bug && bug != "firewall")
        {
            bool allowed = bug == "all" || bug == "admins" && isAdmin;
            string reason = allowed ? "bug_allowed" : bug == "off" ? "bug_disabled" : "bug_admin_required";
            if (!allowed || isAdmin) RecordLog(player, "/bug", allowed ? "admin" : "blocked", reason);
            return new(allowed, isAdmin, cmd, reason);
        }

        if (IsRespecCommand(cmd))
        {
            if (CanAccountRunRespecCommand(cfg, player?.Character?.Account, out string respecReason))
            {
                if (isAdmin)
                    RecordLog(player, "/" + cmd, "admin", respecReason);
                return new CommandCheckResult(true, isAdmin, cmd, respecReason);
            }
            RecordLog(player, "/" + cmd, "blocked", respecReason);
            return new CommandCheckResult(false, isAdmin, cmd, respecReason);
        }

        if (!cfg.CommandFirewallEnabled)
        {
            if (isAdmin && cmd.StartsWith("bs_", StringComparison.OrdinalIgnoreCase))
                RecordLog(player, "/" + cmd, "admin", "firewall_off");
            return new CommandCheckResult(true, isAdmin, cmd, "firewall_off");
        }

        if (isAdmin)
        {
            if (cmd.StartsWith("bs_", StringComparison.OrdinalIgnoreCase)
                || cmd is "mod" or "mod_reload" or "mod_enable" or "mod_disable" or "module" or "module_reload" or "reload" or "lastpackets"
                || IsProtectedCoreDevCommand(cmd))
            {
                RecordLog(player, "/" + cmd, "admin", "admin_ok");
            }
            return new CommandCheckResult(true, true, cmd, "admin");
        }

        // Core Atlas/Delve dev commands are restricted strictly to ACL admins while the firewall is active,
        // before EmptyAdminsSafetyActive and regardless of whitelist/blacklist or loopback peer.
        if (IsProtectedCoreDevCommand(cmd))
        {
            RecordLog(player, "/" + cmd, "blocked", "core_dev");
            return new CommandCheckResult(false, false, cmd, "core_dev");
        }

        // Safety fuse: if firewall is enabled with no admins and admin hasn't explicitly confirmed lockout, do not block
        if (cfg.EmptyAdminsSafetyActive)
            return new CommandCheckResult(true, false, cmd, "empty_admins_safety");

        bool isBlacklist = string.Equals(cfg.FirewallMode, "blacklist", StringComparison.OrdinalIgnoreCase);
        if (!isBlacklist)
        {
            // Whitelist mode (recommended)
            bool allowed = MatchesExact(cmd, cfg.WhitelistCommands);
            if (!allowed)
            {
                RecordLog(player, "/" + cmd, "blocked", "not_in_whitelist");
                return new CommandCheckResult(false, false, cmd, "not_in_whitelist");
            }
            return new CommandCheckResult(true, false, cmd, "whitelisted");
        }
        else
        {
            // Blacklist mode
            if (MatchesBlacklist(cmd, cfg.BlacklistCommands))
            {
                RecordLog(player, "/" + cmd, "blocked", "blacklisted");
                return new CommandCheckResult(false, false, cmd, "blacklisted");
            }
            return new CommandCheckResult(true, false, cmd, "not_blacklisted");
        }
    }

    /// <summary>
    /// Second line of defense for /bs_* commands inside BalanceStudioMod.
    /// </summary>
    public bool CanRunBalanceStudioCommand(Player player, string commandName, bool strictAdminOnly = false)
    {
        var cfg = Current;
        bool isAdmin = IsAdminAccount(cfg, player?.Character?.Account);
        if (isAdmin)
        {
            RecordLog(player, "/" + commandName, "admin", "bs_cmd");
            return true;
        }

        if (IsLocalOwner(cfg, player?.Connection?.Remote)) return true;
        RecordLog(player, "/" + commandName, "blocked", strictAdminOnly ? "admin_only" : "bs_admin_required");
        return false;
    }

    // Only the socket peer can establish local ownership. An explicit ACL takes precedence.
    static bool IsLocalOwner(AccessConfig cfg, string? remote)
    {
        if (cfg.AdminAccounts.Count != 0 || (cfg.CommandFirewallEnabled && !cfg.EmptyAdminsSafetyActive)
            || string.IsNullOrEmpty(remote) || !IPEndPoint.TryParse(remote, out var peer)) return false;
        var ip = peer.Address;
        return IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip);
    }

    public static bool IsProtectedCoreDevCommand(string? cmd)
    {
        if (string.IsNullOrWhiteSpace(cmd)) return false;
        if (ProtectedCoreDevCommandSet.Contains(cmd)) return true;
        string normalized = cmd.Trim();
        if (normalized.StartsWith('/'))
            normalized = ExtractCommandName(normalized);
        else
        {
            int sp = normalized.IndexOf(' ');
            if (sp >= 0) normalized = normalized[..sp];
        }
        return normalized.Length > 0 && ProtectedCoreDevCommandSet.Contains(normalized);
    }

    internal static bool IsStudioAdminCommand(string cmd) =>
        cmd.StartsWith("bs_fast", StringComparison.OrdinalIgnoreCase)
        || cmd is "bs_gem" or "bs_unique" or "bs_idol" or "bs_idol_rescale" or "bs_exciting"
            or "bs_admins" or "bs_cosmetics" or "bs_gamba_info" or "bs_loot_info" or "bs_url"
            or "bs_lab_orb" or "bs_cadiro" or "bs_fated"
            or "recipes_unlock" or "shroud_walker" or "bs_hhfilter" or "auto_doors" or "waypoints_reset" or "quests_reset";

    internal static bool GuestCommandAllowed(AccessConfig cfg, string name) =>
        name.Equals("bug", StringComparison.OrdinalIgnoreCase) && NormalizeBugCommandAccess(cfg.BugCommandAccess) is var policy && policy != "firewall"
            ? policy == "all"
            : !IsStudioAdminCommand(name)
        && (!cfg.CommandFirewallEnabled
            || (!IsProtectedCoreDevCommand(name)
                && (cfg.EmptyAdminsSafetyActive
                    || (string.Equals(cfg.FirewallMode, "blacklist", StringComparison.OrdinalIgnoreCase)
                        ? !MatchesBlacklist(name, cfg.BlacklistCommands)
                        : MatchesExact(name, cfg.WhitelistCommands)))));

    internal static string NormalizeBugCommandAccess(string? mode) => mode?.Trim().ToLowerInvariant() switch
    {
        null or "" or "firewall" => "firewall",
        "admins" => "admins",
        "all" => "all",
        _ => "off",
    };

    public static string NormalizeRespecCommandAccess(string? mode) => (mode ?? "").Trim().ToLowerInvariant() switch
    {
        "admins" or "admin" => "admins",
        "all" or "everyone" or "players" => "all",
        _ => "off",
    };

    public static bool IsRespecCommand(string cmd) =>
        string.Equals(cmd, "bs_respec", StringComparison.OrdinalIgnoreCase)
        || string.Equals(cmd, "bs_respec_atlas", StringComparison.OrdinalIgnoreCase);

    public static bool CanAccountRunRespecCommand(AccessConfig cfg, string? account, out string reason)
    {
        string mode = NormalizeRespecCommandAccess(cfg.RespecCommandAccess);
        bool isAdmin = IsAdminAccount(cfg, account);
        switch (mode)
        {
            case "all":
                reason = isAdmin ? "respec_all_admin" : "respec_all";
                return true;
            case "admins":
                if (isAdmin)
                {
                    reason = "respec_admin";
                    return true;
                }
                reason = "respec_admin_required";
                return false;
            default:
                reason = "respec_disabled";
                return false;
        }
    }

    public bool CanRunRespecCommand(Player? player, out string reason) =>
        CanAccountRunRespecCommand(Current, player?.Character?.Account, out reason);

    static bool MatchesExact(string cmd, List<string>? list)
    {
        if (list is null || list.Count == 0) return false;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], cmd, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    static bool MatchesBlacklist(string cmd, List<string>? list)
    {
        if (list is null || list.Count == 0) return false;
        for (int i = 0; i < list.Count; i++)
        {
            string rule = list[i];
            if (string.IsNullOrEmpty(rule)) continue;
            if (string.Equals(cmd, rule, StringComparison.OrdinalIgnoreCase))
                return true;
            if (rule.EndsWith('_') && cmd.StartsWith(rule, StringComparison.OrdinalIgnoreCase))
                return true;
            if (!rule.EndsWith('_') && cmd.StartsWith(rule + "_", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public void RecordLog(Player? player, string command, string status, string reason)
    {
        string account = player?.Character?.Account ?? "(unknown)";
        string character = player?.Character?.Name ?? "(unknown)";
        RecordLogRaw(account, character, command, status, reason);
    }

    public void RecordLogRaw(string account, string character, string command, string status, string reason)
    {
        var entry = new AccessLogEntry(
            DateTimeOffset.Now.ToString("HH:mm:ss"),
            string.IsNullOrWhiteSpace(account) ? "(unknown)" : account,
            string.IsNullOrWhiteSpace(character) ? "(unknown)" : character,
            command,
            status,
            reason);

        lock (_logLock)
        {
            _auditLog.Enqueue(entry);
            while (_auditLog.Count > MaxLogEntries)
                _auditLog.Dequeue();
        }
    }

    public IReadOnlyList<AccessLogEntry> GetAuditLog()
    {
        lock (_logLock)
        {
            var arr = _auditLog.ToArray();
            Array.Reverse(arr);
            return arr;
        }
    }

    public void ClearAuditLog()
    {
        lock (_logLock) _auditLog.Clear();
    }

    // ---- Web Password & Sessions --------------------------------------------------------------

    public void SetPassword(string newPassword)
    {
        if (string.IsNullOrEmpty(newPassword))
        {
            ClearPassword();
            return;
        }

        byte[] salt = RandomNumberGenerator.GetBytes(16);
        const int iterations = 100_000;
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(newPassword),
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            32);

        Update(cfg => cfg with
        {
            PasswordSalt = Convert.ToBase64String(salt),
            PasswordHash = Convert.ToBase64String(hash),
            PasswordIterations = iterations,
            BypassPasswordOnLocalhost = false,
        });
        RevokeAllSessions();
        RecordLogRaw("web-admin", "-", "web:password", "admin", "password_set");
    }

    public void ClearPassword()
    {
        Update(cfg => cfg with
        {
            PasswordSalt = "",
            PasswordHash = "",
            PasswordIterations = 100_000,
        });
        RevokeAllSessions();
        RecordLogRaw("web-admin", "-", "web:password", "admin", "password_cleared");
    }

    public bool VerifyPassword(string candidate)
    {
        var cfg = Current;
        if (!cfg.HasPassword) return true;
        if (string.IsNullOrEmpty(candidate)) return false;

        try
        {
            byte[] salt = Convert.FromBase64String(cfg.PasswordSalt);
            byte[] expected = Convert.FromBase64String(cfg.PasswordHash);
            int iterations = Math.Clamp(cfg.PasswordIterations, 10_000, 1_000_000);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(candidate),
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch
        {
            return false;
        }
    }

    public string CreateSession()
    {
        PruneExpiredSessions();
        string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        _sessions[token] = DateTimeOffset.UtcNow.Add(SessionLifetime);
        return token;
    }

    public bool ValidateSession(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return false;
        if (!_sessions.TryGetValue(token, out var expiresAt)) return false;
        if (expiresAt <= DateTimeOffset.UtcNow)
        {
            _sessions.TryRemove(token, out _);
            return false;
        }
        return true;
    }

    public void RevokeSession(string? token)
    {
        if (!string.IsNullOrWhiteSpace(token))
            _sessions.TryRemove(token, out _);
    }

    public void RevokeAllSessions() => _sessions.Clear();

    void PruneExpiredSessions()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var (k, exp) in _sessions)
        {
            if (exp <= now) _sessions.TryRemove(k, out _);
        }
    }

    // ---- Read-only auth.db account discovery --------------------------------------------------

    // ff78341afe keeps account data in JSON. Some deployments expose a dedicated column instead.
    // Evaluate the marker inside SQLite. Only the existing list of names crosses the boundary.
    internal static string HumanAccountFilter(ISet<string> columns)
    {
        const string direct = "coalesce(a.password_hash, '') NOT LIKE 'PlayerBots:%'";
        const string embedded = "coalesce(CASE WHEN json_valid(a.account) THEN coalesce(json_extract(a.account, '$.PasswordHash'), " +
            "json_extract(a.account, '$.passwordHash'), json_extract(a.account, '$.password_hash')) END, '') NOT LIKE 'PlayerBots:%'";
        return columns.Contains("password_hash")
            ? columns.Contains("account") ? direct + " AND " + embedded : direct
            : columns.Contains("account") ? embedded : "1=1";
    }

    public (IReadOnlyList<string> Accounts, bool AuthDbFound, string? Note) ReadAuthDbAccounts()
    {
        string dbPath = Environment.GetEnvironmentVariable("Game_AUTH_DB") ?? Path.Combine("data", "auth.db");
        if (!File.Exists(dbPath))
            return ([], false, null);

        try
        {
            var connType = Type.GetType("Microsoft.Data.Sqlite.SqliteConnection, Microsoft.Data.Sqlite");
            if (connType is null)
                return ([], true, "SQLite provider unavailable in script context");

            string connStr = $"Data Source={dbPath};Mode=ReadOnly;Pooling=false";
            using var conn = (DbConnection?)Activator.CreateInstance(connType, connStr);
            if (conn is null)
                return ([], true, "Could not create SQLite connection");

            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA table_info(accounts)";
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var schema = cmd.ExecuteReader())
                while (schema.Read()) columns.Add(schema.GetString(1));
            cmd.CommandText = "SELECT a.name FROM accounts a WHERE " + HumanAccountFilter(columns) + " ORDER BY a.name COLLATE NOCASE";
            using var reader = cmd.ExecuteReader();
            var list = new List<string>();
            while (reader.Read())
            {
                if (!reader.IsDBNull(0))
                {
                    string name = reader.GetString(0).Trim();
                    if (name.Length > 0) list.Add(name);
                }
            }
            return (list, true, null);
        }
        catch (Exception ex)
        {
            return ([], true, ex.Message);
        }
    }

    // ---- Persistence --------------------------------------------------------------------------

    (AccessConfig Config, bool Valid) Load(AccessConfig? fallbackValid)
    {
        if (!File.Exists(AccessFilePath))
            return (new AccessConfig(), true);

        try
        {
            string json = File.ReadAllText(AccessFilePath);
            if (string.IsNullOrWhiteSpace(json))
                throw new JsonException("Access config file is empty.");
            var parsed = JsonSerializer.Deserialize<AccessConfig>(json, JsonOptions);
            if (parsed is null)
                throw new JsonException("Access config deserialized to null.");
            return (parsed, true);
        }
        catch (Exception ex)
        {
            if (fallbackValid is not null)
            {
                _log($"[access] ERROR: failed to load {AccessFilePath} ({ex.Message}); preserving last valid in-memory configuration.");
                return (fallbackValid, true);
            }
            _log($"[access] ERROR: failed to load {AccessFilePath} ({ex.Message}); entering fail-closed mode (CommandFirewallEnabled=true, empty whitelist, ListenExternal=false).");
            return (CreateFailClosedConfig(), false);
        }
    }

    internal object SaveLock => _saveLock;

    void SaveAtomic(AccessConfig cfg) =>
        BalanceJsonFile.Write(AccessFilePath, cfg, JsonOptions, _log);

    static AccessConfig Normalize(AccessConfig? raw)
    {
        var cfg = raw ?? new AccessConfig();
        string mode = string.Equals(cfg.FirewallMode, "blacklist", StringComparison.OrdinalIgnoreCase)
            ? "blacklist"
            : "whitelist";

        static List<string> CleanList(IEnumerable<string>? items, bool stripSlash)
        {
            if (items is null) return [];
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var list = new List<string>();
            foreach (string rawItem in items)
            {
                if (string.IsNullOrWhiteSpace(rawItem)) continue;
                string s = rawItem.Trim();
                if (stripSlash) s = ExtractCommandName("/" + s.TrimStart('/'));
                if (s.Length == 0 || !seen.Add(s)) continue;
                list.Add(s);
            }
            return list;
        }

        var admins = CleanList(cfg.AdminAccounts, stripSlash: false);
        var wl = cfg.WhitelistCommands is null
            ? [.. AccessConfig.DefaultWhitelist]
            : CleanList(cfg.WhitelistCommands, stripSlash: true);
        var bl = cfg.BlacklistCommands is null
            ? [.. AccessConfig.DefaultBlacklist]
            : CleanList(cfg.BlacklistCommands, stripSlash: true);

        return cfg with
        {
            FirewallMode = mode,
            AdminAccounts = admins,
            WhitelistCommands = wl,
            BlacklistCommands = bl,
            PortalPort = cfg.PortalPort is >= 1024 and <= 65535 ? cfg.PortalPort : 7076,
            PortalTitle = string.IsNullOrWhiteSpace(cfg.PortalTitle) ? "LocalExile" : cfg.PortalTitle.Trim(),
            PortalWelcome = (cfg.PortalWelcome ?? "").Trim(),
            PublicHostHint = (cfg.PublicHostHint ?? "").Trim(),
            PasswordHash = cfg.PasswordHash ?? "",
            PasswordSalt = cfg.PasswordSalt ?? "",
            PasswordIterations = cfg.PasswordIterations is >= 10_000 and <= 1_000_000 ? cfg.PasswordIterations : 100_000,
            BugCommandAccess = NormalizeBugCommandAccess(cfg.BugCommandAccess),
            RespecCommandAccess = NormalizeRespecCommandAccess(cfg.RespecCommandAccess),
            InGameLanguage = InGameText.Normalize(cfg.InGameLanguage),
        };
    }
}
