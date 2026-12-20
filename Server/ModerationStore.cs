using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record ModerationBanRecord(
    string Id,
    string Account,
    string Ip,
    string Reason,
    string CreatedUtc,
    string? ExpiresUtc,
    string CreatedBy);

public sealed record ModerationMuteRecord(
    string Account,
    string Mode,
    string Reason,
    string CreatedUtc,
    string? ExpiresUtc);

public sealed record ModerationShadowBanRecord(
    string Account,
    double DropQuantityMult,
    double DropRarityMult,
    double GoldMult,
    double XpMult,
    bool SuppressUniqueDrops,
    bool HideFromPublicPortal,
    string Reason,
    string CreatedUtc,
    string? ExpiresUtc);

public sealed record AccountStatMod(uint StatId, int Value);

public sealed record AccountBuffRecord(
    string Account,
    List<AccountStatMod> StatMods,
    double XpMult,
    double DropQuantityMult,
    double DropRarityMult,
    string Note,
    string UpdatedUtc);

public sealed record ModerationAuditEntry(
    string TimestampUtc,
    string Action,
    string Target,
    string Details);

public sealed record ModerationState
{
    public List<ModerationBanRecord> Bans { get; init; } = [];
    public List<ModerationMuteRecord> Mutes { get; init; } = [];
    public List<ModerationShadowBanRecord> ShadowBans { get; init; } = [];
    public List<AccountBuffRecord> AccountBuffs { get; init; } = [];
    public List<ModerationAuditEntry> AuditLog { get; init; } = [];
}

/// <summary>
/// Isolated persistence and lock-free O(1) lookup index for server moderation rules
/// (data/mods/balance-studio-moderation.json). Strictly excluded from BalanceSnapshot,
/// RevisionHistoryService, PatchNotes, presets, and the read-only guest portal.
/// </summary>
public sealed class ModerationStore
{
    public const int MaxAuditEntries = 200;
    public const int MaxStatModsPerAccount = 32;
    public const double DefaultShadowDropQuantityMult = 0.15;
    public const double DefaultShadowDropRarityMult = 0.15;
    public const double DefaultShadowGoldMult = 0.15;
    public const double DefaultShadowXpMult = 0.25;

    public static readonly string ModerationFilePath = Path.Combine("data", "mods", "balance-studio-moderation.json");

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    readonly record struct TimedEntry<T>(T Record, long ExpiresTicksUtc);

    sealed class RuntimeIndex
    {
        public static readonly RuntimeIndex Empty = new(
            new Dictionary<string, TimedEntry<ModerationBanRecord>>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, TimedEntry<ModerationBanRecord>>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, TimedEntry<ModerationMuteRecord>>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, TimedEntry<ModerationShadowBanRecord>>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, AccountBuffRecord>(StringComparer.OrdinalIgnoreCase));

        public Dictionary<string, TimedEntry<ModerationBanRecord>> BansByAccount { get; }
        public Dictionary<string, TimedEntry<ModerationBanRecord>> BansByIp { get; }
        public Dictionary<string, TimedEntry<ModerationMuteRecord>> MutesByAccount { get; }
        public Dictionary<string, TimedEntry<ModerationShadowBanRecord>> ShadowBansByAccount { get; }
        public Dictionary<string, AccountBuffRecord> BuffsByAccount { get; }

        public bool HasBans { get; }
        public bool HasMutes { get; }
        public bool HasShadowBans { get; }
        public bool HasAccountBuffs { get; }
        public bool HasAnyDropOrXpRules { get; }

        public RuntimeIndex(
            Dictionary<string, TimedEntry<ModerationBanRecord>> bansByAccount,
            Dictionary<string, TimedEntry<ModerationBanRecord>> bansByIp,
            Dictionary<string, TimedEntry<ModerationMuteRecord>> mutesByAccount,
            Dictionary<string, TimedEntry<ModerationShadowBanRecord>> shadowBansByAccount,
            Dictionary<string, AccountBuffRecord> buffsByAccount)
        {
            BansByAccount = bansByAccount;
            BansByIp = bansByIp;
            MutesByAccount = mutesByAccount;
            ShadowBansByAccount = shadowBansByAccount;
            BuffsByAccount = buffsByAccount;

            HasBans = bansByAccount.Count > 0 || bansByIp.Count > 0;
            HasMutes = mutesByAccount.Count > 0;
            HasShadowBans = shadowBansByAccount.Count > 0;
            HasAccountBuffs = buffsByAccount.Count > 0;
            HasAnyDropOrXpRules = HasShadowBans || HasAccountBuffs;
        }
    }

