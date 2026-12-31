using System.Data.Common;
using System.Globalization;
using System.Reflection;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record StashTabTypeInfo(
    byte Type,
    string Code,
    string EngineName,
    string LabelRu,
    string LabelEn,
    string DefaultPrefix,
    byte DefaultR,
    byte DefaultG,
    byte DefaultB,
    byte Width,
    byte Height,
    bool IsPremium,
    bool HasHiddenChildren);

public sealed record StashColorPreset(string NameRu, string NameEn, string Hex, byte R, byte G, byte B);

public sealed record StashGrantRequest
{
    public string Account { get; init; } = "";
    public string? StashKey { get; init; }
    public string? League { get; init; }
    public string? Type { get; init; }
    public byte? TypeId { get; init; }
    public int Count { get; init; } = 1;
    public string? Name { get; init; }
    public string? ColorHex { get; init; }
}

/// <summary>
/// Admin service for inspecting account stashes and granting stash tabs (online live-sync + offline SQLite).
/// All database reads go through the Gateway's own SaveDatabase lock (no direct SQLite contention).
/// </summary>
public sealed class StashAdminService
{
    public const int MaxGrantCount = 20;

    static readonly string[] InternalStashPrefixes = ["guild:", "guild-hideout:", "trade:", "league:"];

    static readonly Dictionary<byte, (string Code, string LabelRu, string LabelEn, string Prefix, byte R, byte G, byte B, int Order)> TypeMeta = new()
    {
        [0]  = ("normal",     "Обычная (12×12)",       "Normal (12×12)",       "Tab",        0x7c, 0x54, 0x36, 1),
        [1]  = ("premium",    "Премиум (12×12)",       "Premium (12×12)",      "Premium",    0x2c, 0x6e, 0xc8, 2),
        [7]  = ("quad",       "Quad (24×24)",          "Quad (24×24)",         "Quad",       0x8a, 0x2b, 0xe2, 3),
        [3]  = ("currency",   "Валютная",              "Currency",             "Currency",   0xd2, 0xb4, 0x28, 4),
        [8]  = ("essence",    "Сущности",              "Essence",              "Essence",    0x3c, 0xb4, 0x50, 5),
        [9]  = ("fragment",   "Фрагменты",             "Fragment",             "Fragment",   0xa0, 0x3c, 0x3c, 6),
        [5]  = ("map",        "Карты",                 "Map",                  "Map",        0x50, 0x82, 0xb4, 7),
        [6]  = ("divination", "Гадальные карты",       "Divination",           "Divination", 0x3c, 0x78, 0xc8, 8),
        [4]  = ("unique",     "Уникальные предметы",   "Unique",               "Unique",     0xaf, 0x60, 0x25, 9),
        [17] = ("flask",      "Флаконы",               "Flask",                "Flask",      0xb4, 0x28, 0x28, 10),
        [18] = ("gem",        "Камни умений",          "Gem",                  "Gem",        0x28, 0xa0, 0x78, 11),
        [12] = ("delve",      "Спуск (Delve)",         "Delve",                "Delve",      0x8c, 0x64, 0x3c, 12),
        [13] = ("blight",     "Скверна (Blight)",      "Blight",               "Blight",     0x5a, 0xa0, 0x3c, 13),
        [15] = ("delirium",   "Делириум (Delirium)",   "Delirium",             "Delirium",   0x78, 0x78, 0x78, 14),
        [14] = ("ultimatum",  "Ультиматум (Ultimatum)","Ultimatum",            "Ultimatum",  0xb4, 0x8c, 0x3c, 15),
        [22] = ("breach",     "Разлом (Breach)",       "Breach",               "Breach",     0x8c, 0x3c, 0xb4, 16),
        [2]  = ("trade",      "Торговая (Merchant)",   "Merchant (Trade)",     "Merchant",   0xc8, 0x8c, 0x1e, 17),
    };

