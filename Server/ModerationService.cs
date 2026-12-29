using System.Collections.Concurrent;
using System.Data.Common;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using GameServer.Core;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record ModerationStatCatalogItem(
    uint StatId,
    string InternalName,
    string LabelRu,
    string LabelEn,
    int DefaultValue);

public sealed record ModerationStatPreset(
    string Id,
    string LabelRu,
    string LabelEn,
    List<AccountStatMod> Mods);

public sealed record ModerationCharacterSummary(
    string Id,
    string Account,
    string Character,
    string League,
    int Level,
    string ClassName,
    string AreaId,
    string Ip,
    bool Online,
    string LastPlayedUtc,
    string? AreaName = null);

public sealed record ModerationAccountSummary(
    string Account,
    bool Online,
    string Ip,
    string ActiveCharacter,
    string ActiveLeague,
    int ActiveLevel,
    string ActiveClass,
    string ActiveArea,
    bool Banned,
    bool Muted,
    bool ShadowMuted,
    bool ShadowBanned,
    bool HasBuffs,
    ModerationBanRecord? ActiveBan,
    ModerationMuteRecord? ActiveMute,
    ModerationShadowBanRecord? ActiveShadowBan,
    AccountBuffRecord? ActiveBuff,
    List<ModerationCharacterSummary> Characters);

public sealed record DeletedCharacterBackupInfo(
    string FileName,
    string Path,
    string ModifiedUtc,
    long SizeBytes);

public sealed record ModerationKickResult(
    bool Ok,
    int KickedCount,
    List<string> KickedCharacters,
    bool LogoutRequested,
    string? Error = null);

public sealed record ModerationDeleteCharacterResult(
    bool Ok,
    string Account,
    string Character,
    bool WasOnline,
    string BackupPath,
    bool LegacyMoved,
    string? Error = null);

/// <summary>
/// Server-side player moderation engine: online/offline player listing, safe disconnect/kick,
/// account &amp; IP temp/perma bans on BeforeEnterMessages, hard/shadow chat mutes via ChatHubService
/// and PlayerIgnored, shadow-bans (silent drop/XP cuts + hiding across all public portal feeds),
/// live personal account buffs/debuffs via PlayerStatSources, and safe character deletion with JSON backup.
/// </summary>
public sealed class ModerationService : IDisposable
{
    public static readonly string DefaultDeletedBackupsDir = Path.Combine("data", "mods", "balance-studio-backups", "deleted-characters");
    public static readonly string DefaultLegacySavesDir = Path.Combine("data", "saves");

    static readonly JsonSerializerOptions BackupJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    static readonly ModerationStatCatalogItem[] BuiltInStatCatalog =
    [
        new(Stat.BaseMovementVelocityPlusPct, "base_movement_velocity_+%", "Скорость передвижения (%)", "Movement Speed (%)", 20),
        new(Stat.BaseMaximumLife, "base_maximum_life", "Плоское здоровье (+Life)", "Flat Maximum Life", 500),
        new(Stat.MaximumLifePlusPct, "maximum_life_+%", "Увеличение здоровья (%)", "Increased Maximum Life (%)", 25),
        new(Stat.BaseMaximumEnergyShield, "base_maximum_energy_shield", "Плоский энергощит (+ES)", "Flat Energy Shield", 500),
        new(Stat.MaximumEnergyShieldPlusPct, "maximum_energy_shield_+%", "Увеличение энергощита (%)", "Increased Energy Shield (%)", 25),
        new(Stat.BaseMaximumMana, "base_maximum_mana", "Плоская мана (+Mana)", "Flat Maximum Mana", 300),
        new(Stat.DamagePlusPct, "damage_+%", "Увеличение урона (%)", "Increased Damage (%)", 50),
        new(Stat.AttackAndCastSpeedPlusPct, "attack_and_cast_speed_+%", "Скорость атаки и сотворения (%)", "Attack & Cast Speed (%)", 20),
        new(Stat.AttackSpeedPlusPct, "attack_speed_+%", "Скорость атаки (%)", "Attack Speed (%)", 20),
        new(Stat.CastSpeedPlusPct, "cast_speed_+%", "Скорость сотворения чар (%)", "Cast Speed (%)", 20),
        new(Stat.BaseResistAllElementsPct, "base_resist_all_elements_%", "Сопротивление всем стихиям (%)", "All Elemental Resistances (%)", 25),
        new(Stat.BaseChaosDamageResistancePct, "base_chaos_damage_resistance_%", "Сопротивление хаосу (%)", "Chaos Resistance (%)", 25),
        new(Stat.BaseDamageTakenPlusPct, "base_damage_taken_+%", "Получаемый урон (%)", "Damage Taken (%)", -15),
        new(Stat.AdditionalAllAttributes, "additional_all_attributes", "Все характеристики (+All Attr)", "All Attributes", 50),
        new(Stat.CriticalStrikeChancePlusPct, "critical_strike_chance_+%", "Шанс крит. удара (%)", "Critical Strike Chance (%)", 100),
        new(Stat.ItemFoundQuantityPlusPct, "item_found_quantity_+%", "Количество предметов IIQ (%)", "Item Quantity IIQ (%)", 30),
        new(Stat.ItemFoundRarityPlusPct, "item_found_rarity_+%", "Редкость предметов IIR (%)", "Item Rarity IIR (%)", 50),
    ];

    static readonly ModerationStatPreset[] BuiltInStatPresets =
    [
        new("move_speed_20", "+20% Скорость бега", "+20% Move Speed", [new(Stat.BaseMovementVelocityPlusPct, 20)]),
        new("life_1000", "+1000 Здоровья", "+1000 Life", [new(Stat.BaseMaximumLife, 1000)]),
        new("es_1000", "+1000 Энергощита", "+1000 Energy Shield", [new(Stat.BaseMaximumEnergyShield, 1000)]),
        new("damage_50", "+50% Урона", "+50% Damage", [new(Stat.DamagePlusPct, 50)]),
        new("speed_25", "+25% Скорость атаки/чар", "+25% Attack & Cast Speed", [new(Stat.AttackAndCastSpeedPlusPct, 25)]),
        new("resists_neg25", "-25% Все сопротивления", "-25% All Resists", [new(Stat.BaseResistAllElementsPct, -25), new(Stat.BaseChaosDamageResistancePct, -25)]),
    ];