    readonly string _filePath;
    readonly Action<string> _log;
    readonly object _gate = new();

    ModerationState _state = new();
    ModerationState _committed = new();
    public bool Damaged { get; private set; }

    static ModerationState Copy(ModerationState state) => new()
    {
        Bans = [.. state.Bans], Mutes = [.. state.Mutes], ShadowBans = [.. state.ShadowBans],
        AccountBuffs = [.. state.AccountBuffs], AuditLog = [.. state.AuditLog],
    };
    volatile RuntimeIndex _index = RuntimeIndex.Empty;

    public event Action<bool>? Changed;

    public ModerationStore(Action<string> log, string? filePath = null)
    {
        _log = log;
        _filePath = string.IsNullOrWhiteSpace(filePath) ? ModerationFilePath : filePath;
        LoadFromDisk();
    }

    public string FilePath => _filePath;

    // ---- O(1) lock-free hot-path flags (zero allocation) --------------------------------------

    public bool HasActiveBans => _index.HasBans;
    public bool HasActiveMutes => _index.HasMutes;
    public bool HasActiveShadowBans => _index.HasShadowBans;
    public bool HasAccountBuffs => _index.HasAccountBuffs;
    public bool HasAnyDropOrXpRules => _index.HasAnyDropOrXpRules;

    // ---- O(1) lock-free hot-path lookups (zero allocation on miss) ----------------------------

    public bool TryGetActiveBan(string? account, string? rawRemoteOrIp, out ModerationBanRecord ban)
    {
        var idx = _index;
        if (!idx.HasBans)
        {
            ban = null!;
            return false;
        }

        long nowTicks = DateTime.UtcNow.Ticks;
        if (!string.IsNullOrEmpty(account) && idx.BansByAccount.Count > 0
            && idx.BansByAccount.TryGetValue(account, out var accEntry)
            && IsUnexpired(accEntry.ExpiresTicksUtc, nowTicks))
        {
            ban = accEntry.Record;
            return true;
        }

        if (!string.IsNullOrEmpty(rawRemoteOrIp) && idx.BansByIp.Count > 0)
        {
            string normalizedIp = NormalizeIp(rawRemoteOrIp);
            if (normalizedIp.Length > 0
                && idx.BansByIp.TryGetValue(normalizedIp, out var ipEntry)
                && IsUnexpired(ipEntry.ExpiresTicksUtc, nowTicks))
            {
                ban = ipEntry.Record;
                return true;
            }
        }

        ban = null!;
        return false;
    }

    public bool TryGetActiveMute(string? account, out ModerationMuteRecord mute)
    {
        var idx = _index;
        if (!idx.HasMutes || string.IsNullOrEmpty(account))
        {
            mute = null!;
            return false;
        }

        if (idx.MutesByAccount.TryGetValue(account, out var entry)
            && IsUnexpired(entry.ExpiresTicksUtc, DateTime.UtcNow.Ticks))
        {
            mute = entry.Record;
            return true;
        }

        mute = null!;
        return false;
    }

    public bool TryGetActiveShadowBan(string? account, out ModerationShadowBanRecord shadowBan)
    {
        var idx = _index;
        if (!idx.HasShadowBans || string.IsNullOrEmpty(account))
        {
            shadowBan = null!;
            return false;
        }

        if (idx.ShadowBansByAccount.TryGetValue(account, out var entry)
            && IsUnexpired(entry.ExpiresTicksUtc, DateTime.UtcNow.Ticks))
        {
            shadowBan = entry.Record;
            return true;
        }

        shadowBan = null!;
        return false;
    }

    public bool TryGetAccountBuff(string? account, out AccountBuffRecord buff)
    {
        var idx = _index;
        if (!idx.HasAccountBuffs || string.IsNullOrEmpty(account))
        {
            buff = null!;
            return false;
        }

        return idx.BuffsByAccount.TryGetValue(account, out buff!);
    }

    public bool IsAccountHiddenFromPortal(string? account) =>
        TryGetActiveShadowBan(account, out var sb) && sb.HideFromPublicPortal;

    // ---- Snapshot & Mutations -----------------------------------------------------------------

