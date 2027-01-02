using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed class AutoLevelGemsEngine : IDisposable
{
    public const double CheckIntervalSeconds = 0.75;
    public static readonly string DefaultCapsFilePath = Path.Combine("data", "mods", "balance-studio-gem-caps.json");

    static readonly byte[] GemScanRows = [.. ItemModStats.EquipmentRows, PlayerInventories.Weapon2, PlayerInventories.Offhand2];

    static readonly Dictionary<string, string> GemAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cwdt"] = "Cast when Damage Taken",
        ["coc"] = "Cast On Critical Strike",
        ["cwc"] = "Cast while Channelling",
        ["cws"] = "Cast when Stunned",
        ["cod"] = "Cast on Death",
        ["gmp"] = "Greater Multiple Projectiles",
        ["lmp"] = "Lesser Multiple Projectiles",
        ["wed"] = "Elemental Damage with Attacks",
        ["aoe"] = "Increased Area of Effect",
        ["conc"] = "Concentrated Effect",
        ["ic"] = "Immortal Call",
        ["ms"] = "Molten Shell",
        ["vms"] = "Vaal Molten Shell",
        ["rf"] = "Righteous Fire",
        ["as"] = "Arcane Surge",
    };

    static readonly JsonSerializerOptions CapsJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
    };

    public sealed class CharacterGemCapProfile
    {
        public bool Paused { get; set; }
        /// <summary>Gem name -> cap level (1..30), or 0 for explicit personal unlock overriding server default caps.</summary>
        public Dictionary<string, int> Caps { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    sealed class CapsDiskModel
    {
        public Dictionary<string, CharacterGemCapProfile> Characters { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public readonly record struct SocketedGemInfo(
        int Index,
        byte Row,
        uint HostItemId,
        Item Host,
        int SocketIndex,
        Item Gem,
        string Name,
        int Level,
        bool ManuallyLocked,
        int? EffectiveCap,
        bool CapFromPersonal,
        bool BlockedByCwdt,
        int? CwdtMaxReqLevel);

    readonly record struct ReadyGemKey(uint HostItemId, int SocketIndex, uint TypeHash, int Level);

    sealed class AutoGemState
    {
        public volatile bool Dirty;
        public double LastCheckTime = double.NegativeInfinity;
        public int LastAreaHash;
        public int InFlight;
        public int StateVersion;
        public bool SkipUntilStateChanges;
        public int LastBlockedLevel;
        public int LastBlockedStateVersion;
        public long LastBlockedMutations;
        public long LastBlockedChanges;
        public long LastBlockedSources;
        public long LastBlockedConfigVersion;
        public long LastBlockedCapsVersion;
        public (int Strength, int Dexterity, int Intelligence, bool Ignore) LastAttributes;
        public int LastBlockedPassivesCount;
        public Dictionary<ReadyGemKey, double>? ReadySince;
    }

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly string _capsFilePath;
    readonly GemCatalogBridge? _gemCatalog;
    readonly List<IDisposable> _subs = [];
    OptionalAreaTick? _tick;
    readonly object _capsLock = new();
    readonly Dictionary<string, CharacterGemCapProfile> _profiles = new(StringComparer.OrdinalIgnoreCase);
    ConditionalWeakTable<Player, AutoGemState> _states = new();
    long _capsVersion;
    int _disposed;
    long _scanCount;
    long _levelUpAttempts;

    public long ScanCount => Volatile.Read(ref _scanCount);
    public long LevelUpAttempts => Volatile.Read(ref _levelUpAttempts);

    public AutoLevelGemsEngine(
        BalanceStudioState state,
        Action<string> log,
        string? capsFilePath = null,
        GemCatalogBridge? gemCatalog = null)
    {
        _state = state;
        _log = log;
        _capsFilePath = string.IsNullOrWhiteSpace(capsFilePath) ? DefaultCapsFilePath : capsFilePath;
        _gemCatalog = gemCatalog;
        LoadCapsFromDisk();
    }

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0 || _tick != null) return;

        _subs.Add(GameEvents.Kill.Add(ownerId, OnKill));
        _subs.Add(GameEvents.Experience.Add(ownerId, OnExperience));
        _subs.Add(GameEvents.PlayerEntered.Add(ownerId, OnPlayerEntered));
        _subs.Add(GameEvents.PlayerLevelUp.Add(ownerId, OnPlayerLevelUp));
        _subs.Add(GameEvents.LevelUp.Add(ownerId, OnLevelUp));
        _subs.Add(GameEvents.InventoryChanged.Add(ownerId, OnInventoryChanged));
        _tick = new(ownerId, () => _state.Current.EffectiveConvenience.AutoLevelGems, GameEvents.Always(OnAreaTick));
        _state.ConvenienceChanged += _tick.Sync;
        _tick.Sync();
        _subs.Add(GameEvents.PlayerLeaving.Add(ownerId, OnPlayerLeaving));
        _subs.Add(GameEvents.CharacterAtRest.Add(ownerId, OnCharacterAtRest));

        _subs.Add(GameEvents.Command(ownerId, "bs_gemcap",
            "/bs_gemcap [list|<gem|#> <max|stop|off>|pause|resume] — gem auto-level cap",
            async (player, args) =>
            {
                string reply = ExecuteGemCapCommand(player, args);
                await Program.PlayerOf(player).Tell(reply);
            }));

        _subs.Add(GameEvents.Command(ownerId, "bs_gemlock",
            "/bs_gemlock [list|<gem|#> <max|stop|off>|pause|resume] — alias for /bs_gemcap",
            async (player, args) =>
            {
                string reply = ExecuteGemCapCommand(player, args);
                await Program.PlayerOf(player).Tell(reply);
            }));

        _subs.Add(GameEvents.Command(ownerId, "bs_autolevel",
            "/bs_autolevel [on|off|pause|resume|status] — personal auto-level pause",
            async (player, args) =>
            {
                string reply = ExecuteAutoLevelCommand(player, args);
                await Program.PlayerOf(player).Tell(reply);
            }));
    }

    public static string CharacterKey(Player player)
    {
        if (player.Character?.Id is Guid id && id != Guid.Empty)
            return "id:" + id.ToString("N");
        string name = (player.Character?.Name ?? "").Trim();
        return "name:" + name.ToLowerInvariant();
    }

    public static (int Start, int EndExclusive) GetLinkedSocketRange(Item host, int socketIndex)
    {
        int total = host.Sockets.Count;
        if (socketIndex < 0 || socketIndex >= total) return (0, 0);
        var links = host.Links;
        if (links is null || links.Count == 0)
            return (socketIndex, socketIndex + 1);

        int offset = 0;
        for (int i = 0; i < links.Count; i++)
        {
            int size = Math.Max(1, (int)links[i]);
            int end = Math.Min(total, offset + size);
            if (socketIndex >= offset && socketIndex < end)
                return (offset, end);
            offset = end;
            if (offset >= total) break;
        }
        return (socketIndex, socketIndex + 1);
    }

    internal static bool IsCwdtSupport(ItemCatalog catalog, SkillCatalog skills, Item gem, out int effectRow)
    {
        effectRow = -1;
        if (catalog.ByHash(gem.TypeHash) is not { } baseType || catalog.Gem(baseType) is not { IsSupport: true } gemType)
            return false;
        effectRow = gemType.Variant(gem.GemVariant).Effect;
        string effId = skills.EffectId(effectRow) ?? "";
        if (effId.Equals("SupportCastWhenDamageTaken", StringComparison.OrdinalIgnoreCase)
            || effId.StartsWith("SupportCastWhenDamageTaken", StringComparison.OrdinalIgnoreCase))
            return true;
        return baseType.Name.Contains("Cast when Damage Taken", StringComparison.OrdinalIgnoreCase);
    }

    internal static int GetCwdtMaxSupportedReqLevel(ItemCatalog catalog, SkillCatalog skills, Item cwdtGem, int cwdtEffectRow)
    {
        int cwdtLevel = catalog.GemLevel(cwdtGem);
        int statCap = 0;
        var stats = skills.EffectStats(cwdtEffectRow, cwdtLevel, cwdtGem.Quality);
        for (int i = 0; i < stats.Count; i++)
        {
            if (stats[i].Item1 == Stat.LocalSupportGemMaxSkillLevelRequirementToSupport)
            {
                statCap = stats[i].Item2;
                break;
            }
        }
        int playerLevelReq = skills.PlayerLevelReq(cwdtEffectRow, cwdtLevel);
        if (playerLevelReq > 0 && statCap > 0)
            return Math.Min(playerLevelReq, statCap);
        return playerLevelReq > 0 ? playerLevelReq : statCap;
    }

    public static bool IsProtectedCwdtSelf(
        Item gem,
        ItemCatalog catalog,
        SkillCatalog skills,
        bool protectCwdtLinks,
        bool hasPersonalCap) =>
        protectCwdtLinks && !hasPersonalCap && IsCwdtSupport(catalog, skills, gem, out _);

    public static bool IsBlockedByLinkedCwdt(
        Item host,
        int socketIndex,
        Item activeGem,
        ItemCatalog catalog,
        SkillCatalog skills,
        out int? cwdtMaxReqLevel)
    {
        cwdtMaxReqLevel = null;
        if (catalog.ByHash(activeGem.TypeHash) is not { } activeBase
            || catalog.Gem(activeBase) is not { IsSupport: false } activeGemType)
            return false;

        var (start, end) = GetLinkedSocketRange(host, socketIndex);
        if (end - start <= 1) return false;

        int activeEffect = activeGemType.Variant(activeGem.GemVariant).Effect;
        int curLevel = catalog.GemLevel(activeGem);
        if (curLevel >= activeGemType.MaxLevel) return false;
        int nextReq = skills.PlayerLevelReq(activeEffect, curLevel + 1);

        int? tightestCap = null;
        for (int j = start; j < end; j++)
        {
            if (j == socketIndex || host.Sockets[j].Gem is not { } sib) continue;
            if (!IsCwdtSupport(catalog, skills, sib, out int cwdtEffect)) continue;
            int cap = GetCwdtMaxSupportedReqLevel(catalog, skills, sib, cwdtEffect);
            if (cap > 0 && (tightestCap is null || cap < tightestCap.Value))
                tightestCap = cap;
        }

        cwdtMaxReqLevel = tightestCap;
        return tightestCap is int maxReq && nextReq > maxReq;
    }

    public static int? ResolveEffectiveCap(
        ConvenienceConfig cfg,
        CharacterGemCapProfile? personal,
        string gemName,
        out bool fromPersonal)
    {
        fromPersonal = false;
        if (string.IsNullOrWhiteSpace(gemName)) return null;
        if (personal?.Caps is { Count: > 0 } pCaps && pCaps.TryGetValue(gemName, out int pVal))
        {
            fromPersonal = true;
            return pVal > 0 ? pVal : null;
        }
        if (cfg.AutoLevelDefaultCaps is { Count: > 0 } sCaps && sCaps.TryGetValue(gemName, out int sVal) && sVal > 0)
            return sVal;
        return null;
    }

    public bool IsCharacterPaused(Player player)
    {
        string key = CharacterKey(player);
        lock (_capsLock)
            return _profiles.TryGetValue(key, out var p) && p.Paused;
    }

    CharacterGemCapProfile? SnapshotProfile(Player player)
    {
        string key = CharacterKey(player);
        lock (_capsLock)
        {
            if (!_profiles.TryGetValue(key, out var p)) return null;
            return new CharacterGemCapProfile
            {
                Paused = p.Paused,
                Caps = new Dictionary<string, int>(p.Caps, StringComparer.OrdinalIgnoreCase),
            };
        }
    }

    public List<SocketedGemInfo> ListSocketedGems(Player player)
    {
        var result = new List<SocketedGemInfo>();
        var items = Game.ItemsOf(player);
        var catalog = Game.ItemsFor(player);
        var skills = Game.SkillsFor(player);
        var cfg = _state.Current.EffectiveConvenience;
        var personal = SnapshotProfile(player);

        int idx = 1;
        for (int r = 0; r < GemScanRows.Length; r++)
        {
            byte row = GemScanRows[r];
            var rowItems = items.Items(row);
            for (int i = 0; i < rowItems.Count; i++)
            {
                var invItem = rowItems[i];
                var sockets = invItem.Item.Sockets;
                if (sockets is null || sockets.Count == 0) continue;
                for (int s = 0; s < sockets.Count; s++)
                {
                    if (sockets[s].Gem is not { } gem) continue;
                    string name = catalog.GemName(gem);
                    if (string.IsNullOrWhiteSpace(name))
                        name = catalog.ByHash(gem.TypeHash)?.Name ?? "Unknown Gem";
                    int level = catalog.GemLevel(gem);
                    bool locked = (gem.GemFlags & 4) != 0;
                    int? cap = ResolveEffectiveCap(cfg, personal, name, out bool fromPersonal);
                    int? cwdtReq = null;
                    bool cwdtBlocked = cfg.AutoLevelProtectCwdtLinks
                        && (IsBlockedByLinkedCwdt(invItem.Item, s, gem, catalog, skills, out cwdtReq)
                            || IsProtectedCwdtSelf(gem, catalog, skills, cfg.AutoLevelProtectCwdtLinks, fromPersonal));
                    int? cwdtInfo = cfg.AutoLevelProtectCwdtLinks ? cwdtReq : null;
                    result.Add(new SocketedGemInfo(
                        idx++, row, invItem.Id, invItem.Item, s, gem, name, level,
                        locked, cap, fromPersonal, cwdtBlocked, cwdtInfo));
                }
            }
        }
        return result;
    }

    public string ExecuteAutoLevelCommand(Player player, string[] args)
    {
        string action = args.Length > 0 ? args[0].Trim().ToLowerInvariant() : "status";
        return action switch
        {
            "off" or "pause" or "stop" => SetCharacterPaused(player, true),
            "on" or "resume" or "start" => SetCharacterPaused(player, false),
            _ => BuildPauseStatusReply(player),
        };
    }

    string BuildPauseStatusReply(Player player)
    {
        bool serverOn = _state.Current.EffectiveConvenience.AutoLevelGems;
        bool paused = IsCharacterPaused(player);
        return InGameText.L(
            $"[balance-studio] Автоповышение камней: сервер={(serverOn ? "ВКЛ" : "ВЫКЛ")}, персонаж={(paused ? "ПАУЗА" : "АКТИВНО")}. Команды: /bs_autolevel on|off, /bs_gemcap list",
            $"[balance-studio] Auto-level gems: server={(serverOn ? "ON" : "OFF")}, character={(paused ? "PAUSED" : "ACTIVE")}. Commands: /bs_autolevel on|off, /bs_gemcap list");
    }

    string SetCharacterPaused(Player player, bool paused)
    {
        string key = CharacterKey(player);
        bool saved;
        lock (_capsLock)
        {
            bool existed = _profiles.TryGetValue(key, out var prof);
            if (!existed)
            {
                if (!paused)
                    return InGameText.L(
                        "[balance-studio] Автоповышение для персонажа уже активно.",
                        "[balance-studio] Auto-level is already active for this character.");
            }
            var backup = existed ? CloneProfile(prof!) : null;
            if (!existed)
            {
                prof = new CharacterGemCapProfile();
                _profiles[key] = prof;
            }
            prof!.Paused = paused;
            if (!prof.Paused && prof.Caps.Count == 0) _profiles.Remove(key);
            saved = SaveCapsLocked();
            if (!saved)
            {
                if (backup is not null) _profiles[key] = backup;
                else _profiles.Remove(key);
            }
            else
            {
                Interlocked.Increment(ref _capsVersion);
            }
        }
        if (!saved)
            return BuildSaveErrorReply();
        MarkDirty(player, invalidateCache: true);
        return paused
            ? InGameText.L(
                "[balance-studio] Автоповышение камней поставлено на паузу для этого персонажа (/bs_gemcap resume — возобновить).",
                "[balance-studio] Gem auto-leveling paused for this character (/bs_gemcap resume to resume).")
            : InGameText.L(
                "[balance-studio] Автоповышение камней возобновлено для этого персонажа.",
                "[balance-studio] Gem auto-leveling resumed for this character.");
    }

    static CharacterGemCapProfile CloneProfile(CharacterGemCapProfile source) => new()
    {
        Paused = source.Paused,
        Caps = new Dictionary<string, int>(source.Caps, StringComparer.OrdinalIgnoreCase),
    };

    static string BuildSaveErrorReply() => InGameText.L(
        "[balance-studio] Ошибка: не удалось сохранить настройки лимитов камней на диск.",
        "[balance-studio] Error: failed to save gem cap settings to disk.");

    public string ExecuteGemCapCommand(Player player, string[] args)
    {
        if (args.Length == 0 || (args.Length == 1 && args[0].Equals("list", StringComparison.OrdinalIgnoreCase)))
            return BuildGemListReply(player);

        string first = args[0].Trim().ToLowerInvariant();
        if (args.Length == 1)
        {
            if (first is "pause" or "off") return SetCharacterPaused(player, true);
            if (first is "resume" or "on") return SetCharacterPaused(player, false);
            if (first is "reset" or "clearall") return ClearAllCharacterCaps(player);
            return BuildUsageReply();
        }

        string actionToken = args[^1].Trim().Trim('"', '\'').ToLowerInvariant();
        string queryRaw = string.Join(' ', args.Take(args.Length - 1)).Trim().Trim('"', '\'');
        if (string.IsNullOrWhiteSpace(queryRaw))
            return BuildUsageReply();

        int? parsedLevel = null;
        bool isStop = actionToken is "stop" or "lock";
        bool isOff = actionToken is "off" or "unlock" or "clear";
        if (!isStop && !isOff)
        {
            if (!int.TryParse(actionToken, out int lvl)
                || lvl < ConvenienceConfig.MinGemCapLevel
                || lvl > ConvenienceConfig.MaxGemCapLevel)
            {
                return BuildUsageReply();
            }
            parsedLevel = lvl;
        }

        var socketed = ListSocketedGems(player);
        var (resolvedName, resolvedLevel, ambiguous) = ResolveGemTarget(queryRaw, socketed);
        if (ambiguous is { Count: > 1 })
        {
            var sb = new StringBuilder();
            sb.Append(InGameText.L(
                $"[balance-studio] Найдено несколько камней по «{queryRaw}» — уточните имя или #индекс:",
                $"[balance-studio] Multiple gems match \"{queryRaw}\" — specify name or #index:"));
            for (int i = 0; i < ambiguous.Count; i++)
                sb.Append($" #{ambiguous[i].Index} {ambiguous[i].Name} (Lv.{ambiguous[i].Level})");
            return sb.ToString();
        }

        if (resolvedName is null)
        {
            return InGameText.L(
                $"[balance-studio] Камень «{queryRaw}» не найден. Используйте /bs_gemcap list чтобы увидеть #индексы.",
                $"[balance-studio] Gem \"{queryRaw}\" not found. Use /bs_gemcap list to see #indices.");
        }

        if (isStop)
        {
            if (resolvedLevel is null)
                return InGameText.L(
                    $"[balance-studio] Камень «{resolvedName}» сейчас не вставлен — укажите явный макс. уровень (например: /bs_gemcap \"{resolvedName}\" 5).",
                    $"[balance-studio] Gem \"{resolvedName}\" is not socketed — specify an explicit max level (e.g. /bs_gemcap \"{resolvedName}\" 5).");
            int stopLevel = Math.Clamp(resolvedLevel.Value, ConvenienceConfig.MinGemCapLevel, ConvenienceConfig.MaxGemCapLevel);
            if (!TrySetPersonalCap(player, resolvedName, stopLevel))
                return BuildSaveErrorReply();
            return InGameText.L(
                $"[balance-studio] {resolvedName}: зафиксирован на текущем уровне {stopLevel} (автоповышение остановлено).",
                $"[balance-studio] {resolvedName}: locked at current level {stopLevel} (auto-level stopped).");
        }

        if (isOff)
        {
            if (!TryClearPersonalCap(player, resolvedName))
                return BuildSaveErrorReply();
            return InGameText.L(
                $"[balance-studio] {resolvedName}: ограничение уровня снято.",
                $"[balance-studio] {resolvedName}: level cap removed.");
        }

        int capLevel = parsedLevel!.Value;
        if (!TrySetPersonalCap(player, resolvedName, capLevel))
            return BuildSaveErrorReply();
        bool ru = InGameText.IsRu;
        string curInfo = resolvedLevel is int cl ? InGameText.L(ru, $" (сейчас Lv.{cl})", $" (now Lv.{cl})") : "";
        return InGameText.L(ru,
            $"[balance-studio] {resolvedName}: макс. уровень установлен на {capLevel}{curInfo}.",
            $"[balance-studio] {resolvedName}: max level set to {capLevel}{curInfo}.");
    }

    string ClearAllCharacterCaps(Player player)
    {
        string key = CharacterKey(player);
        bool saved;
        lock (_capsLock)
        {
            var backup = _profiles.TryGetValue(key, out var existing) ? CloneProfile(existing) : null;
            _profiles.Remove(key);
            saved = SaveCapsLocked();
            if (!saved)
            {
                if (backup is not null) _profiles[key] = backup;
            }
            else
            {
                Interlocked.Increment(ref _capsVersion);
            }
        }
        if (!saved)
            return BuildSaveErrorReply();
        MarkDirty(player, invalidateCache: true);
        return InGameText.L(
            "[balance-studio] Все личные лимиты камней и пауза сброшены для этого персонажа.",
            "[balance-studio] All personal gem caps and pause cleared for this character.");
    }

    public void SetPersonalCap(Player player, string gemName, int maxLevel) =>
        TrySetPersonalCap(player, gemName, maxLevel);

    public bool TrySetPersonalCap(Player player, string gemName, int maxLevel)
    {
        string key = CharacterKey(player);
        int clamped = Math.Clamp(maxLevel, ConvenienceConfig.MinGemCapLevel, ConvenienceConfig.MaxGemCapLevel);
        bool saved;
        lock (_capsLock)
        {
            var backup = _profiles.TryGetValue(key, out var existing) ? CloneProfile(existing) : null;
            if (!_profiles.TryGetValue(key, out var prof))
                _profiles[key] = prof = new CharacterGemCapProfile();
            prof.Caps[gemName.Trim()] = clamped;
            saved = SaveCapsLocked();
            if (!saved)
            {
                if (backup is not null) _profiles[key] = backup;
                else _profiles.Remove(key);
            }
            else
            {
                Interlocked.Increment(ref _capsVersion);
            }
        }
        if (saved) MarkDirty(player, invalidateCache: true);
        return saved;
    }

    public void ClearPersonalCap(Player player, string gemName) =>
        TryClearPersonalCap(player, gemName);

    public bool TryClearPersonalCap(Player player, string gemName)
    {
        string key = CharacterKey(player);
        bool hasServerCap = _state.Current.EffectiveConvenience.AutoLevelDefaultCaps.ContainsKey(gemName.Trim());
        bool saved;
        lock (_capsLock)
        {
            var backup = _profiles.TryGetValue(key, out var existing) ? CloneProfile(existing) : null;
            if (hasServerCap)
            {
                if (!_profiles.TryGetValue(key, out var prof))
                    _profiles[key] = prof = new CharacterGemCapProfile();
                // Explicit 0 overrides server default cap for this character.
                prof.Caps[gemName.Trim()] = 0;
            }
            else if (_profiles.TryGetValue(key, out var prof))
            {
                prof.Caps.Remove(gemName.Trim());
                if (!prof.Paused && prof.Caps.Count == 0) _profiles.Remove(key);
            }
            saved = SaveCapsLocked();
            if (!saved)
            {
                if (backup is not null) _profiles[key] = backup;
                else _profiles.Remove(key);
            }
            else
            {
                Interlocked.Increment(ref _capsVersion);
            }
        }
        if (saved) MarkDirty(player, invalidateCache: true);
        return saved;
    }

    (string? Name, int? CurrentLevel, List<SocketedGemInfo>? Ambiguous) ResolveGemTarget(
        string queryRaw,
        List<SocketedGemInfo> socketed)
    {
        string q = queryRaw.Trim();
        string indexStr = q.StartsWith('#') ? q[1..] : q;
        if (int.TryParse(indexStr, out int index) && index >= 1 && index <= socketed.Count)
        {
            var g = socketed[index - 1];
            return (g.Name, g.Level, null);
        }

        string expanded = GemAliases.TryGetValue(q, out var alias) ? alias : q;

        // 1) Exact match among socketed gems
        var exact = socketed.Where(g => g.Name.Equals(expanded, StringComparison.OrdinalIgnoreCase)).ToList();
        if (exact.Count > 0)
            return (exact[0].Name, exact[0].Level, null);

        // 2) Prefix match among socketed gems (deduplicated by gem name)
        var prefix = socketed
            .Where(g => g.Name.StartsWith(expanded, StringComparison.OrdinalIgnoreCase))
            .GroupBy(g => g.Name, StringComparer.OrdinalIgnoreCase)
            .Select(grp => grp.First())
            .ToList();
        if (prefix.Count == 1)
            return (prefix[0].Name, prefix[0].Level, null);
        if (prefix.Count > 1)
            return (null, null, prefix);

        // 3) Substring match among socketed gems
        var sub = socketed
            .Where(g => g.Name.Contains(expanded, StringComparison.OrdinalIgnoreCase))
            .GroupBy(g => g.Name, StringComparer.OrdinalIgnoreCase)
            .Select(grp => grp.First())
            .ToList();
        if (sub.Count == 1)
            return (sub[0].Name, sub[0].Level, null);
        if (sub.Count > 1)
            return (null, null, sub);

        // 4) Pre-set cap by gem catalog name before the gem is socketed
        if (_gemCatalog is not null)
        {
            var catMatches = _gemCatalog.Search(expanded)
                .Select(g => g.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (catMatches.Count == 1)
                return (catMatches[0], null, null);
            var exactCat = catMatches.FirstOrDefault(n => n.Equals(expanded, StringComparison.OrdinalIgnoreCase));
            if (exactCat is not null)
                return (exactCat, null, null);
        }

        if (GemAliases.ContainsKey(q))
            return (expanded + (expanded.Contains("Support", StringComparison.OrdinalIgnoreCase) ? "" : " Support"), null, null);

        return (null, null, null);
    }

    string BuildGemListReply(Player player)
    {
        bool ru = InGameText.IsRu;
        var cfg = _state.Current.EffectiveConvenience;
        var personal = SnapshotProfile(player);
        var gems = ListSocketedGems(player);
        var sb = new StringBuilder();
        sb.Append(InGameText.L(ru,
            $"[balance-studio] Автоповышение={(cfg.AutoLevelGems ? "ВКЛ" : "ВЫКЛ")}",
            $"[balance-studio] Auto-level={(cfg.AutoLevelGems ? "ON" : "OFF")}"));
        if (personal?.Paused == true) sb.Append(InGameText.L(ru, " [ПАУЗА]", " [PAUSED]"));
        if (cfg.AutoLevelDelaySeconds > 0) sb.Append($" [delay {cfg.AutoLevelDelaySeconds}s]");
        if (cfg.AutoLevelProtectCwdtLinks) sb.Append(" [CWDT-guard]");
        if (gems.Count == 0)
        {
            sb.Append(InGameText.L(ru, " | Сокетированных камней нет.", " | No socketed gems."));
        }
        else
        {
            sb.Append(" | ");
            for (int i = 0; i < gems.Count; i++)
            {
                if (i > 0) sb.Append("; ");
                var g = gems[i];
                sb.Append($"#{g.Index} {g.Name} Lv.{g.Level}");
                if (g.ManuallyLocked) sb.Append(" [RMB-lock]");
                if (g.EffectiveCap is int cap)
                    sb.Append(g.CapFromPersonal ? $" [cap:{cap}]" : $" [srv-cap:{cap}]");
                if (g.BlockedByCwdt && g.CwdtMaxReqLevel is int req)
                    sb.Append($" [CWDT<=req{req}]");
                else if (g.BlockedByCwdt)
                    sb.Append(" [CWDT-guard]");
            }
        }
        sb.Append(" | /bs_gemcap <name|#> <max|stop|off> | pause | resume");
        return sb.ToString();
    }

    static string BuildUsageReply() => InGameText.L(
        "[balance-studio] Использование: /bs_gemcap list | /bs_gemcap <name|#> <1-30|stop|off> | /bs_gemcap pause|resume|reset (напр. /bs_gemcap cwdt 5, /bs_gemcap 3 stop)",
        "[balance-studio] Usage: /bs_gemcap list | /bs_gemcap <name|#> <1-30|stop|off> | /bs_gemcap pause|resume|reset (e.g. /bs_gemcap cwdt 5, /bs_gemcap 3 stop)");

    void LoadCapsFromDisk()
    {
        if (!File.Exists(_capsFilePath)) return;
        try
        {
            string raw = File.ReadAllText(_capsFilePath);
            if (string.IsNullOrWhiteSpace(raw)) return;
            var model = JsonSerializer.Deserialize<CapsDiskModel>(raw, CapsJsonOptions);
            if (model?.Characters is null) return;
            lock (_capsLock)
            {
                _profiles.Clear();
                foreach (var (charKey, prof) in model.Characters)
                {
                    if (string.IsNullOrWhiteSpace(charKey) || prof is null) continue;
                    var cleanCaps = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    if (prof.Caps is not null)
                    {
                        foreach (var (gem, cap) in prof.Caps)
                        {
                            if (string.IsNullOrWhiteSpace(gem)) continue;
                            if (cap == 0 || (cap >= ConvenienceConfig.MinGemCapLevel && cap <= ConvenienceConfig.MaxGemCapLevel))
                                cleanCaps[gem.Trim()] = cap;
                        }
                    }
                    if (prof.Paused || cleanCaps.Count > 0)
                        _profiles[charKey] = new CharacterGemCapProfile { Paused = prof.Paused, Caps = cleanCaps };
                }
            }
        }
        catch (Exception ex)
        {
            _log($"[qol] failed to load {_capsFilePath}: {ex.Message}");
        }
    }

    bool SaveCapsLocked()
    {
        try
        {
            var model = new CapsDiskModel
            {
                Characters = new Dictionary<string, CharacterGemCapProfile>(_profiles, StringComparer.OrdinalIgnoreCase),
            };
            BalanceJsonFile.Write(_capsFilePath, model, CapsJsonOptions, _log);
            return true;
        }
        catch (Exception ex)
        {
            _log($"[qol] failed to save {_capsFilePath}: {ex.Message}");
            return false;
        }
    }

    void OnKill(KillContext kill)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems) return;
        MarkDirty(kill.Player, invalidateCache: false);
    }

    void OnExperience(ExperienceGain gain)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems) return;
        MarkDirty(gain.Player, invalidateCache: false);
    }

    Task OnPlayerEntered(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems)
            return Task.CompletedTask;
        MarkDirty(player, invalidateCache: true);
        return Task.CompletedTask;
    }

    Task OnPlayerLevelUp(Player player, int _)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems)
            return Task.CompletedTask;
        MarkDirty(player, invalidateCache: true);
        return Task.CompletedTask;
    }

    Task OnLevelUp(Player player, int _, int __)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems)
            return Task.CompletedTask;
        MarkDirty(player, invalidateCache: true);
        return Task.CompletedTask;
    }

    Task OnInventoryChanged(Player player, byte _)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems)
            return Task.CompletedTask;
        MarkDirty(player, invalidateCache: true);
        return Task.CompletedTask;
    }

    Task OnAreaTick(Player player, double _)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems)
            return Task.CompletedTask;
        return TickAsync(player, Game.AreaTime(player));
    }

    Task OnPlayerLeaving(Player player, string _)
    {
        _states.Remove(player);
        return Task.CompletedTask;
    }

    Task OnCharacterAtRest(Player player)
    {
        _states.Remove(player);
        return Task.CompletedTask;
    }

    public void MarkDirty(Player player, bool invalidateCache = false)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems || player.Closed)
            return;
        var st = _states.GetOrCreateValue(player);
        if (invalidateCache)
        {
            Interlocked.Increment(ref st.StateVersion);
            st.SkipUntilStateChanges = false;
        }
        st.Dirty = true;
    }

    public void MarkAllOnlineDirty()
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems) return;
        foreach (var player in StashAdminService.GetOnlinePlayers())
            MarkDirty(player, invalidateCache: true);
    }

    public Task TickAsync(Player player, double nowSeconds)
    {
        var cfg = _state.Current.EffectiveConvenience;
        if (Volatile.Read(ref _disposed) != 0 || !cfg.AutoLevelGems)
            return Task.CompletedTask;
        if (player.Closed || player.LeavingArea || player.Paused || player.Character is null)
            return Task.CompletedTask;
        if (!_states.TryGetValue(player, out var st) || !st.Dirty || Volatile.Read(ref st.InFlight) != 0)
            return Task.CompletedTask;

        int areaHash = player.Layout?.Hash ?? 0;
        if (st.LastAreaHash != areaHash || nowSeconds < st.LastCheckTime)
        {
            st.LastAreaHash = areaHash;
            st.LastCheckTime = double.NegativeInfinity;
            st.ReadySince?.Clear();
        }
        if (nowSeconds - st.LastCheckTime < CheckIntervalSeconds)
            return Task.CompletedTask;
        st.LastCheckTime = nowSeconds;

        var items = Game.ItemsOf(player);
        int level = player.Pools.Level;
        int stateVer = Volatile.Read(ref st.StateVersion);
        long mutations = items.Mutations;
        long changes = items.Changes;
        int passivesCount = player.Character.Passives.Count;
        long sources = SourceRevisionClock.Value;
        long cfgVer = _state.Version;
        long capsVer = Volatile.Read(ref _capsVersion);
        var attributes = (player.Pools.Strength, player.Pools.Dexterity, player.Pools.Intelligence,
            player.Pools.IgnoreAttributeRequirements);
        if (st.SkipUntilStateChanges
            && sources == st.LastBlockedSources
            && cfgVer == st.LastBlockedConfigVersion
            && capsVer == st.LastBlockedCapsVersion
            && st.LastAttributes == attributes
            && level == st.LastBlockedLevel
            && stateVer == st.LastBlockedStateVersion
            && mutations == st.LastBlockedMutations
            && changes == st.LastBlockedChanges
            && passivesCount == st.LastBlockedPassivesCount)
        {
            st.Dirty = false;
            return Task.CompletedTask;
        }

        var plan = EvaluateReadyGems(player, items, cfg, st, nowSeconds);
        if (plan.Eligible is null || plan.Eligible.Count == 0)
        {
            if (plan.WaitingDelay)
            {
                // Keep Dirty = true so subsequent area ticks check delay expiration.
                st.SkipUntilStateChanges = false;
                return Task.CompletedTask;
            }
            st.LastBlockedSources = sources;
            st.LastBlockedConfigVersion = cfgVer;
            st.LastBlockedCapsVersion = capsVer;
            st.LastAttributes = attributes;
            st.LastBlockedLevel = level;
            st.LastBlockedStateVersion = stateVer;
            st.LastBlockedMutations = mutations;
            st.LastBlockedChanges = changes;
            st.LastBlockedPassivesCount = passivesCount;
            st.SkipUntilStateChanges = true;
            st.Dirty = false;
            return Task.CompletedTask;
        }

        if (Interlocked.CompareExchange(ref st.InFlight, 1, 0) != 0)
            return Task.CompletedTask;

        st.Dirty = plan.WaitingDelay;
        st.SkipUntilStateChanges = false;
        return ExecuteLevelUpAsync(player, st, plan.Eligible, useBatchAll: !plan.AnyBlockedByRule && !plan.WaitingDelay);
    }

    readonly record struct EvaluationPlan(
        List<InstanceItems.SocketGem>? Eligible,
        bool AnyBlockedByRule,
        bool WaitingDelay);

    EvaluationPlan EvaluateReadyGems(
        Player player,
        PlayerInventories items,
        ConvenienceConfig cfg,
        AutoGemState st,
        double nowSeconds)
    {
        Interlocked.Increment(ref _scanCount);

        var personal = SnapshotProfile(player);
        if (personal?.Paused == true)
        {
            st.ReadySince?.Clear();
            return new(null, true, false);
        }

        var catalog = Game.ItemsFor(player);
        var skills = Game.SkillsFor(player);
        int delaySec = cfg.AutoLevelDelaySeconds;
        bool protectCwdt = cfg.AutoLevelProtectCwdtLinks;

        List<InstanceItems.SocketGem>? eligible = null;
        HashSet<ReadyGemKey>? activeDelayKeys = delaySec > 0 ? [] : null;
        bool blockedByRule = false;
        bool waitingDelay = false;

        for (int r = 0; r < GemScanRows.Length; r++)
        {
            byte row = GemScanRows[r];
            var rowItems = items.Items(row);
            for (int i = 0; i < rowItems.Count; i++)
            {
                var invItem = rowItems[i];
                var sockets = invItem.Item.Sockets;
                if (sockets is null || sockets.Count == 0) continue;
                for (int s = 0; s < sockets.Count; s++)
                {
                    if (sockets[s].Gem is not { } gem) continue;
                    if ((gem.GemFlags & 4) != 0) continue;
                    if (!Game.GemLevelUpReady(player, gem)) continue;
                    if (Game.NextGemLevel(player, gem, out _) is null) continue;

                    string name = catalog.GemName(gem);
                    int curLevel = catalog.GemLevel(gem);

                    int? cap = ResolveEffectiveCap(cfg, personal, name, out bool fromPersonal);
                    if (cap is int maxLevel && curLevel >= maxLevel)
                    {
                        blockedByRule = true;
                        continue;
                    }

                    if (protectCwdt && (IsBlockedByLinkedCwdt(invItem.Item, s, gem, catalog, skills, out _)
                        || IsProtectedCwdtSelf(gem, catalog, skills, protectCwdt, fromPersonal)))
                    {
                        blockedByRule = true;
                        continue;
                    }

                    if (delaySec > 0)
                    {
                        var key = new ReadyGemKey(invItem.Id, s, gem.TypeHash, curLevel);
                        activeDelayKeys!.Add(key);
                        st.ReadySince ??= [];
                        if (!st.ReadySince.TryGetValue(key, out double firstReady))
                        {
                            st.ReadySince[key] = nowSeconds;
                            waitingDelay = true;
                            continue;
                        }
                        if (nowSeconds - firstReady < delaySec)
                        {
                            waitingDelay = true;
                            continue;
                        }
                        st.ReadySince.Remove(key);
                    }

                    (eligible ??= []).Add(new InstanceItems.SocketGem(
                        PlayerInventories.InventoryId(row), invItem.Id, (uint)s));
                }
            }
        }

        if (st.ReadySince is { Count: > 0 })
        {
            if (activeDelayKeys is null || activeDelayKeys.Count == 0)
            {
                st.ReadySince.Clear();
            }
            else
            {
                foreach (var key in st.ReadySince.Keys.Where(k => !activeDelayKeys.Contains(k)).ToArray())
                    st.ReadySince.Remove(key);
            }
        }

        return new(eligible, blockedByRule, waitingDelay);
    }

    bool IsSocketGemStillAllowed(
        Player player,
        PlayerInventories items,
        ItemCatalog catalog,
        SkillCatalog skills,
        ConvenienceConfig cfg,
        CharacterGemCapProfile? personal,
        InstanceItems.SocketGem target)
    {
        for (int r = 0; r < GemScanRows.Length; r++)
        {
            byte row = GemScanRows[r];
            if (PlayerInventories.InventoryId(row) != target.InventoryId) continue;
            var rowItems = items.Items(row);
            for (int i = 0; i < rowItems.Count; i++)
            {
                var invItem = rowItems[i];
                if (invItem.Id != target.ItemId) continue;
                int s = (int)target.Socket;
                if (invItem.Item.Sockets is null || s < 0 || s >= invItem.Item.Sockets.Count) return false;
                if (invItem.Item.Sockets[s].Gem is not { } gem) return false;
                if ((gem.GemFlags & 4) != 0) return false;
                if (!Game.GemLevelUpReady(player, gem)) return false;
                if (Game.NextGemLevel(player, gem, out _) is null) return false;

                string name = catalog.GemName(gem);
                int curLevel = catalog.GemLevel(gem);
                int? cap = ResolveEffectiveCap(cfg, personal, name, out bool fromPersonal);
                if (cap is int maxLevel && curLevel >= maxLevel) return false;
                if (cfg.AutoLevelProtectCwdtLinks && (IsBlockedByLinkedCwdt(invItem.Item, s, gem, catalog, skills, out _)
                    || IsProtectedCwdtSelf(gem, catalog, skills, cfg.AutoLevelProtectCwdtLinks, fromPersonal)))
                    return false;
                return true;
            }
            return false;
        }
        return false;
    }

    bool HasAnyRuleBlockedReadyGem(
        Player player,
        PlayerInventories items,
        ItemCatalog catalog,
        SkillCatalog skills,
        ConvenienceConfig cfg,
        CharacterGemCapProfile? personal)
    {
        for (int r = 0; r < GemScanRows.Length; r++)
        {
            var rowItems = items.Items(GemScanRows[r]);
            for (int i = 0; i < rowItems.Count; i++)
            {
                var invItem = rowItems[i];
                var sockets = invItem.Item.Sockets;
                if (sockets is null || sockets.Count == 0) continue;
                for (int s = 0; s < sockets.Count; s++)
                {
                    if (sockets[s].Gem is not { } gem) continue;
                    if ((gem.GemFlags & 4) != 0) continue;
                    if (!Game.GemLevelUpReady(player, gem)) continue;
                    if (Game.NextGemLevel(player, gem, out _) is null) continue;
                    string name = catalog.GemName(gem);
                    int curLevel = catalog.GemLevel(gem);
                    int? cap = ResolveEffectiveCap(cfg, personal, name, out bool fromPersonal);
                    if (cap is int maxLevel && curLevel >= maxLevel) return true;
                    if (cfg.AutoLevelProtectCwdtLinks && (IsBlockedByLinkedCwdt(invItem.Item, s, gem, catalog, skills, out _)
                        || IsProtectedCwdtSelf(gem, catalog, skills, cfg.AutoLevelProtectCwdtLinks, fromPersonal)))
                        return true;
                }
            }
        }
        return false;
    }

    async Task ExecuteLevelUpAsync(
        Player player,
        AutoGemState st,
        List<InstanceItems.SocketGem> targets,
        bool useBatchAll)
    {
        try
        {
            if (Volatile.Read(ref _disposed) != 0
                || player.Closed
                || player.LeavingArea
                || !_state.Current.EffectiveConvenience.AutoLevelGems)
                return;

            Interlocked.Increment(ref _levelUpAttempts);
            async Task RunWork()
            {
                if (Volatile.Read(ref _disposed) != 0 || player.Closed || player.LeavingArea) return;
                var freshCfg = _state.Current.EffectiveConvenience;
                if (!freshCfg.AutoLevelGems) return;
                var freshPersonal = SnapshotProfile(player);
                if (freshPersonal?.Paused == true) return;

                var freshItems = Game.ItemsOf(player);
                var freshCatalog = Game.ItemsFor(player);
                var freshSkills = Game.SkillsFor(player);

                // Re-verify caps and CWDT protection on the area frame right before leveling.
                bool safeBatchAll = useBatchAll
                    && freshCfg.AutoLevelDelaySeconds == 0
                    && !HasAnyRuleBlockedReadyGem(player, freshItems, freshCatalog, freshSkills, freshCfg, freshPersonal);

                if (safeBatchAll)
                {
                    await Game.LevelUpAllGems(player);
                }
                else
                {
                    for (int i = 0; i < targets.Count; i++)
                    {
                        if (Volatile.Read(ref _disposed) != 0 || player.Closed || player.LeavingArea) break;
                        var recheckCfg = _state.Current.EffectiveConvenience;
                        if (!recheckCfg.AutoLevelGems) break;
                        var recheckPersonal = SnapshotProfile(player);
                        if (recheckPersonal?.Paused == true) break;
                        if (!IsSocketGemStillAllowed(player, freshItems, freshCatalog, freshSkills, recheckCfg, recheckPersonal, targets[i]))
                            continue;
                        await Game.LevelUpGem(player, targets[i]);
                    }
                }
            }

            if (SynchronizationContext.Current is AreaFrames.FrameContext || !player.Frames.Running)
                await RunWork();
            else
                await player.Frames.Run(RunWork);
        }
        catch (Exception ex)
        {
            if (!player.Closed && !player.LeavingArea)
                _log($"[qol] auto_level_gems failed: {ex.Message}");
        }
        finally
        {
            Volatile.Write(ref st.InFlight, 0);
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        if (_tick != null)
        {
            _state.ConvenienceChanged -= _tick.Sync;
            _tick.Dispose();
        }
        foreach (var sub in _subs)
        {
            try { sub.Dispose(); } catch { }
        }
        _subs.Clear();
        _states = new();
    }
}