    readonly ConcurrentDictionary<string, byte> _deleting = new(StringComparer.OrdinalIgnoreCase);
    readonly ModerationStore _store;
    readonly AccessControl _access;
    readonly ChatHubService? _chatHub;
    readonly DropFeedService? _dropFeed;
    readonly DeathRecapService? _deathRecap;
    readonly LadderService? _ladderService;
    readonly Action<string> _log;
    readonly string _deletedBackupsDir;
    readonly string _legacySavesDir;
    readonly Func<object?> _savesDbProvider;
    readonly bool _usesCustomSavesDb;

    readonly ConcurrentDictionary<string, string> _charToAccount = new(StringComparer.OrdinalIgnoreCase);
    readonly Func<string, bool> _shadowPredicate;
    readonly object _chatFilterLock = new();

    Timer? _expiryTimer;
    IDisposable? _beforeEnterSub;
    IDisposable? _playerIgnoredSub;
    IDisposable? _dropsSub;
    IDisposable? _chestDropsSub;
    IDisposable? _experienceSub;
    IDisposable? _statSourcesSub;
    IDisposable? _chatFilterSub;

    int _registered;
    int _disposed;

    public ModerationService(
        ModerationStore store,
        AccessControl access,
        ChatHubService? chatHub,
        DropFeedService? dropFeed,
        DeathRecapService? deathRecap,
        LadderService? ladderService,
        Action<string> log,
        string? deletedBackupsDir = null,
        string? legacySavesDir = null,
        Func<object?>? savesDbProvider = null)
    {
        _store = store;
        _access = access;
        _chatHub = chatHub;
        _dropFeed = dropFeed;
        _deathRecap = deathRecap;
        _ladderService = ladderService;
        _log = log;
        _deletedBackupsDir = string.IsNullOrWhiteSpace(deletedBackupsDir) ? DefaultDeletedBackupsDir : deletedBackupsDir;
        _legacySavesDir = string.IsNullOrWhiteSpace(legacySavesDir) ? DefaultLegacySavesDir : legacySavesDir;
        _usesCustomSavesDb = savesDbProvider is not null;
        _savesDbProvider = savesDbProvider ?? DefaultSavesDbProvider;
        _shadowPredicate = IsAccountHiddenFromPortal;
    }

    public ModerationStore Store => _store;
    public IReadOnlyList<ModerationStatCatalogItem> StatCatalog => BuiltInStatCatalog;
    public IReadOnlyList<ModerationStatPreset> StatPresets => BuiltInStatPresets;

    static object? DefaultSavesDbProvider() =>
        Saves.IsOpen ? typeof(Saves).GetProperty("Db", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) : null;

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        if (Interlocked.Exchange(ref _registered, 1) != 0) return;

        _beforeEnterSub = GameEvents.BeforeEnterMessages.Add(ownerId, OnBeforeEnterMessages);
        _playerIgnoredSub = GameEvents.PlayerIgnored.Add(ownerId, OnPlayerIgnored);
        _dropsSub = GameEvents.Drops.Add(ownerId, OnDrops);
        _chestDropsSub = GameEvents.ChestDrops.Add(ownerId, OnChestDrops);
        _experienceSub = GameEvents.Experience.Add(ownerId, OnExperience);
        _statSourcesSub = GameEvents.PlayerStatSources.Add(ownerId, OnPlayerStatSources);
        SyncChatModerationFilter();

        if (_dropFeed is not null)
        {
            _dropFeed.IsAccountShadowBanned = _shadowPredicate;
            _dropFeed.IsChatRestricted = IsAccountShadowBanned;
        }
        if (_deathRecap is not null) _deathRecap.IsAccountShadowBanned = _shadowPredicate;
        if (_ladderService is not null) _ladderService.IsAccountShadowBanned = _shadowPredicate;

        _store.Changed += OnStoreChanged;
        _expiryTimer = new Timer(_ =>
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            try { _store.PruneExpired(); }
            catch (Exception ex) { _log($"[moderation] expiry cleanup error: {ex.Message}"); }
        }, null, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        _store.Changed -= OnStoreChanged;
        try { _expiryTimer?.Dispose(); } catch { }
        _expiryTimer = null;

        DisposeSafe(ref _beforeEnterSub);
        DisposeSafe(ref _playerIgnoredSub);
        DisposeSafe(ref _dropsSub);
        DisposeSafe(ref _chestDropsSub);
        DisposeSafe(ref _experienceSub);
        DisposeSafe(ref _statSourcesSub);
        lock (_chatFilterLock)
            DisposeSafe(ref _chatFilterSub);