    public ModerationState GetSnapshot()
    {
        long nowTicks = DateTime.UtcNow.Ticks;
        lock (_gate)
        {
            var activeBans = _state.Bans.Where(b => IsUnexpired(ParseUtcTicks(b.ExpiresUtc), nowTicks)).ToList();
            var activeMutes = _state.Mutes.Where(m => IsUnexpired(ParseUtcTicks(m.ExpiresUtc), nowTicks)).ToList();
            var activeShadow = _state.ShadowBans.Where(s => IsUnexpired(ParseUtcTicks(s.ExpiresUtc), nowTicks)).ToList();
            var buffs = _state.AccountBuffs
                .Select(b => b with { StatMods = [.. b.StatMods] })
                .ToList();
            var audit = _state.AuditLog.ToList();
            return new ModerationState
            {
                Bans = activeBans,
                Mutes = activeMutes,
                ShadowBans = activeShadow,
                AccountBuffs = buffs,
                AuditLog = audit,
            };
        }
    }

    public ModerationBanRecord UpsertBan(
        string? account,
        string? ip,
        string? reason,
        int? durationMinutes,
        string? createdBy = null)
    {
        string cleanAcc = CleanAccount(account);
        string cleanIp = NormalizeIp(ip);
        if (cleanAcc.Length == 0 && cleanIp.Length == 0)
            throw new ArgumentException("Either account or IP is required.");

        string nowUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        string? expiresUtc = durationMinutes is int mins && mins > 0
            ? DateTime.UtcNow.AddMinutes(Math.Min(mins, 525_600 * 10)).ToString("O", CultureInfo.InvariantCulture)
            : null;
        string cleanReason = CleanText(reason, 240, "Banned by server administrator.");
        string by = CleanText(createdBy, 64, "admin");

        var record = new ModerationBanRecord(
            Id: Guid.NewGuid().ToString("N")[..12],
            Account: cleanAcc,
            Ip: cleanIp,
            Reason: cleanReason,
            CreatedUtc: nowUtc,
            ExpiresUtc: expiresUtc,
            CreatedBy: by);

        lock (_gate)
        {
            PruneExpiredLocked(DateTime.UtcNow.Ticks, out _);
            _state.Bans.RemoveAll(b =>
                (cleanAcc.Length > 0 && b.Account.Equals(cleanAcc, StringComparison.OrdinalIgnoreCase) && b.Ip.Equals(cleanIp, StringComparison.OrdinalIgnoreCase))
                || (cleanAcc.Length > 0 && cleanIp.Length == 0 && b.Account.Equals(cleanAcc, StringComparison.OrdinalIgnoreCase) && b.Ip.Length == 0)
                || (cleanIp.Length > 0 && cleanAcc.Length == 0 && b.Ip.Equals(cleanIp, StringComparison.OrdinalIgnoreCase) && b.Account.Length == 0));
            _state.Bans.Insert(0, record);
            AppendAuditLocked("ban", FormatTarget(cleanAcc, cleanIp), FormatDurationDetails(durationMinutes, cleanReason));
            RebuildAndSaveLocked();
        }

        NotifyChanged(shadowBanChanged: false);
        return record;
    }

    public int RemoveBan(string? id, string? account, string? ip)
    {
        string cleanId = (id ?? "").Trim();
        string cleanAcc = CleanAccount(account);
        string cleanIp = NormalizeIp(ip);
        if (cleanId.Length == 0 && cleanAcc.Length == 0 && cleanIp.Length == 0)
            return 0;

        int removed;
        lock (_gate)
        {
            PruneExpiredLocked(DateTime.UtcNow.Ticks, out _);
            removed = _state.Bans.RemoveAll(b =>
                (cleanId.Length > 0 && b.Id.Equals(cleanId, StringComparison.OrdinalIgnoreCase))
                || (cleanAcc.Length > 0 && b.Account.Equals(cleanAcc, StringComparison.OrdinalIgnoreCase))
                || (cleanIp.Length > 0 && b.Ip.Equals(cleanIp, StringComparison.OrdinalIgnoreCase)));
            if (removed > 0)
            {
                AppendAuditLocked("unban", FormatTarget(cleanAcc, cleanIp, cleanId), $"removed={removed}");
                RebuildAndSaveLocked();
            }
        }

        if (removed > 0) NotifyChanged(shadowBanChanged: false);
        return removed;
    }