    static readonly Dictionary<string, byte> TypeAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["norm"] = 0, ["normal"] = 0, ["normalstash"] = 0,
        ["prem"] = 1, ["premium"] = 1, ["premiumstash"] = 1,
        ["trade"] = 2, ["merchant"] = 2, ["tradestash"] = 2,
        ["curr"] = 3, ["currency"] = 3, ["currencystash"] = 3,
        ["uniq"] = 4, ["unique"] = 4, ["uniquestash"] = 4,
        ["map"] = 5, ["maps"] = 5, ["mapstash"] = 5,
        ["div"] = 6, ["divination"] = 6, ["divcard"] = 6, ["divinationcardstash"] = 6,
        ["quad"] = 7, ["quadstash"] = 7,
        ["ess"] = 8, ["essence"] = 8, ["essencestash"] = 8,
        ["frag"] = 9, ["fragment"] = 9, ["fragments"] = 9, ["fragmentstash"] = 9,
        ["delve"] = 12, ["delvestash"] = 12,
        ["blight"] = 13, ["blightstash"] = 13,
        ["ult"] = 14, ["ultimatum"] = 14, ["ultimatumstash"] = 14,
        ["deli"] = 15, ["delirium"] = 15, ["deliriumstash"] = 15,
        ["flask"] = 17, ["flasks"] = 17, ["flaskstash"] = 17,
        ["gem"] = 18, ["gems"] = 18, ["gemstash"] = 18,
        ["breach"] = 22, ["breachstash"] = 22,
    };

    public static readonly IReadOnlyList<StashColorPreset> ColorPresets =
    [
        new("Бронза",      "Bronze",   "#7c5436", 0x7c, 0x54, 0x36),
        new("Сапфир",      "Sapphire", "#2c6ec8", 0x2c, 0x6e, 0xc8),
        new("Золото",      "Gold",     "#d2b428", 0xd2, 0xb4, 0x28),
        new("Янтарь",      "Amber",    "#c88c1e", 0xc8, 0x8c, 0x1e),
        new("Аметист",     "Amethyst", "#8a2be2", 0x8a, 0x2b, 0xe2),
        new("Изумруд",     "Emerald",  "#3cb450", 0x3c, 0xb4, 0x50),
        new("Рубин",       "Ruby",     "#b42828", 0xb4, 0x28, 0x28),
        new("Сталь",       "Steel",    "#5082b4", 0x50, 0x82, 0xb4),
        new("Нефрит",      "Jade",     "#28a078", 0x28, 0xa0, 0x78),
        new("Уник",        "Unique",   "#af6025", 0xaf, 0x60, 0x25),
        new("Туман",       "Mist",     "#787878", 0x78, 0x78, 0x78),
        new("Пурпур",      "Crimson",  "#c83c8c", 0xc8, 0x3c, 0x8c),
    ];

    readonly AccessControl _access;
    readonly Action<string> _log;
    readonly IReadOnlyList<StashTabTypeInfo> _tabTypes;
    readonly Dictionary<byte, StashTabTypeInfo> _tabTypesById;

    public StashAdminService(AccessControl access, Action<string> log)
    {
        _access = access;
        _log = log;

        var list = new List<(int Order, StashTabTypeInfo Info)>();
        foreach (var (typeId, spec) in AccountStash.Types)
        {
            if (TypeMeta.TryGetValue(typeId, out var m))
            {
                list.Add((m.Order, new StashTabTypeInfo(
                    typeId, m.Code, spec.Name, m.LabelRu, m.LabelEn, m.Prefix,
                    m.R, m.G, m.B, spec.Width, spec.Height,
                    IsPremium: typeId is not (0 or StashRules.Folder),
                    HasHiddenChildren: typeId is StashRules.Map or StashRules.Unique or StashRules.Breach)));
            }
            else
            {
                string shortName = spec.Name.EndsWith("Stash", StringComparison.OrdinalIgnoreCase)
                    ? spec.Name[..^5]
                    : spec.Name;
                list.Add((100 + typeId, new StashTabTypeInfo(
                    typeId, shortName.ToLowerInvariant(), spec.Name, shortName, shortName, shortName,
                    0x7c, 0x54, 0x36, spec.Width, spec.Height,
                    IsPremium: typeId is not (0 or StashRules.Folder),
                    HasHiddenChildren: typeId is StashRules.Map or StashRules.Unique or StashRules.Breach)));
            }
        }

        _tabTypes = [.. list.OrderBy(x => x.Order).ThenBy(x => x.Info.Type).Select(x => x.Info)];
        _tabTypesById = _tabTypes.ToDictionary(t => t.Type);
    }

    public IReadOnlyList<StashTabTypeInfo> TabTypes => _tabTypes;

    public bool TryResolveTabType(string? raw, byte? typeId, out StashTabTypeInfo info)
    {
        if (typeId is byte b && _tabTypesById.TryGetValue(b, out info!))
            return true;

        if (!string.IsNullOrWhiteSpace(raw))
        {
            string s = raw.Trim();
            if (byte.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out byte parsed)
                && _tabTypesById.TryGetValue(parsed, out info!))
                return true;

            if (TypeAliases.TryGetValue(s, out byte aliased) && _tabTypesById.TryGetValue(aliased, out info!))
                return true;

            foreach (var t in _tabTypes)
            {
                if (t.Code.Equals(s, StringComparison.OrdinalIgnoreCase)
                    || t.EngineName.Equals(s, StringComparison.OrdinalIgnoreCase)
                    || t.DefaultPrefix.Equals(s, StringComparison.OrdinalIgnoreCase))
                {
                    info = t;
                    return true;
                }
            }
        }

        info = null!;
        return false;
    }

    // ---- Online player & database discovery ---------------------------------------------------

    public static List<Player> GetOnlinePlayers()
    {
        var result = new List<Player>();
        var seen = new HashSet<uint>();
        try
        {
            foreach (var instance in Program.Instances.Snapshot())
            {
                foreach (var player in instance.Presence.InGamePlayers())
                {
                    if (player.Closed || player.LeavingArea) continue;
                    if (seen.Add(player.Id))
                        result.Add(player);
                }
            }
        }
        catch { }
        return result;
    }

    static bool IsInternalStashKey(string key)
    {
        for (int i = 0; i < InternalStashPrefixes.Length; i++)
        {
            if (key.StartsWith(InternalStashPrefixes[i], StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>Splits a personal stash key ("Account" or "Account (League)") into account and league.</summary>
    static (string Account, string League) ParsePersonalStashKey(string stashKey)
    {
        if (stashKey.EndsWith(')'))
        {
            int idx = stashKey.LastIndexOf(" (", StringComparison.Ordinal);
            if (idx > 0 && idx + 2 < stashKey.Length - 1)
            {
                string acc = stashKey[..idx];
                string league = stashKey[(idx + 2)..^1];
                if (acc.Length > 0 && league.Length > 0)
                    return (acc, league);
            }
        }
        return (stashKey, LeagueCatalog.Standard);
    }

    /// <summary>
    /// Runs a read-only SQL query on the Gateway's open SaveDatabase under its own reentrant lock,
    /// using System.Data.Common.DbCommand via reflection so script mods compile without referencing
    /// GameServer.Storage or Microsoft.Data.Sqlite directly.
    /// </summary>
    internal static void QuerySavesDb(string sql, (string Name, object Value)[] parameters, Action<DbDataReader> onRow)
    {
        if (!Saves.IsOpen) return;
        object? db = typeof(Saves).GetProperty("Db", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
        if (db is null) return;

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

    internal static object? StashSource => Saves.IsOpen
        ? typeof(Saves).GetProperty("Db", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) : null;

    internal static IEnumerable<InspectEngine.Target> PersonalTargets()
    {
        foreach (var key in ReadAllPersonalStashKeys())
        {
            var (account, league) = ParsePersonalStashKey(key);
            if (account.Length > 0 && !IsInternalStashKey(account) && AccountStash.Key(account, league) == key)
                yield return new(account, league, key);
        }
    }

    static List<string> ReadAllPersonalStashKeys()
    {
        var keys = new List<string>();
        if (!Saves.IsOpen) return keys;
        try
        {
            QuerySavesDb("SELECT account FROM stash_saves ORDER BY account COLLATE NOCASE", [], r =>
            {
                if (r.IsDBNull(0)) return;
                string key = r.GetString(0).Trim();
                if (key.Length == 0 || IsInternalStashKey(key)) return;
                keys.Add(key);
            });
        }
        catch { }
        return keys;
    }

    static Dictionary<int, int> ReadOfflineStashItemCounts(string stashKey)
    {
        var counts = new Dictionary<int, int>();
        if (!Saves.IsOpen) return counts;
        try
        {
            QuerySavesDb(
                "SELECT inventory, COUNT(*) FROM items " +
                "WHERE stash = (SELECT id FROM stash_saves WHERE account = $a) " +
                "AND role = 'placed' AND inventory IS NOT NULL GROUP BY inventory",
                [("$a", stashKey)],
                r =>
                {
                    if (!r.IsDBNull(0) && !r.IsDBNull(1))
                        counts[(int)r.GetInt64(0)] = (int)r.GetInt64(1);
                });
        }
        catch { }
        return counts;
    }

    static List<string> ReadKnownLeagues(IEnumerable<string> extraLeagues)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<string>();
        void Add(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            string clean = name.Trim();
            if (clean.Equals("Void", StringComparison.OrdinalIgnoreCase)) return;
            if (seen.Add(clean)) list.Add(clean);
        }

        Add(LeagueCatalog.Standard);
        try
        {
            foreach (var l in LeagueCatalog.Startup.Loaded)
                Add(l.Name);
        }
        catch { }

        foreach (string extra in extraLeagues) Add(extra);
        return list;
    }

    public static (string StashKey, string League) ResolveStashTarget(string account, string? stashKeyOrLeague)
    {
        string acc = account.Trim();
        if (string.IsNullOrWhiteSpace(stashKeyOrLeague))
            return (acc, LeagueCatalog.Standard);

        string raw = stashKeyOrLeague.Trim();
        if (raw.Equals(acc, StringComparison.OrdinalIgnoreCase)
            || raw.Equals(LeagueCatalog.Standard, StringComparison.OrdinalIgnoreCase))
            return (acc, LeagueCatalog.Standard);

        // Already formatted as "<Account> (<League>)"
        string prefix = acc + " (";
        if (raw.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && raw.EndsWith(')') && raw.Length > prefix.Length + 1)
        {
            string league = raw[prefix.Length..^1].Trim();
            if (league.Length > 0)
                return (AccountStash.Key(acc, league), league);
        }

        // Plain league name
        return (AccountStash.Key(acc, raw), raw);
    }

    // ---- API Payloads -------------------------------------------------------------------------

    public object GetMeta()
    {
        var (authAccounts, authDbFound, authDbNote) = _access.ReadAuthDbAccounts();
        var onlinePlayers = GetOnlinePlayers();
        var personalKeys = ReadAllPersonalStashKeys();

        // Map online players by account
        var onlineByAccount = new Dictionary<string, List<Player>>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in onlinePlayers)
        {
            string acc = p.Character.Account ?? Program.CharacterName(p);
            if (!onlineByAccount.TryGetValue(acc, out var list))
                onlineByAccount[acc] = list = [];
            list.Add(p);
        }

        // Map existing personal stash keys by account
        var stashesByAccount = new Dictionary<string, List<(string StashKey, string League)>>(StringComparer.OrdinalIgnoreCase);
        var discoveredLeagues = new List<string>();
        foreach (string key in personalKeys)
        {
            var (acc, league) = ParsePersonalStashKey(key);
            discoveredLeagues.Add(league);
            if (!stashesByAccount.TryGetValue(acc, out var list))
                stashesByAccount[acc] = list = [];
            if (!list.Any(x => x.StashKey.Equals(key, StringComparison.OrdinalIgnoreCase)))
                list.Add((key, league));
        }

        // Combine all known account names
        var accountSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var allAccounts = new List<string>();
        void AddAccount(string? a)
        {
            if (string.IsNullOrWhiteSpace(a)) return;
            string clean = a.Trim();
            if (accountSet.Add(clean)) allAccounts.Add(clean);
        }

        foreach (string a in authAccounts) AddAccount(a);
        foreach (string a in onlineByAccount.Keys) AddAccount(a);
        foreach (string a in stashesByAccount.Keys) AddAccount(a);

        // Sort online accounts first, then alphabetically
        var accountsPayload = allAccounts
            .OrderByDescending(a => onlineByAccount.ContainsKey(a))
            .ThenBy(a => a, StringComparer.OrdinalIgnoreCase)
            .Select(acc =>
            {
                onlineByAccount.TryGetValue(acc, out var liveList);
                var primaryOnline = liveList is { Count: > 0 } ? liveList[0] : null;
                string? onlineChar = primaryOnline is not null ? Program.CharacterName(primaryOnline) : null;
                string? onlineLeague = primaryOnline?.Character.League;
                if (string.IsNullOrWhiteSpace(onlineLeague) && primaryOnline is not null)
                    onlineLeague = LeagueCatalog.Standard;
                string? onlineStashKey = primaryOnline is not null ? AccountStash.Key(acc, onlineLeague) : null;
                if (onlineLeague is not null) discoveredLeagues.Add(onlineLeague);

                var stashes = new List<object>();
                var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (stashesByAccount.TryGetValue(acc, out var existing))
                {
                    foreach (var (sk, lg) in existing.OrderBy(x => !x.League.Equals(LeagueCatalog.Standard, StringComparison.OrdinalIgnoreCase)).ThenBy(x => x.League, StringComparer.OrdinalIgnoreCase))
                    {
                        if (!seenKeys.Add(sk)) continue;
                        stashes.Add(new
                        {
                            StashKey = sk,
                            League = lg,
                            Exists = true,
                            IsOnlineLeague = onlineStashKey is not null && sk.Equals(onlineStashKey, StringComparison.OrdinalIgnoreCase),
                        });
                    }
                }
                if (onlineStashKey is not null && seenKeys.Add(onlineStashKey))
                {
                    stashes.Insert(0, new
                    {
                        StashKey = onlineStashKey,
                        League = onlineLeague!,
                        Exists = Saves.IsOpen && Saves.LoadStash(onlineStashKey) is not null,
                        IsOnlineLeague = true,
                    });
                }

                return new
                {
                    Account = acc,
                    Online = primaryOnline is not null,
                    OnlineCharacter = onlineChar,
                    OnlineLeague = onlineLeague,
                    OnlineStashKey = onlineStashKey,
                    Stashes = stashes,
                };
            })
            .ToList();

        var knownLeagues = ReadKnownLeagues(discoveredLeagues);

        return new
        {
            SavesOpen = Saves.IsOpen,
            AuthDbFound = authDbFound,
            AuthDbNote = authDbNote,
            Accounts = accountsPayload,
            KnownLeagues = knownLeagues,
            TabTypes = _tabTypes,
            ColorPresets = ColorPresets,
            MaxGrantCount = MaxGrantCount,
        };
    }

    public object GetStashTabs(string account, string? stashKeyOrLeague)
    {
        if (string.IsNullOrWhiteSpace(account))
            return new { Ok = false, Error = "Account is required." };

        var (stashKey, league) = ResolveStashTarget(account, stashKeyOrLeague);
        var onlinePlayers = GetOnlinePlayers();
        var onlineSameAccount = onlinePlayers
            .Where(p => string.Equals(p.Character.Account ?? Program.CharacterName(p), account.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();
        var onlineSameStash = onlineSameAccount
            .Where(p => AccountStash.Key(p.Character.Account ?? Program.CharacterName(p), p.Character.League)
                .Equals(stashKey, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (!Saves.IsOpen)
        {
            return new
            {
                Ok = true,
                Account = account.Trim(),
                StashKey = stashKey,
                League = league,
                Exists = false,
                SavesOpen = false,
                Online = onlineSameStash.Count > 0,
                OnlineCharacter = onlineSameStash.FirstOrDefault() is { } op ? Program.CharacterName(op) : null,
                VisibleCount = 0,
                HiddenChildCount = 0,
                MapChildCount = 0,
                UniqueChildCount = 0,
                DeletedCount = 0,
                TotalRawCount = 0,
                Tabs = Array.Empty<object>(),
            };
        }

        var save = Saves.LoadStash(stashKey);
        if (save is null)
        {
            return new
            {
                Ok = true,
                Account = account.Trim(),
                StashKey = stashKey,
                League = league,
                Exists = false,
                SavesOpen = true,
                Online = onlineSameStash.Count > 0,
                OnlineCharacter = onlineSameStash.FirstOrDefault() is { } op ? Program.CharacterName(op) : null,
                VisibleCount = 0,
                HiddenChildCount = 0,
                MapChildCount = 0,
                UniqueChildCount = 0,
                DeletedCount = 0,
                TotalRawCount = 0,
                Tabs = Array.Empty<object>(),
            };
        }

        // Gather item counts safely: in-memory AccountStash if player is online in this stash, else single read-only SQL query
        Dictionary<int, int> itemCounts;
        if (onlineSameStash.Count > 0 && Program.Items is not null)
        {
            itemCounts = [];
            try
            {
                var liveStash = AccountStash.For(stashKey, Program.Items);
                int liveCount = liveStash.Count;
                for (int i = 0; i < liveCount; i++)
                    itemCounts[i] = liveStash.Inventory(i).Items.Count;
            }
            catch
            {
                itemCounts = ReadOfflineStashItemCounts(stashKey);
            }
        }
        else
        {
            itemCounts = ReadOfflineStashItemCounts(stashKey);
        }

        int hiddenChildCount = 0;
        int mapChildCount = 0;
        int uniqueChildCount = 0;
        int breachChildCount = 0;
        int deletedCount = 0;
        var childPagesByParent = new Dictionary<int, int>();
        var childItemsByParent = new Dictionary<int, int>();

        for (int i = 0; i < save.Tabs.Count; i++)
        {
            var tab = save.Tabs[i];
            if (tab.UniqueCategory != 0)
            {
                hiddenChildCount++;
                if (tab.Type == StashRules.Map) mapChildCount++;
                else if (tab.Type == StashRules.Unique) uniqueChildCount++;
                else if (tab.Type == StashRules.Breach) breachChildCount++;

                int parent = tab.Parent;
                childPagesByParent[parent] = childPagesByParent.GetValueOrDefault(parent) + 1;
                childItemsByParent[parent] = childItemsByParent.GetValueOrDefault(parent) + itemCounts.GetValueOrDefault(i);
            }
            else if (tab.Hidden)
            {
                deletedCount++;
            }
        }

        var visibleRows = new List<(int SortPos, int Index, AccountStash.SavedTab Tab)>();
        for (int i = 0; i < save.Tabs.Count; i++)
        {
            var tab = save.Tabs[i];
            if (tab.UniqueCategory != 0 || tab.Hidden) continue;
            visibleRows.Add((tab.Position ?? i, i, tab));
        }

        visibleRows.Sort((a, b) =>
        {
            int cmp = a.SortPos.CompareTo(b.SortPos);
            return cmp != 0 ? cmp : a.Index.CompareTo(b.Index);
        });

        var tabsOut = new List<object>(visibleRows.Count);
        for (int ord = 0; ord < visibleRows.Count; ord++)
        {
            var (_, idx, tab) = visibleRows[ord];
            _tabTypesById.TryGetValue(tab.Type, out var typeInfo);
            int directItems = itemCounts.GetValueOrDefault(idx);
            int childItems = childItemsByParent.GetValueOrDefault(idx);
            int childPages = childPagesByParent.GetValueOrDefault(idx);
            bool isFolder = tab.Type == StashRules.Folder;

            tabsOut.Add(new
            {
                Index = idx,
                Order = ord + 1,
                Name = tab.Name,
                Type = tab.Type,
                TypeCode = isFolder ? "folder" : (typeInfo?.Code ?? $"type_{tab.Type}"),
                TypeName = isFolder ? "Folder" : (typeInfo?.EngineName ?? $"Type {tab.Type}"),
                TypeLabelRu = isFolder ? "Папка" : (typeInfo?.LabelRu ?? $"Тип {tab.Type}"),
                TypeLabelEn = isFolder ? "Folder" : (typeInfo?.LabelEn ?? $"Type {tab.Type}"),
                ColorHex = $"#{tab.R:x2}{tab.G:x2}{tab.B:x2}",
                R = tab.R,
                G = tab.G,
                B = tab.B,
                ItemCount = directItems + childItems,
                DirectItemCount = directItems,
                ChildItemCount = childItems,
                ChildPageCount = childPages,
                IsPublic = tab.Public,
                IsFolder = isFolder,
            });
        }

        return new
        {
            Ok = true,
            Account = account.Trim(),
            StashKey = stashKey,
            League = league,
            Exists = true,
            SavesOpen = true,
            Online = onlineSameStash.Count > 0,
            OnlineCharacter = onlineSameStash.FirstOrDefault() is { } liveP ? Program.CharacterName(liveP) : null,
            VisibleCount = tabsOut.Count,
            HiddenChildCount = hiddenChildCount,
            MapChildCount = mapChildCount,
            UniqueChildCount = uniqueChildCount,
            BreachChildCount = breachChildCount,
            DeletedCount = deletedCount,
            TotalRawCount = save.Tabs.Count,
            Tabs = tabsOut,
        };
    }

    public async Task<object> GrantTabsAsync(StashGrantRequest req, string actorAccount, string actorSource)
    {
        if (string.IsNullOrWhiteSpace(req.Account))
            return new { Ok = false, Error = "Account name is required." };

        if (!TryResolveTabType(req.Type, req.TypeId, out var typeInfo))
            return new { Ok = false, Error = $"Unknown stash tab type: {req.Type ?? req.TypeId?.ToString() ?? "(empty)"}." };

        if (req.Count < 1 || req.Count > MaxGrantCount)
            return new { Ok = false, Error = $"Count must be between 1 and {MaxGrantCount}." };

        if (!Saves.IsOpen || Program.Items is null)
            return new { Ok = false, Error = "Save database or item catalog is not initialized." };

        string account = req.Account.Trim();
        string? keyOrLeague = !string.IsNullOrWhiteSpace(req.StashKey) ? req.StashKey : req.League;
        var (stashKey, league) = ResolveStashTarget(account, keyOrLeague);

        byte r = typeInfo.DefaultR, g = typeInfo.DefaultG, b = typeInfo.DefaultB;
        if (!string.IsNullOrWhiteSpace(req.ColorHex))
        {
            if (!TryParseHexColor(req.ColorHex, out byte cr, out byte cg, out byte cb))
                return new { Ok = false, Code = "stash_color", Error = "Invalid tab color." };
            r = cr;
            g = cg;
            b = cb;
        }

        string customName = (req.Name ?? "").Trim();
        if (customName.Length > 48) customName = customName[..48];
        string namePrefix = customName.Length > 0 ? customName : typeInfo.DefaultPrefix;

        bool existedBefore = Saves.LoadStash(stashKey) is not null;
        AccountStash stash;
        var addedTabs = new List<(int Index, string Name)>();
        bool uniqueNeedsReloadNote = false;

        try
        {
            stash = AccountStash.For(stashKey, Program.Items);

            // Capture existing names before adding so single custom-named premium tabs can drop the " 1" suffix if unique
            HashSet<string>? existingNames = null;
            if (req.Count == 1 && customName.Length > 0 && typeInfo.IsPremium)
            {
                existingNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                int beforeCount = stash.Count;
                for (int i = 0; i < beforeCount; i++)
                    existingNames.Add(stash.NameOf(i));
            }

            var addedIndices = Saves.Atomically(() =>
            {
                var created = stash.AddTabs(typeInfo.Type, req.Count, namePrefix, r, g, b);

                if (req.Count == 1 && customName.Length > 0 && typeInfo.IsPremium && created.Count == 1
                    && existingNames is not null && !existingNames.Contains(customName))
                {
                    stash.Rename(created[0], customName);
                }

                if (typeInfo.Type == StashRules.Map)
                    stash.EnsureMapChildren();
                if (typeInfo.Type == StashRules.Breach)
                    stash.EnsureBreachChildren();
                return created;
            });

            foreach (int idx in addedIndices)
                addedTabs.Add((idx, stash.NameOf(idx)));

            if (typeInfo.Type == StashRules.Unique && addedIndices.Count > 0 && stash.UniqueChildren(addedIndices[0]).Count == 0)
                uniqueNeedsReloadNote = true;
        }
        catch (Exception ex)
        {
            _log($"stash grant failed for {account} ({league}): {ex.Message}");
            return new { Ok = false, Error = ex.Message };
        }

        // Sync to online player(s) in real time + chat notification
        var onlinePlayers = GetOnlinePlayers();
        var sameAccountOnline = onlinePlayers
            .Where(p => string.Equals(p.Character.Account ?? Program.CharacterName(p), account, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var sameStashOnline = sameAccountOnline
            .Where(p => AccountStash.Key(p.Character.Account ?? Program.CharacterName(p), p.Character.League)
                .Equals(stashKey, StringComparison.OrdinalIgnoreCase))
            .ToList();

        bool liveSynced = false;
        string? syncedChar = null;
        string namesJoined = string.Join(", ", addedTabs.Select(x => x.Name));

        foreach (var player in sameStashOnline)
        {
            try
            {
                await Game.SendTabListAgain(player, InstanceStash.Personal).ConfigureAwait(false);
                liveSynced = true;
                syncedChar ??= Program.CharacterName(player);
            }
            catch (Exception ex)
            {
                _log($"live stash tab sync failed for {account} ({Program.CharacterName(player)}): {ex.Message}");
            }

            try
            {
                await Program.PlayerOf(player).Tell(InGameText.L(
                    $"[balance-studio] Администратор выдал вам {req.Count}× «{typeInfo.LabelRu}» ({namesJoined}) в тайник ({league}).",
                    $"[balance-studio] Admin granted you {req.Count}× {typeInfo.LabelEn} stash tab(s) ({namesJoined}) in {league}.")).ConfigureAwait(false);
            }
            catch { }
        }

        // If the player is online on another league, still notify them in chat
        if (!liveSynced && sameAccountOnline.Count > 0)
        {
            syncedChar = Program.CharacterName(sameAccountOnline[0]);
            foreach (var player in sameAccountOnline)
            {
                try
                {
                    await Program.PlayerOf(player).Tell(InGameText.L(
                        $"[balance-studio] Администратор выдал вам {req.Count}× «{typeInfo.LabelRu}» ({namesJoined}) в лигу {league}.",
                        $"[balance-studio] Admin granted you {req.Count}× {typeInfo.LabelEn} stash tab(s) ({namesJoined}) in {league}.")).ConfigureAwait(false);
                }
                catch { }
            }
        }

        string deliveryStatus = liveSynced
            ? "online_synced"
            : sameAccountOnline.Count > 0
                ? "online_other_league"
                : "offline_saved";

        _access.RecordLogRaw(
            actorAccount,
            actorSource,
            $"stash:grant {account} ({league}) +{req.Count} {typeInfo.Code}",
            "admin",
            deliveryStatus);

        _log($"granted {req.Count}x {typeInfo.EngineName} ({namesJoined}) to {account} [{stashKey}] ({deliveryStatus})");

        return new
        {
            Ok = true,
            Account = account,
            StashKey = stashKey,
            League = league,
            ExistedBefore = existedBefore,
            Type = typeInfo.Type,
            TypeCode = typeInfo.Code,
            TypeLabelRu = typeInfo.LabelRu,
            TypeLabelEn = typeInfo.LabelEn,
            AddedCount = addedTabs.Count,
            AddedTabs = addedTabs.Select(t => new { t.Index, t.Name }).ToList(),
            DeliveryStatus = deliveryStatus,
            OnlineCharacter = syncedChar,
            UniqueChildrenNote = uniqueNeedsReloadNote,
            Stash = GetStashTabs(account, stashKey),
        };
    }

    static bool TryParseHexColor(string hex, out byte r, out byte g, out byte b)
    {
        r = g = b = 0;
        string s = hex.Trim().TrimStart('#');
        if (s.Length != 6) return false;
        return byte.TryParse(s.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out r)
            && byte.TryParse(s.AsSpan(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out g)
            && byte.TryParse(s.AsSpan(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b);
    }
}