        if (_dropFeed is not null && ReferenceEquals(_dropFeed.IsAccountShadowBanned, _shadowPredicate))
        {
            _dropFeed.IsAccountShadowBanned = null;
            _dropFeed.IsChatRestricted = null;
            _dropFeed.BumpVersion();
        }
        if (_deathRecap is not null && ReferenceEquals(_deathRecap.IsAccountShadowBanned, _shadowPredicate))
        {
            _deathRecap.IsAccountShadowBanned = null;
            _deathRecap.BumpVersion();
        }
        if (_ladderService is not null && ReferenceEquals(_ladderService.IsAccountShadowBanned, _shadowPredicate))
        {
            _ladderService.IsAccountShadowBanned = null;
            _ladderService.InvalidateCache();
        }
    }

    static void DisposeSafe(ref IDisposable? sub)
    {
        var current = Interlocked.Exchange(ref sub, null);
        if (current is null) return;
        try { current.Dispose(); } catch { }
    }

    void OnStoreChanged(bool shadowBanChanged)
    {
        SyncChatModerationFilter();
        if (shadowBanChanged)
            NotifyShadowBanCaches();
    }

    void SyncChatModerationFilter()
    {
        if (_chatHub is null) return;
        lock (_chatFilterLock)
        {
            if (Volatile.Read(ref _disposed) != 0 || !_store.HasActiveMutes)
            {
                DisposeSafe(ref _chatFilterSub);
                return;
            }
            if (_chatFilterSub is null)
                _chatFilterSub = _chatHub.AddModerationFilter(OnChatModeration);
        }
    }

    void NotifyShadowBanCaches()
    {
        try { _dropFeed?.BumpVersion(); } catch { }
        try { _deathRecap?.BumpVersion(); } catch { }
        try { _ladderService?.InvalidateCache(); } catch { }
    }

    public bool IsAccountShadowBanned(string? account) =>
        Volatile.Read(ref _disposed) == 0 && _store.TryGetActiveShadowBan(account, out _);

    public bool IsAccountHiddenFromPortal(string? account) =>
        _store.Damaged || Volatile.Read(ref _disposed) != 0 || _store.IsAccountHiddenFromPortal(account);

    // ---- 1. Online + Offline Player Discovery -------------------------------------------------

    public List<Player> GetOnlinePlayers()
    {
        var list = new List<Player>();
        var seen = new HashSet<Player>();
        try
        {
            foreach (var p in Program.InGame.Keys)
            {
                if (p is null || p.Closed) continue;
                if (seen.Add(p)) list.Add(p);
            }
        }
        catch { }

        try
        {
            foreach (var p in StashAdminService.GetOnlinePlayers())
            {
                if (p is null || p.Closed) continue;
                if (seen.Add(p)) list.Add(p);
            }
        }
        catch { }

        return list;
    }

    public List<ModerationAccountSummary> ListPlayers()
    {
        var snap = _store.GetSnapshot();
        var bansByAcc = new Dictionary<string, ModerationBanRecord>(StringComparer.OrdinalIgnoreCase);
        var bansByIp = new Dictionary<string, ModerationBanRecord>(StringComparer.OrdinalIgnoreCase);
        foreach (var b in snap.Bans)
        {
            if (b.Account.Length > 0 && !bansByAcc.ContainsKey(b.Account)) bansByAcc[b.Account] = b;
            if (b.Ip.Length > 0 && !bansByIp.ContainsKey(b.Ip)) bansByIp[b.Ip] = b;
        }
        var mutesByAcc = snap.Mutes.GroupBy(m => m.Account, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var shadowsByAcc = snap.ShadowBans.GroupBy(s => s.Account, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var buffsByAcc = snap.AccountBuffs.GroupBy(b => b.Account, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var accountsMap = new Dictionary<string, List<ModerationCharacterSummary>>(StringComparer.OrdinalIgnoreCase);
        var onlineIps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var onlineByChar = new Dictionary<string, ModerationCharacterSummary>(StringComparer.OrdinalIgnoreCase);

        void EnsureAccount(string acc)
        {
            if (string.IsNullOrWhiteSpace(acc)) return;
            string clean = acc.Trim();
            if (!accountsMap.ContainsKey(clean))
                accountsMap[clean] = [];
        }

        // 1) Online players
        foreach (var p in GetOnlinePlayers())
        {
            string acc = (p.Character?.Account ?? "").Trim();
            string charName = Program.CharacterName(p).Trim();
            if (acc.Length == 0 && charName.Length == 0) continue;
            if (acc.Length == 0) acc = charName;

            string ip = ModerationStore.NormalizeIp(p.Connection?.Remote);
            string league = p.Character?.League ?? LeagueCatalog.Standard;
            int level = 1;
            try
            {
                int liveLvl = Program.PlayerOf(p).Level;
                if (liveLvl > level) level = liveLvl;
            }
            catch { }

            int classRow = p.Character?.ClassRow ?? 0;
            string cls = Enum.IsDefined((CharacterClass)classRow)
                ? ((CharacterClass)classRow).ToString()
                : "";
            string area = p.Layout?.Id ?? "";
            string? areaName = null;
            if (!string.IsNullOrEmpty(area))
            {
                try
                {
                    if (ClientTables.TableOrNull("WorldAreas") is { } waTbl)
                    {
                        foreach (var r in waTbl)
                        {
                            if (string.Equals(r.TextOrNull("Id"), area, StringComparison.OrdinalIgnoreCase))
                            {
                                string nm = r.TextOrNull("Name") ?? "";
                                if (nm.Length > 0 && nm != "0") areaName = nm;
                                break;
                            }
                        }
                    }
                }
                catch { }
            }

            EnsureAccount(acc);
            if (ip.Length > 0) onlineIps[acc] = ip;
            if (charName.Length > 0)
            {
                _charToAccount[charName] = acc;
                var summary = new ModerationCharacterSummary(
                    Id: p.Character?.Id.ToString() ?? "",
                    Account: acc,
                    Character: charName,
                    League: league,
                    Level: level,
                    ClassName: cls,
                    AreaId: area,
                    Ip: ip,
                    Online: true,
                    LastPlayedUtc: DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                    AreaName: areaName);
                onlineByChar[charName] = summary;
            }
        }

        // 2) Offline characters from Saves.Db reflection
        var dbChars = ReadDbCharacters();
        foreach (var c in dbChars)
        {
            if (c.Account.Length == 0) continue;
            EnsureAccount(c.Account);
            if (c.Character.Length > 0)
                _charToAccount[c.Character] = c.Account;

            if (onlineByChar.TryGetValue(c.Character, out var onlineChar))
            {
                accountsMap[c.Account].Add(onlineChar with { Id = c.Id.Length > 0 ? c.Id : onlineChar.Id });
                onlineByChar.Remove(c.Character);
            }
            else
            {
                accountsMap[c.Account].Add(c);
            }
        }

        // Remaining online-only characters (e.g. unsaved or in-memory test sessions)
        foreach (var onlineChar in onlineByChar.Values)
        {
            EnsureAccount(onlineChar.Account);
            accountsMap[onlineChar.Account].Add(onlineChar);
        }

        // 3) Accounts from auth.db (may have zero characters yet)
        var (authAccounts, _, _) = _access.ReadAuthDbAccounts();
        foreach (string a in authAccounts) EnsureAccount(a);

        // 4) Accounts referenced by active moderation rules (even if DB is empty)
        foreach (var b in snap.Bans) EnsureAccount(b.Account);
        foreach (var m in snap.Mutes) EnsureAccount(m.Account);
        foreach (var s in snap.ShadowBans) EnsureAccount(s.Account);
        foreach (var bf in snap.AccountBuffs) EnsureAccount(bf.Account);

        var result = new List<ModerationAccountSummary>(accountsMap.Count);
        foreach (var (acc, chars) in accountsMap)
        {
            var sortedChars = chars
                .OrderByDescending(c => c.Online)
                .ThenByDescending(c => c.Level)
                .ThenBy(c => c.Character, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var primary = sortedChars.FirstOrDefault();
            bool online = sortedChars.Any(c => c.Online);
            string ip = onlineIps.GetValueOrDefault(acc, "");

            bansByAcc.TryGetValue(acc, out var activeBan);
            if (activeBan is null && ip.Length > 0)
                bansByIp.TryGetValue(ip, out activeBan);

            mutesByAcc.TryGetValue(acc, out var activeMute);
            shadowsByAcc.TryGetValue(acc, out var activeShadow);
            buffsByAcc.TryGetValue(acc, out var activeBuff);

            result.Add(new ModerationAccountSummary(
                Account: acc,
                Online: online,
                Ip: ip,
                ActiveCharacter: primary?.Character ?? "",
                ActiveLeague: primary?.League ?? "",
                ActiveLevel: primary?.Level ?? 0,
                ActiveClass: primary?.ClassName ?? "",
                ActiveArea: primary?.AreaId ?? "",
                Banned: activeBan is not null,
                Muted: activeMute is not null && activeMute.Mode == "hard",
                ShadowMuted: activeMute is not null && activeMute.Mode == "shadow",
                ShadowBanned: activeShadow is not null,
                HasBuffs: activeBuff is not null,
                ActiveBan: activeBan,
                ActiveMute: activeMute,
                ActiveShadowBan: activeShadow,
                ActiveBuff: activeBuff,
                Characters: sortedChars));
        }

        return result
            .OrderByDescending(a => a.Online)
            .ThenByDescending(a => a.Banned || a.Muted || a.ShadowMuted || a.ShadowBanned || a.HasBuffs)
            .ThenBy(a => a.Account, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public object GetOverviewPayload()
    {
        var snap = _store.GetSnapshot();
        var accounts = ListPlayers();
        var onlineChars = accounts
            .SelectMany(a => a.Characters)
            .Where(c => c.Online)
            .ToList();

        return new
        {
            Ok = true,
            OnlineCount = onlineChars.Count,
            TotalAccounts = accounts.Count,
            Accounts = accounts,
            Players = onlineChars,
            Bans = snap.Bans,
            Mutes = snap.Mutes,
            ShadowBans = snap.ShadowBans,
            Buffs = snap.AccountBuffs,
            AuditLog = snap.AuditLog,
            StatCatalog = BuiltInStatCatalog,
            StatPresets = BuiltInStatPresets,
            DeletedBackups = ListDeletedBackups(),
        };
    }

    // ---- 2. Safe Kick (0x0026 + optional logout IPC + Program.EndAsync off AreaFrames) --------

    public async Task<ModerationKickResult> KickAsync(string? account, string? character, string? reason, bool logoutSession)
    {
        string cleanAcc = (account ?? "").Trim();
        string cleanChar = (character ?? "").Trim();
        if (cleanAcc.Length == 0 && cleanChar.Length == 0)
            return new ModerationKickResult(false, 0, [], logoutSession, "Account or character is required.");

        string cleanReason = string.IsNullOrWhiteSpace(reason) ? "Disconnected by server administrator." : reason.Trim();
        if (cleanReason.Length > 240) cleanReason = cleanReason[..240];

        var targets = FindOnlinePlayers(cleanAcc, cleanChar, ip: null);
        if (targets.Count == 0)
            return new ModerationKickResult(false, 0, [], logoutSession, "Target player is not currently online.");

        var kickedNames = new List<string>(targets.Count);
        foreach (var player in targets)
        {
            string cname = Program.CharacterName(player);
            await KickPlayerCoreAsync(player, cleanReason, logoutSession).ConfigureAwait(false);
            kickedNames.Add(cname.Length > 0 ? cname : (player.Character?.Account ?? "unknown"));
        }

        _store.RecordAudit(
            "kick",
            cleanChar.Length > 0 ? cleanChar : cleanAcc,
            $"logout={logoutSession} count={kickedNames.Count} | {cleanReason}");

        return new ModerationKickResult(true, kickedNames.Count, kickedNames, logoutSession);
    }

    /// <summary>
    /// Must NEVER be awaited inside AreaFrames (would deadlock Program.EndAsync).
    /// Always invoke from an HTTP handler thread or Task.Run.
    /// </summary>
    internal async Task KickPlayerCoreAsync(Player player, string reason, bool logoutSession)
    {
        string cleanReason = string.IsNullOrWhiteSpace(reason) ? "Disconnected by server administrator." : reason.Trim();

        // 1) Send S→C 0x0026 Disconnect(0x0d, reason) so the PoE client natively displays the reason.
        if (!player.Closed && player.Connection?.Outbox is { } outbox)
        {
            try
            {
                await outbox(
                    InstanceProtocol.Disconnect(InstanceProtocol.DisconnectErrorCode, cleanReason),
                    $"0x0026 disconnect: {cleanReason}").ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException) { }
            catch (Exception ex) { _log($"[moderation] kick outbox failed: {ex.Message}"); }
        }

        // 2) Optionally tell Auth process via InstanceControl IPC to close login session (returns user to login screen).
        if (logoutSession && player.Ticket != 0)
            await TryLogoutAuthSessionAsync(player.Ticket).ConfigureAwait(false);

        // 3) Guarantee Save + UnpinAndFlushSession + Left via Program.EndAsync (strictly off AreaFrames).
        if (player.HasClient || player.Connection?.Connected == true || player.Connection?.Outbox is not null)
        {
            try
            {
                await Program.EndAsync(player, $"moderation: {cleanReason}").WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                player.Closed = true;
                _log($"[moderation] Program.EndAsync timed out for {Program.CharacterName(player)}");
            }
            catch (Exception ex)
            {
                player.Closed = true;
                _log($"[moderation] Program.EndAsync failed: {ex.Message}");
            }
        }
        else
        {
            player.Closed = true;
        }
    }

    async Task TryLogoutAuthSessionAsync(uint ticket)
    {
        if (ticket == 0) return;
        try
        {
            await InstanceControl.CallAsync(new ControlRequest
            {
                Op = "logout",
                Ticket = ticket,
            }).WaitAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log($"[moderation] InstanceControl logout skipped/unavailable (ticket=0x{ticket:x8}): {ex.Message}");
        }
    }

    // ---- 3. Temp / Permanent Bans (Account + Normalized IP + BeforeEnterMessages) -------------

    public async Task<(ModerationBanRecord Ban, int KickedCount)> BanAsync(
        string? account,
        string? ip,
        string? reason,
        int? durationMinutes,
        string? createdBy = null)
    {
        var record = _store.UpsertBan(account, ip, reason, durationMinutes, createdBy);
        string disconnectMsg = FormatBanDisconnectMessage(record);

        var targets = FindOnlinePlayers(record.Account, character: null, ip: record.Ip);
        foreach (var player in targets)
            await KickPlayerCoreAsync(player, disconnectMsg, logoutSession: true).ConfigureAwait(false);

        return (record, targets.Count);
    }

    public int Unban(string? id, string? account, string? ip) =>
        _store.RemoveBan(id, account, ip);

    /// <summary>
    /// Hot-path hook on GameEvents.BeforeEnterMessages.
    /// Returns cached Array.Empty (0 bytes allocated) when no active bans match.
    /// For banned account/IP, returns S→C 0x0026 Disconnect(0x0d, reasonWithExpiry) before 0x0021 EnterArea
    /// and schedules Auth logout + Program.EndAsync off-frame via Task.Run.
    /// </summary>
    public IEnumerable<(string Log, byte[] Message)> OnBeforeEnterMessages(Player player)
    {
        if (_store.Damaged || (player.Character?.Name is string name && _deleting.ContainsKey(name)))
            return OnBeforeEnterBannedSlow(player, new("maintenance", "", "", "Temporary maintenance", "", null, "server"));
        if (Volatile.Read(ref _disposed) != 0 || !_store.HasActiveBans)
            return Array.Empty<(string Log, byte[] Message)>();

        if (!_store.TryGetActiveBan(player.Character?.Account, player.Connection?.Remote, out var ban))
            return Array.Empty<(string Log, byte[] Message)>();

        return OnBeforeEnterBannedSlow(player, ban);
    }

    (string Log, byte[] Message)[] OnBeforeEnterBannedSlow(Player player, ModerationBanRecord ban)
    {
        string msg = FormatBanDisconnectMessage(ban);
        byte[] packet = InstanceProtocol.Disconnect(InstanceProtocol.DisconnectErrorCode, msg);

        // Never await Program.EndAsync synchronously inside connection/area enter flow: run in background Task.Run.
        _ = Task.Run(() => TerminateBannedEntryAsync(player, msg));

        return
        [
            ($"0x0026 disconnect (banned): {msg}", packet),
        ];
    }

    async Task TerminateBannedEntryAsync(Player player, string reason)
    {
        try
        {
            if (player.Ticket != 0)
                await TryLogoutAuthSessionAsync(player.Ticket).ConfigureAwait(false);

            if (player.HasClient || player.Connection?.Connected == true)
            {
                await Task.Delay(50).ConfigureAwait(false);
                await Program.EndAsync(player, $"banned: {reason}").WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
            }
            else
            {
                player.Closed = true;
            }
        }
        catch (Exception ex)
        {
            player.Closed = true;
            _log($"[moderation] background ban disconnect cleanup: {ex.Message}");
        }
    }

    public static string FormatBanDisconnectMessage(ModerationBanRecord ban)
    {
        string expiryText = string.IsNullOrWhiteSpace(ban.ExpiresUtc)
            ? "Permanent"
            : DateTimeOffset.TryParse(ban.ExpiresUtc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dto)
                ? $"Until {dto.UtcDateTime:yyyy-MM-dd HH:mm} UTC"
                : ban.ExpiresUtc;
        return $"Banned ({expiryText}): {ban.Reason}";
    }

    // ---- 4. Hard Mute & Shadow Mute (ChatHubService + GameEvents.PlayerIgnored) ---------------

    public ModerationMuteRecord Mute(string account, string? mode, string? reason, int? durationMinutes) =>
        _store.UpsertMute(account, mode, reason, durationMinutes);

    public bool Unmute(string account) =>
        _store.RemoveMute(account);

    public ChatMessageVerdict OnChatModeration(ChatMessageContext context)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_store.HasActiveMutes)
            return ChatMessageVerdict.AllowVerdict;

        if (!string.IsNullOrWhiteSpace(context.SenderName) && !string.IsNullOrWhiteSpace(context.AccountName))
            _charToAccount[context.SenderName.Trim()] = context.AccountName.Trim();

        if (!TryResolveMuteForSender(string.IsNullOrWhiteSpace(context.AccountName) ? context.Player?.Character?.Account : context.AccountName, context.SenderName, out var mute))
            return ChatMessageVerdict.AllowVerdict;

        if (string.Equals(mute.Mode, "shadow", StringComparison.OrdinalIgnoreCase))
            return ChatMessageVerdict.ShadowMute(mute.Reason);

        return ChatMessageVerdict.HardMute(FormatMuteNotice(mute));
    }

    /// <summary>
    /// Matches both account name and character name on GameEvents.PlayerIgnored.
    /// Deliberately avoids GameEvents.ChatAvailabilityQuery (which can be bypassed by /afk at ModuleRank 1).
    /// </summary>
    public bool OnPlayerIgnored(Player viewer, string sender)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_store.HasActiveMutes || string.IsNullOrEmpty(sender))
            return false;

        if (!TryResolveMuteForSender(accountHint: null, senderName: sender, out var mute))
            return false;

        string? viewerAccount = viewer.Character?.Account;
        if (!string.IsNullOrEmpty(viewerAccount) && viewerAccount.Equals(mute.Account, StringComparison.OrdinalIgnoreCase))
            return false;

        return true;
    }

    bool TryResolveMuteForSender(string? accountHint, string? senderName, out ModerationMuteRecord mute)
    {
        if (!string.IsNullOrWhiteSpace(accountHint))
            return _store.TryGetActiveMute(accountHint.Trim(), out mute);

        if (!string.IsNullOrEmpty(senderName))
        {
            if (_store.TryGetActiveMute(senderName, out mute))
                return true;

            if (_charToAccount.TryGetValue(senderName, out string? mapped) && _store.TryGetActiveMute(mapped, out mute))
                return true;

            foreach (var p in Program.InGame.Keys)
            {
                string cname = Program.CharacterName(p);
                string? acc = p.Character?.Account;
                if (string.IsNullOrEmpty(acc)) continue;
                if (cname.Equals(senderName, StringComparison.OrdinalIgnoreCase))
                {
                    _charToAccount[cname] = acc;
                    if (_store.TryGetActiveMute(acc, out mute))
                        return true;
                }
            }
        }

        mute = null!;
        return false;
    }

    static string FormatMuteNotice(ModerationMuteRecord mute)
    {
        string expiry = string.IsNullOrWhiteSpace(mute.ExpiresUtc)
            ? "Permanent"
            : DateTimeOffset.TryParse(mute.ExpiresUtc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dto)
                ? $"until {dto.UtcDateTime:yyyy-MM-dd HH:mm} UTC"
                : mute.ExpiresUtc;
        return $"[Moderation] You are muted ({expiry}): {mute.Reason}";
    }

    // ---- 5. Shadow-Ban (Silent Drop/XP Cuts + Public Portal Hiding) ---------------------------

    public ModerationShadowBanRecord ShadowBan(
        string account,
        double? dropQuantityMult,
        double? dropRarityMult,
        double? goldMult,
        double? xpMult,
        bool? suppressUniqueDrops,
        bool? hideFromPublicPortal,
        string? reason,
        int? durationMinutes) =>
        _store.UpsertShadowBan(
            account,
            dropQuantityMult,
            dropRarityMult,
            goldMult,
            xpMult,
            suppressUniqueDrops,
            hideFromPublicPortal,
            reason,
            durationMinutes);

    public bool ShadowUnban(string account) =>
        _store.RemoveShadowBan(account);

    static readonly Action<List<ItemDrops.Drop>> SuppressUniqueDropsTransform = static drops =>
    {
        for (int i = drops.Count - 1; i >= 0; i--)
        {
            if (drops[i].Item.Rarity == ItemRarity.Unique)
                drops.RemoveAt(i);
        }
    };

    public void OnDrops(DropRoll roll)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_store.HasAnyDropOrXpRules)
            return;

        string? account = roll.Player.Character?.Account;
        if (string.IsNullOrEmpty(account))
            return;

        if (_store.TryGetActiveShadowBan(account, out var sb))
        {
            roll.Quantity *= sb.DropQuantityMult;
            roll.Rarity *= sb.DropRarityMult;
            roll.Gold *= sb.GoldMult;
            if (sb.SuppressUniqueDrops)
                roll.AddTransform(SuppressUniqueDropsTransform);
        }

        if (_store.TryGetAccountBuff(account, out var buff))
        {
            if (Math.Abs(buff.DropQuantityMult - 1.0) > 1e-6)
                roll.Quantity *= buff.DropQuantityMult;
            if (Math.Abs(buff.DropRarityMult - 1.0) > 1e-6)
                roll.Rarity *= buff.DropRarityMult;
        }
    }

    public void OnChestDrops(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_store.HasActiveShadowBans || drops.Count == 0)
            return;

        if (!_store.TryGetActiveShadowBan(player.Character?.Account, out var sb))
            return;

        for (int i = drops.Count - 1; i >= 0; i--)
        {
            if (sb.SuppressUniqueDrops && drops[i].Item.Rarity == ItemRarity.Unique)
            {
                drops.RemoveAt(i);
                continue;
            }
            if (sb.DropQuantityMult < 0.999999 && (sb.DropQuantityMult <= 0.0 || Random.Shared.NextDouble() > sb.DropQuantityMult))
                drops.RemoveAt(i);
        }
    }

    public void OnExperience(ExperienceGain gain)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_store.HasAnyDropOrXpRules || gain.Experience == 0)
            return;

        string? account = gain.Player.Character?.Account;
        if (string.IsNullOrEmpty(account))
            return;

        double mult = 1.0;
        if (_store.TryGetActiveShadowBan(account, out var sb))
            mult *= sb.XpMult;
        if (_store.TryGetAccountBuff(account, out var buff))
            mult *= buff.XpMult;

        if (Math.Abs(mult - 1.0) <= 1e-6)
            return;

        double scaled = Math.Round(gain.Experience * mult);
        gain.Experience = scaled <= 0.0 ? 0u : scaled >= uint.MaxValue ? uint.MaxValue : (uint)scaled;
    }

    // ---- 6. Personal Account Buffs / Debuffs (PlayerStatSources + Live Recalc) ----------------

    public Dictionary<uint, int> OnPlayerStatSources(Player player, Dictionary<uint, int> sources)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_store.HasAccountBuffs)
            return sources;

        if (!_store.TryGetAccountBuff(player.Character?.Account, out var buff) || buff.StatMods.Count == 0)
            return sources;

        var mods = buff.StatMods;
        for (int i = 0; i < mods.Count; i++)
        {
            var m = mods[i];
            long next = (long)sources.GetValueOrDefault(m.StatId) + m.Value;
            sources[m.StatId] = (int)Math.Clamp(next, int.MinValue, int.MaxValue);
        }
        return sources;
    }

    public async Task<(AccountBuffRecord Buff, int RefreshedOnline)> SaveAccountBuffsAsync(
        string account,
        IEnumerable<AccountStatMod>? statMods,
        double? xpMult,
        double? dropQuantityMult,
        double? dropRarityMult,
        string? note)
    {
        var record = _store.UpsertAccountBuff(account, statMods, xpMult, dropQuantityMult, dropRarityMult, note);
        int refreshed = await RefreshOnlineAccountStatsAsync(record.Account).ConfigureAwait(false);
        return (record, refreshed);
    }

    public async Task<(bool Removed, int RefreshedOnline)> ClearAccountBuffsAsync(string account)
    {
        bool removed = _store.RemoveAccountBuff(account);
        int refreshed = await RefreshOnlineAccountStatsAsync(account).ConfigureAwait(false);
        return (removed, refreshed);
    }

    async Task<int> RefreshOnlineAccountStatsAsync(string account)
    {
        if (Volatile.Read(ref _disposed) != 0 || string.IsNullOrWhiteSpace(account))
            return 0;

        SourceRevisionClock.Bump();
        int refreshed = 0;
        foreach (var player in FindOnlinePlayers(account, character: null, ip: null))
        {
            if (player.Closed || player.LeavingArea || !player.Connection.PlayerSent)
                continue;
            try
            {
                Game.InvalidatePlayerStatSources(player);
                Game.MarkPlayerStats(player, PlayerStatStep.Subscribers);
                await Game.SendPlayerStatSnapshot(player, () => Game.PlayerStatsOffFrames(player), null).ConfigureAwait(false);
                refreshed++;
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }
            catch (Exception ex) { _log($"[moderation] live stat refresh failed for {account}: {ex.Message}"); }
        }
        return refreshed;
    }

    // ---- 7. Safe Character Deletion (Kick + JSON Backup + ForgetXP + SqliteAccountStore) ------

    internal TimeSpan EndWait { get; init; } = TimeSpan.FromSeconds(10);

    public async Task<ModerationDeleteCharacterResult> DeleteCharacterAsync(string? account, string? character, string? confirmName)
    {
        string cleanAcc = (account ?? "").Trim();
        string cleanChar = (character ?? "").Trim();
        string cleanConfirm = (confirmName ?? "").Trim();

        if (cleanChar.Length == 0)
            return new ModerationDeleteCharacterResult(false, cleanAcc, cleanChar, false, "", false, "Character name is required.");

        if (!string.Equals(cleanChar, cleanConfirm, StringComparison.Ordinal))
            return new ModerationDeleteCharacterResult(false, cleanAcc, cleanChar, false, "", false, "Confirmation name does not match the character name.");

        object? db = _savesDbProvider();
        if (db is null)
            return new ModerationDeleteCharacterResult(false, cleanAcc, cleanChar, false, "", false, "Save database is not open.");

        var row = FindDbCharacter(db, cleanChar);
        if (row is null)
            return new ModerationDeleteCharacterResult(false, cleanAcc, cleanChar, false, "", false, $"Character '{cleanChar}' not found in database.");

        if (cleanAcc.Length > 0 && !row.Account.Equals(cleanAcc, StringComparison.OrdinalIgnoreCase))
            return new ModerationDeleteCharacterResult(false, cleanAcc, cleanChar, false, "", false, $"Character '{row.Character}' does not belong to account '{cleanAcc}'.");

        if (!Guid.TryParse(row.Id, out Guid charGuid))
            return new ModerationDeleteCharacterResult(false, row.Account, row.Character, false, "", false, $"Invalid character id '{row.Id}'.");

        if (_store.Damaged)
            return new(false, row.Account, row.Character, false, "", false, "Moderation history unavailable.");
        if (!_deleting.TryAdd(row.Character, 0))
            return new(false, row.Account, row.Character, false, "", false, "Deletion already in progress.");
        bool wasOnline = false;
        string backupPath = "";
        try
        {
            foreach (var player in Program.InGame.Keys.Where(p =>
                string.Equals(p.Character?.Name, row.Character, StringComparison.OrdinalIgnoreCase)).ToArray())
            {
                wasOnline = true;
                if (player.Ticket != 0) await TryLogoutAuthSessionAsync(player.Ticket).ConfigureAwait(false);
                await Program.EndAsync(player, "Character deletion").WaitAsync(EndWait).ConfigureAwait(false);
            }

            var loadedSave = _usesCustomSavesDb ? LoadSaveFromCustomDb(db, row.Character) : CharacterSaves.Load(row.Character);
            if (loadedSave is null)
            {
                bool absent = false;
                QueryDb(db, "SELECT COUNT(*) FROM character_saves WHERE name = $name AND deleted_utc IS NULL",
                    [("$name", row.Character)], r => absent = r.GetInt64(0) == 0);
                if (!absent) throw new InvalidDataException("Character save could not be read.");
            }

            Directory.CreateDirectory(_deletedBackupsDir);
            string timestamp = $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}";
            string safeAcc = SanitizeFileName(row.Account);
            string safeChar = SanitizeFileName(row.Character);
            backupPath = Path.Combine(_deletedBackupsDir, $"{safeAcc}_{safeChar}_{timestamp}.json");
            var envelope = new
            {
                Account = row.Account,
                Character = row.Character,
                CharacterId = charGuid,
                League = row.League,
                Class = row.ClassName,
                Level = row.Level,
                DeletedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                Save = loadedSave,
            };

            string backupJson = JsonSerializer.Serialize(envelope, BackupJsonOptions);
            using (var stream = new FileStream(backupPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(System.Text.Encoding.UTF8.GetBytes(backupJson));
                stream.Flush(true);
            }
            VerifyBackup(backupPath, charGuid, backupJson);
            if (FindDbCharacter(db, row.Character)?.Id != row.Id || Program.InGame.Keys.Any(p =>
                string.Equals(p.Character?.Name, row.Character, StringComparison.OrdinalIgnoreCase)
                && !p.Connection.Ended.Task.IsCompletedSuccessfully))
                throw new InvalidOperationException("Character or session changed during backup.");

            InvokeDeleteCharacterOnDb(db, charGuid);
            bool gone = false;
            QueryDb(db, "SELECT COUNT(*) FROM account_characters WHERE id = $id", [("$id", row.Id)],
                r => gone = r.GetInt64(0) == 0);
            if (!gone) throw new InvalidOperationException("Character deletion not confirmed.");
            CharacterSaves.ForgetExperience(row.Character);
            bool legacyMoved = TryMoveLegacySave(row.Character, safeAcc, safeChar, timestamp);
            _charToAccount.TryRemove(row.Character, out _);
            try { _ladderService?.ForgetCharacter(row.Character); } catch { }
            try { _store.RecordAudit("delete_character", $"{row.Account}/{row.Character}", $"wasOnline={wasOnline} backup={Path.GetFileName(backupPath)} legacyMoved={legacyMoved}"); }
            catch (BalanceSaveException) { _log("[moderation] Character deleted, audit entry could not be saved."); }
            return new ModerationDeleteCharacterResult(true, row.Account, row.Character, wasOnline, backupPath, legacyMoved);
        }
        catch (Exception ex)
        {
            _log($"[moderation] deletion failed: {ex.GetBaseException().Message}");
            return new(false, row.Account, row.Character, wasOnline, backupPath, false, "Character deletion failed.");
        }
        finally { _deleting.TryRemove(row.Character, out _); }
    }

    internal static void VerifyBackup(string path, Guid expected, string json)
    {
        string actual = File.ReadAllText(path);
        var copy = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(actual, BackupJsonOptions)!;
        var fields = new Dictionary<string, JsonElement>(copy, StringComparer.OrdinalIgnoreCase);
        if (actual != json || fields["CharacterId"].GetGuid() != expected)
            throw new InvalidDataException("Character backup mismatch.");
        if (fields["Save"].ValueKind != JsonValueKind.Null &&
            fields["Save"].Deserialize<CharacterSaves.Save>(BackupJsonOptions) == null)
            throw new InvalidDataException("Unreadable character backup.");
    }

    public List<DeletedCharacterBackupInfo> ListDeletedBackups(int maxCount = 30)
    {
        var list = new List<DeletedCharacterBackupInfo>();
        try
        {
            if (!Directory.Exists(_deletedBackupsDir)) return list;
            foreach (var fi in new DirectoryInfo(_deletedBackupsDir)
                .EnumerateFiles("*.json")
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Take(Math.Clamp(maxCount, 1, 100)))
            {
                list.Add(new DeletedCharacterBackupInfo(
                    FileName: fi.Name,
                    Path: fi.FullName,
                    ModifiedUtc: fi.LastWriteTimeUtc.ToString("O", CultureInfo.InvariantCulture),
                    SizeBytes: fi.Length));
            }
        }
        catch { }
        return list;
    }

    // ---- Internal Helpers & Saves.Db Reflection -----------------------------------------------

    List<Player> FindOnlinePlayers(string? account, string? character, string? ip)
    {
        string cleanAcc = (account ?? "").Trim();
        string cleanChar = (character ?? "").Trim();
        string cleanIp = ModerationStore.NormalizeIp(ip);

        var matches = new List<Player>();
        foreach (var p in GetOnlinePlayers())
        {
            bool match = false;
            if (cleanChar.Length > 0 && Program.CharacterName(p).Equals(cleanChar, StringComparison.OrdinalIgnoreCase))
                match = true;
            if (!match && cleanAcc.Length > 0 && string.Equals(p.Character?.Account, cleanAcc, StringComparison.OrdinalIgnoreCase))
                match = true;
            if (!match && cleanIp.Length > 0 && string.Equals(ModerationStore.NormalizeIp(p.Connection?.Remote), cleanIp, StringComparison.OrdinalIgnoreCase))
                match = true;
            if (match)
                matches.Add(p);
        }
        return matches;
    }

    List<ModerationCharacterSummary> ReadDbCharacters()
    {
        var list = new List<ModerationCharacterSummary>();
        object? db = _savesDbProvider();
        if (db is null) return list;

        const string sql =
            "SELECT ac.id, trim(ac.name), coalesce(trim(a.name), ''), coalesce(ac.league, ''), ac.class, ac.level, " +
            "coalesce(ac.area_id, ''), coalesce(ac.last_played_utc, '') " +
            "FROM account_characters ac LEFT JOIN accounts a ON a.id = ac.account_id " +
            "WHERE trim(ac.name) <> ''";

        try
        {
            QueryDb(db, sql, [], r =>
            {
                string id = r.IsDBNull(0) ? "" : r.GetString(0).Trim();
                string name = r.IsDBNull(1) ? "" : r.GetString(1).Trim();
                string acc = r.IsDBNull(2) ? "" : r.GetString(2).Trim();
                string league = r.IsDBNull(3) ? "" : r.GetString(3).Trim();
                int clsId = r.IsDBNull(4) ? 0 : Convert.ToInt32(r.GetValue(4));
                int level = r.IsDBNull(5) ? 1 : Convert.ToInt32(r.GetValue(5));
                string area = r.IsDBNull(6) ? "" : r.GetString(6).Trim();
                string lastPlayed = r.IsDBNull(7) ? "" : r.GetString(7).Trim();

                string clsName = Enum.IsDefined((CharacterClass)clsId)
                    ? ((CharacterClass)clsId).ToString()
                    : clsId.ToString(CultureInfo.InvariantCulture);

                list.Add(new ModerationCharacterSummary(
                    Id: id,
                    Account: acc,
                    Character: name,
                    League: league,
                    Level: level,
                    ClassName: clsName,
                    AreaId: area,
                    Ip: "",
                    Online: false,
                    LastPlayedUtc: lastPlayed));
            });
        }
        catch (Exception ex)
        {
            var root = ex is TargetInvocationException tie && tie.InnerException is not null ? tie.InnerException : ex;
            _log($"[moderation] read DB characters failed: {root.Message}");
        }
        return list;
    }

    ModerationCharacterSummary? FindDbCharacter(object db, string charName)
    {
        ModerationCharacterSummary? found = null;
        const string sql =
            "SELECT ac.id, trim(ac.name), coalesce(trim(a.name), ''), coalesce(ac.league, ''), ac.class, ac.level, " +
            "coalesce(ac.area_id, ''), coalesce(ac.last_played_utc, '') " +
            "FROM account_characters ac LEFT JOIN accounts a ON a.id = ac.account_id " +
            "WHERE lower(trim(ac.name)) = lower($name) LIMIT 1";

        QueryDb(db, sql, [("$name", charName)], r =>
        {
            string id = r.IsDBNull(0) ? "" : r.GetString(0).Trim();
            string name = r.IsDBNull(1) ? "" : r.GetString(1).Trim();
            string acc = r.IsDBNull(2) ? "" : r.GetString(2).Trim();
            string league = r.IsDBNull(3) ? "" : r.GetString(3).Trim();
            int clsId = r.IsDBNull(4) ? 0 : Convert.ToInt32(r.GetValue(4));
            int level = r.IsDBNull(5) ? 1 : Convert.ToInt32(r.GetValue(5));
            string area = r.IsDBNull(6) ? "" : r.GetString(6).Trim();
            string lastPlayed = r.IsDBNull(7) ? "" : r.GetString(7).Trim();
            string clsName = Enum.IsDefined((CharacterClass)clsId)
                ? ((CharacterClass)clsId).ToString()
                : clsId.ToString(CultureInfo.InvariantCulture);

            found = new ModerationCharacterSummary(id, acc, name, league, level, clsName, area, "", false, lastPlayed);
        });
        return found;
    }

    static CharacterSaves.Save? LoadSaveFromCustomDb(object db, string charName)
    {
        var load = typeof(SaveRows).GetMethod("LoadCharacter", [db.GetType(), typeof(string)])
            ?? throw new MissingMethodException("SaveRows.LoadCharacter");
        return (CharacterSaves.Save?)load.Invoke(null, [db, charName]);
    }

    static void InvokeDeleteCharacterOnDb(object db, Guid charGuid)
    {
        var type = db.GetType().Assembly.GetType("GameServer.Storage.SqliteAccountStore", true)!;
        var store = Activator.CreateInstance(type, [db]) ?? throw new MissingMethodException();
        var delete = type.GetMethod("DeleteCharacter", [typeof(Guid)]) ?? throw new MissingMethodException();
        delete.Invoke(store, [charGuid]);
    }

    static void QueryDb(object db, string sql, (string Name, object Value)[] parameters, Action<DbDataReader> onRow)
    {
        var dbType = db.GetType();
        var readMethod = dbType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(m => m.Name == "Read" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1);
        var cmdMethod = dbType.GetMethod("Command", BindingFlags.Public | BindingFlags.Instance,
            [typeof(string), typeof((string, object)[])]);
        if (readMethod is null || cmdMethod is null) return;

        Func<int> work = () =>
        {
            using var cmd = (DbCommand?)cmdMethod.Invoke(db, [sql, parameters]);
            if (cmd is null) return 0;
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) onRow(reader);
            return 0;
        };

        readMethod.MakeGenericMethod(typeof(int)).Invoke(db, [work]);
    }

    bool TryMoveLegacySave(string actualName, string safeAcc, string safeChar, string timestamp)
    {
        try
        {
            if (!Directory.Exists(_legacySavesDir)) return false;
            string[] candidates =
            [
                Path.Combine(_legacySavesDir, safeChar + ".json"),
                Path.Combine(_legacySavesDir, actualName + ".json"),
            ];
            foreach (string src in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!File.Exists(src)) continue;
                Directory.CreateDirectory(_deletedBackupsDir);
                string dst = Path.Combine(_deletedBackupsDir, $"{safeAcc}_{safeChar}_{timestamp}_legacy.json");
                File.Move(src, dst, overwrite: true);
                return true;
            }
        }
        catch (Exception ex)
        {
            _log($"[moderation] move legacy save failed: {ex.Message}");
        }
        return false;
    }

    static string SanitizeFileName(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "unknown";
        char[] invalid = Path.GetInvalidFileNameChars();
        var chars = value.Trim().Select(c => invalid.Contains(c) || c is ' ' or '.' ? '_' : c).ToArray();
        string cleaned = new string(chars).Trim('_');
        if (cleaned.Length == 0) return "unknown";
        return cleaned.Length > 48 ? cleaned[..48] : cleaned;
    }
}