    public ModerationMuteRecord UpsertMute(string account, string? mode, string? reason, int? durationMinutes)
    {
        string cleanAcc = CleanAccount(account);
        if (cleanAcc.Length == 0)
            throw new ArgumentException("Account is required.");

        string cleanMode = string.Equals(mode?.Trim(), "shadow", StringComparison.OrdinalIgnoreCase) ? "shadow" : "hard";
        string nowUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        string? expiresUtc = durationMinutes is int mins && mins > 0
            ? DateTime.UtcNow.AddMinutes(Math.Min(mins, 525_600 * 10)).ToString("O", CultureInfo.InvariantCulture)
            : null;
        string cleanReason = CleanText(reason, 240, cleanMode == "shadow" ? "Shadow-muted by administrator." : "Muted by administrator.");

        var record = new ModerationMuteRecord(cleanAcc, cleanMode, cleanReason, nowUtc, expiresUtc);
        lock (_gate)
        {
            PruneExpiredLocked(DateTime.UtcNow.Ticks, out _);
            _state.Mutes.RemoveAll(m => m.Account.Equals(cleanAcc, StringComparison.OrdinalIgnoreCase));
            _state.Mutes.Insert(0, record);
            AppendAuditLocked(cleanMode == "shadow" ? "shadow_mute" : "mute", cleanAcc, FormatDurationDetails(durationMinutes, cleanReason));
            RebuildAndSaveLocked();
        }

        NotifyChanged(shadowBanChanged: false);
        return record;
    }

    public bool RemoveMute(string account)
    {
        string cleanAcc = CleanAccount(account);
        if (cleanAcc.Length == 0) return false;

        int removed;
        lock (_gate)
        {
            PruneExpiredLocked(DateTime.UtcNow.Ticks, out _);
            removed = _state.Mutes.RemoveAll(m => m.Account.Equals(cleanAcc, StringComparison.OrdinalIgnoreCase));
            if (removed > 0)
            {
                AppendAuditLocked("unmute", cleanAcc, "mute removed");
                RebuildAndSaveLocked();
            }
        }

        if (removed > 0) NotifyChanged(shadowBanChanged: false);
        return removed > 0;
    }

    public ModerationShadowBanRecord UpsertShadowBan(
        string account,
        double? dropQuantityMult,
        double? dropRarityMult,
        double? goldMult,
        double? xpMult,
        bool? suppressUniqueDrops,
        bool? hideFromPublicPortal,
        string? reason,
        int? durationMinutes)
    {
        string cleanAcc = CleanAccount(account);
        if (cleanAcc.Length == 0)
            throw new ArgumentException("Account is required.");

        string nowUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        string? expiresUtc = durationMinutes is int mins && mins > 0
            ? DateTime.UtcNow.AddMinutes(Math.Min(mins, 525_600 * 10)).ToString("O", CultureInfo.InvariantCulture)
            : null;

        var record = NormalizeShadowBan(new ModerationShadowBanRecord(
            Account: cleanAcc,
            DropQuantityMult: dropQuantityMult ?? DefaultShadowDropQuantityMult,
            DropRarityMult: dropRarityMult ?? DefaultShadowDropRarityMult,
            GoldMult: goldMult ?? DefaultShadowGoldMult,
            XpMult: xpMult ?? DefaultShadowXpMult,
            SuppressUniqueDrops: suppressUniqueDrops ?? true,
            HideFromPublicPortal: hideFromPublicPortal ?? true,
            Reason: CleanText(reason, 240, "Shadow-banned by administrator."),
            CreatedUtc: nowUtc,
            ExpiresUtc: expiresUtc));

        lock (_gate)
        {
            PruneExpiredLocked(DateTime.UtcNow.Ticks, out _);
            _state.ShadowBans.RemoveAll(s => s.Account.Equals(cleanAcc, StringComparison.OrdinalIgnoreCase));
            _state.ShadowBans.Insert(0, record);
            AppendAuditLocked(
                "shadow_ban",
                cleanAcc,
                $"qty={record.DropQuantityMult:0.##} rar={record.DropRarityMult:0.##} gold={record.GoldMult:0.##} xp={record.XpMult:0.##} noUniq={record.SuppressUniqueDrops} hide7076={record.HideFromPublicPortal}");
            RebuildAndSaveLocked();
        }

        NotifyChanged(shadowBanChanged: true);
        return record;
    }

    public bool RemoveShadowBan(string account)
    {
        string cleanAcc = CleanAccount(account);
        if (cleanAcc.Length == 0) return false;

        int removed;
        lock (_gate)
        {
            PruneExpiredLocked(DateTime.UtcNow.Ticks, out _);
            removed = _state.ShadowBans.RemoveAll(s => s.Account.Equals(cleanAcc, StringComparison.OrdinalIgnoreCase));
            if (removed > 0)
            {
                AppendAuditLocked("shadow_unban", cleanAcc, "shadow-ban removed");
                RebuildAndSaveLocked();
            }
        }

        if (removed > 0) NotifyChanged(shadowBanChanged: true);
        return removed > 0;
    }

    public AccountBuffRecord UpsertAccountBuff(
        string account,
        IEnumerable<AccountStatMod>? statMods,
        double? xpMult,
        double? dropQuantityMult,
        double? dropRarityMult,
        string? note)
    {
        string cleanAcc = CleanAccount(account);
        if (cleanAcc.Length == 0)
            throw new ArgumentException("Account is required.");

        string nowUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        var record = NormalizeBuff(new AccountBuffRecord(
            Account: cleanAcc,
            StatMods: statMods?.ToList() ?? [],
            XpMult: xpMult ?? 1.0,
            DropQuantityMult: dropQuantityMult ?? 1.0,
            DropRarityMult: dropRarityMult ?? 1.0,
            Note: CleanText(note, 240, ""),
            UpdatedUtc: nowUtc));

        lock (_gate)
        {
            _state.AccountBuffs.RemoveAll(b => b.Account.Equals(cleanAcc, StringComparison.OrdinalIgnoreCase));
            _state.AccountBuffs.Insert(0, record);
            AppendAuditLocked(
                "buff_save",
                cleanAcc,
                $"stats={record.StatMods.Count} xp={record.XpMult:0.##}x qty={record.DropQuantityMult:0.##}x rar={record.DropRarityMult:0.##}x");
            RebuildAndSaveLocked();
        }

        NotifyChanged(shadowBanChanged: false);
        return record;
    }

    public bool RemoveAccountBuff(string account)
    {
        string cleanAcc = CleanAccount(account);
        if (cleanAcc.Length == 0) return false;

        int removed;
        lock (_gate)
        {
            removed = _state.AccountBuffs.RemoveAll(b => b.Account.Equals(cleanAcc, StringComparison.OrdinalIgnoreCase));
            if (removed > 0)
            {
                AppendAuditLocked("buff_clear", cleanAcc, "personal buffs cleared");
                RebuildAndSaveLocked();
            }
        }

        if (removed > 0) NotifyChanged(shadowBanChanged: false);
        return removed > 0;
    }

    public void RecordAudit(string action, string target, string details)
    {
        lock (_gate)
        {
            AppendAuditLocked(action, target, details);
            SaveToDiskLocked();
        }
    }

    public bool PruneExpired()
    {
        bool changed;
        bool shadowChanged;
        lock (_gate)
        {
            changed = PruneExpiredLocked(DateTime.UtcNow.Ticks, out shadowChanged);
            if (changed)
                RebuildAndSaveLocked();
        }

        if (changed) NotifyChanged(shadowChanged);
        return changed;
    }

    // ---- Normalization & Helpers --------------------------------------------------------------

    public static string NormalizeIp(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string s = raw.Trim();

        IPAddress? addr = null;
        if (IPEndPoint.TryParse(s, out var ep))
            addr = ep.Address;
        else if (IPAddress.TryParse(s, out var parsed))
            addr = parsed;
        else
        {
            int lastColon = s.LastIndexOf(':');
            if (lastColon > 0 && s.IndexOf(':') == lastColon && IPAddress.TryParse(s[..lastColon], out var hostOnly))
                addr = hostOnly;
        }

        if (addr is null) return "";
        if (addr.IsIPv4MappedToIPv6)
            addr = addr.MapToIPv4();
        return addr.ToString();
    }

    static string CleanAccount(string? value)
    {
        string s = (value ?? "").Trim();
        return s.Length > 128 ? s[..128] : s;
    }

    static string CleanText(string? value, int maxLen, string fallback)
    {
        string s = (value ?? "").Trim();
        if (s.Length == 0) return fallback;
        return s.Length > maxLen ? s[..maxLen] : s;
    }

    static double ClampFinite(double value, double min, double max, double fallback) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;

    static string? NormalizeIsoUtc(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return DateTimeOffset.TryParse(raw.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dto)
            ? dto.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)
            : null;
    }

    static long ParseUtcTicks(string? isoUtc)
    {
        if (string.IsNullOrWhiteSpace(isoUtc)) return 0;
        return DateTimeOffset.TryParse(isoUtc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dto)
            ? dto.UtcDateTime.Ticks
            : 0;
    }

    static bool IsUnexpired(long expiresTicksUtc, long nowTicks) =>
        expiresTicksUtc == 0 || expiresTicksUtc > nowTicks;

    static ModerationShadowBanRecord NormalizeShadowBan(ModerationShadowBanRecord raw) =>
        raw with
        {
            Account = CleanAccount(raw.Account),
            DropQuantityMult = ClampFinite(raw.DropQuantityMult, 0.0, 1.0, DefaultShadowDropQuantityMult),
            DropRarityMult = ClampFinite(raw.DropRarityMult, 0.0, 1.0, DefaultShadowDropRarityMult),
            GoldMult = ClampFinite(raw.GoldMult, 0.0, 1.0, DefaultShadowGoldMult),
            XpMult = ClampFinite(raw.XpMult, 0.0, 1.0, DefaultShadowXpMult),
            Reason = CleanText(raw.Reason, 240, "Shadow-banned by administrator."),
            CreatedUtc = NormalizeIsoUtc(raw.CreatedUtc) ?? DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            ExpiresUtc = NormalizeIsoUtc(raw.ExpiresUtc),
        };

    static AccountBuffRecord NormalizeBuff(AccountBuffRecord raw)
    {
        var merged = new Dictionary<uint, int>();
        if (raw.StatMods is not null)
        {
            foreach (var mod in raw.StatMods)
            {
                if (mod is null || mod.StatId == 0 || mod.Value == 0) continue;
                int clamped = Math.Clamp(mod.Value, -100_000, 100_000);
                if (clamped == 0) continue;
                if (!merged.ContainsKey(mod.StatId) && merged.Count >= MaxStatModsPerAccount) continue;
                merged[mod.StatId] = Math.Clamp(merged.GetValueOrDefault(mod.StatId) + clamped, -100_000, 100_000);
            }
        }

        var cleanMods = merged
            .Where(kv => kv.Value != 0)
            .OrderBy(kv => kv.Key)
            .Select(kv => new AccountStatMod(kv.Key, kv.Value))
            .ToList();

        return new AccountBuffRecord(
            Account: CleanAccount(raw.Account),
            StatMods: cleanMods,
            XpMult: ClampFinite(raw.XpMult, 0.05, 20.0, 1.0),
            DropQuantityMult: ClampFinite(raw.DropQuantityMult, 0.05, 20.0, 1.0),
            DropRarityMult: ClampFinite(raw.DropRarityMult, 0.05, 20.0, 1.0),
            Note: CleanText(raw.Note, 240, ""),
            UpdatedUtc: NormalizeIsoUtc(raw.UpdatedUtc) ?? DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
    }

    static ModerationState NormalizeState(ModerationState? raw)
    {
        if (raw is null) return new ModerationState();

        var bans = new List<ModerationBanRecord>();
        var seenBanIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (raw.Bans is not null)
        {
            foreach (var b in raw.Bans)
            {
                if (b is null) continue;
                string acc = CleanAccount(b.Account);
                string ip = NormalizeIp(b.Ip);
                if (acc.Length == 0 && ip.Length == 0) continue;
                string id = string.IsNullOrWhiteSpace(b.Id) ? Guid.NewGuid().ToString("N")[..12] : b.Id.Trim();
                if (!seenBanIds.Add(id)) id = Guid.NewGuid().ToString("N")[..12];
                bans.Add(new ModerationBanRecord(
                    Id: id,
                    Account: acc,
                    Ip: ip,
                    Reason: CleanText(b.Reason, 240, "Banned by server administrator."),
                    CreatedUtc: NormalizeIsoUtc(b.CreatedUtc) ?? DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                    ExpiresUtc: NormalizeIsoUtc(b.ExpiresUtc),
                    CreatedBy: CleanText(b.CreatedBy, 64, "admin")));
            }
        }

        var mutes = new List<ModerationMuteRecord>();
        var seenMutes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (raw.Mutes is not null)
        {
            foreach (var m in raw.Mutes)
            {
                if (m is null) continue;
                string acc = CleanAccount(m.Account);
                if (acc.Length == 0 || !seenMutes.Add(acc)) continue;
                string mode = string.Equals(m.Mode?.Trim(), "shadow", StringComparison.OrdinalIgnoreCase) ? "shadow" : "hard";
                mutes.Add(new ModerationMuteRecord(
                    Account: acc,
                    Mode: mode,
                    Reason: CleanText(m.Reason, 240, mode == "shadow" ? "Shadow-muted by administrator." : "Muted by administrator."),
                    CreatedUtc: NormalizeIsoUtc(m.CreatedUtc) ?? DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                    ExpiresUtc: NormalizeIsoUtc(m.ExpiresUtc)));
            }
        }

        var shadows = new List<ModerationShadowBanRecord>();
        var seenShadows = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (raw.ShadowBans is not null)
        {
            foreach (var s in raw.ShadowBans)
            {
                if (s is null) continue;
                var clean = NormalizeShadowBan(s);
                if (clean.Account.Length == 0 || !seenShadows.Add(clean.Account)) continue;
                shadows.Add(clean);
            }
        }

        var buffs = new List<AccountBuffRecord>();
        var seenBuffs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (raw.AccountBuffs is not null)
        {
            foreach (var bf in raw.AccountBuffs)
            {
                if (bf is null) continue;
                var clean = NormalizeBuff(bf);
                if (clean.Account.Length == 0 || !seenBuffs.Add(clean.Account)) continue;
                buffs.Add(clean);
            }
        }

        var audit = new List<ModerationAuditEntry>();
        if (raw.AuditLog is not null)
        {
            foreach (var a in raw.AuditLog)
            {
                if (a is null) continue;
                audit.Add(new ModerationAuditEntry(
                    TimestampUtc: NormalizeIsoUtc(a.TimestampUtc) ?? DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                    Action: CleanText(a.Action, 48, "action"),
                    Target: CleanText(a.Target, 160, "-"),
                    Details: CleanText(a.Details, 320, "")));
                if (audit.Count >= MaxAuditEntries) break;
            }
        }

        return new ModerationState
        {
            Bans = bans,
            Mutes = mutes,
            ShadowBans = shadows,
            AccountBuffs = buffs,
            AuditLog = audit,
        };
    }

    bool PruneExpiredLocked(long nowTicks, out bool shadowChanged)
    {
        int rb = _state.Bans.RemoveAll(b => !IsUnexpired(ParseUtcTicks(b.ExpiresUtc), nowTicks));
        int rm = _state.Mutes.RemoveAll(m => !IsUnexpired(ParseUtcTicks(m.ExpiresUtc), nowTicks));
        int rs = _state.ShadowBans.RemoveAll(s => !IsUnexpired(ParseUtcTicks(s.ExpiresUtc), nowTicks));
        shadowChanged = rs > 0;
        return rb > 0 || rm > 0 || rs > 0;
    }

    void AppendAuditLocked(string action, string target, string details)
    {
        _state.AuditLog.Insert(0, new ModerationAuditEntry(
            TimestampUtc: DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            Action: CleanText(action, 48, "action"),
            Target: CleanText(target, 160, "-"),
            Details: CleanText(details, 320, "")));
        if (_state.AuditLog.Count > MaxAuditEntries)
            _state.AuditLog.RemoveRange(MaxAuditEntries, _state.AuditLog.Count - MaxAuditEntries);
    }

    void RebuildIndexLocked()
    {
        long nowTicks = DateTime.UtcNow.Ticks;
        var bansByAcc = new Dictionary<string, TimedEntry<ModerationBanRecord>>(StringComparer.OrdinalIgnoreCase);
        var bansByIp = new Dictionary<string, TimedEntry<ModerationBanRecord>>(StringComparer.OrdinalIgnoreCase);
        foreach (var b in _state.Bans)
        {
            long exp = ParseUtcTicks(b.ExpiresUtc);
            if (!IsUnexpired(exp, nowTicks)) continue;
            if (b.Account.Length > 0 && !bansByAcc.ContainsKey(b.Account))
                bansByAcc[b.Account] = new TimedEntry<ModerationBanRecord>(b, exp);
            if (b.Ip.Length > 0 && !bansByIp.ContainsKey(b.Ip))
                bansByIp[b.Ip] = new TimedEntry<ModerationBanRecord>(b, exp);
        }

        var mutesByAcc = new Dictionary<string, TimedEntry<ModerationMuteRecord>>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in _state.Mutes)
        {
            long exp = ParseUtcTicks(m.ExpiresUtc);
            if (!IsUnexpired(exp, nowTicks)) continue;
            if (m.Account.Length > 0 && !mutesByAcc.ContainsKey(m.Account))
                mutesByAcc[m.Account] = new TimedEntry<ModerationMuteRecord>(m, exp);
        }

        var shadowByAcc = new Dictionary<string, TimedEntry<ModerationShadowBanRecord>>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in _state.ShadowBans)
        {
            long exp = ParseUtcTicks(s.ExpiresUtc);
            if (!IsUnexpired(exp, nowTicks)) continue;
            if (s.Account.Length > 0 && !shadowByAcc.ContainsKey(s.Account))
                shadowByAcc[s.Account] = new TimedEntry<ModerationShadowBanRecord>(s, exp);
        }

        var buffsByAcc = new Dictionary<string, AccountBuffRecord>(StringComparer.OrdinalIgnoreCase);
        foreach (var bf in _state.AccountBuffs)
        {
            if (bf.Account.Length == 0) continue;
            bool effective = bf.StatMods.Count > 0
                || Math.Abs(bf.XpMult - 1.0) > 1e-6
                || Math.Abs(bf.DropQuantityMult - 1.0) > 1e-6
                || Math.Abs(bf.DropRarityMult - 1.0) > 1e-6;
            if (effective && !buffsByAcc.ContainsKey(bf.Account))
                buffsByAcc[bf.Account] = bf;
        }

        _index = bansByAcc.Count == 0 && bansByIp.Count == 0 && mutesByAcc.Count == 0 && shadowByAcc.Count == 0 && buffsByAcc.Count == 0
            ? RuntimeIndex.Empty
            : new RuntimeIndex(bansByAcc, bansByIp, mutesByAcc, shadowByAcc, buffsByAcc);
    }

    void RebuildAndSaveLocked()
    {
        SaveToDiskLocked();
        RebuildIndexLocked();
    }

    void LoadFromDisk()
    {
        lock (_gate)
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<ModerationState>(File.ReadAllText(_filePath), JsonOptions)
                    ?? throw new JsonException();
                if (parsed.Bans is null || parsed.Mutes is null || parsed.ShadowBans is null
                    || parsed.AccountBuffs is null || parsed.AuditLog is null) throw new JsonException();
                _state = NormalizeState(parsed);
                PruneExpiredLocked(DateTime.UtcNow.Ticks, out _);
                _committed = Copy(_state);
                RebuildIndexLocked();
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
            catch (Exception ex)
            {
                Damaged = true;
                _log($"[moderation] restore {_filePath} before enabling writes or public access: {ex.GetType().Name}");
            }
        }
    }

    void SaveToDiskLocked()
    {
        try
        {
            if (Damaged) throw new BalanceSaveException(new InvalidDataException("Moderation history needs recovery."));
            var candidate = Copy(_state);
            BalanceJsonFile.Write(_filePath, candidate, JsonOptions, _log);
            _committed = candidate;
        }
        catch
        {
            _state = Copy(_committed);
            throw;
        }
    }

    void NotifyChanged(bool shadowBanChanged)
    {
        try { Changed?.Invoke(shadowBanChanged); }
        catch (Exception ex) { _log($"[moderation] changed handler failed: {ex.Message}"); }
    }

    static string FormatTarget(string account, string ip, string? fallback = null)
    {
        if (account.Length > 0 && ip.Length > 0) return $"{account} ({ip})";
        if (account.Length > 0) return account;
        if (ip.Length > 0) return ip;
        return string.IsNullOrWhiteSpace(fallback) ? "-" : fallback;
    }

    static string FormatDurationDetails(int? durationMinutes, string reason)
    {
        string dur = durationMinutes is int m && m > 0 ? $"{m}m" : "permanent";
        return string.IsNullOrWhiteSpace(reason) ? dur : $"{dur} | {reason}";
    }
}
