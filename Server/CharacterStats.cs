using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace BalanceStudio;

internal sealed class StudioCharacterStats
{
    public string Name { get; set; } = "";
    public long Sessions { get; set; }
    public long Seconds { get; set; }
    public List<long> RecentSessions { get; set; } = [];
    public bool Online { get; set; }
    public long Deaths { get; set; }
    public long Streak { get; set; }
    public long BestStreak { get; set; }
    public long Kills { get; set; }
    public Dictionary<string,long> KillTypes { get; set; } = [];
    public Dictionary<string,long> DeathAreas { get; set; } = [];
    public Dictionary<string,long> DeathKinds { get; set; } = [];
    public Dictionary<string,long> Maps { get; set; } = [];
    public Dictionary<string,long> Currency { get; set; } = [];
    public Dictionary<string,long> Crafts { get; set; } = [];
    public Dictionary<string,long> Uniques { get; set; } = [];
    public string Rarest { get; set; } = "";
    public double RarestWeight { get; set; }
    public int MaxMapTier { get; set; }
    public int MaxDelveDepth { get; set; }

    internal StudioCharacterStats Copy()
    {
        var copy = (StudioCharacterStats)MemberwiseClone();
        copy.RecentSessions = [.. RecentSessions];
        copy.KillTypes = new(KillTypes);
        copy.DeathAreas = new(DeathAreas);
        copy.DeathKinds = new(DeathKinds);
        copy.Maps = new(Maps);
        copy.Currency = new(Currency);
        copy.Crafts = new(Crafts);
        copy.Uniques = new(Uniques);
        return copy;
    }

    public static void Add(Dictionary<string,long> counts, string key, long amount = 1)
    {
        if (amount > 0 && !string.IsNullOrWhiteSpace(key))
            counts[key] = counts.GetValueOrDefault(key) + amount;
    }

    public void Kill(string kind)
    {
        Kills++;
        BestStreak = Math.Max(BestStreak, ++Streak);
        Add(KillTypes, kind);
    }

    public void Die(string area, string kind)
    {
        Deaths++;
        Streak = 0;
        if (PlayerTelemetryService.IsValidAreaKey(area))
            Add(DeathAreas, area.Trim());
        Add(DeathKinds, PlayerTelemetryService.NormalizeDeathKindKey(kind));
    }

    public void Drop(string name, double weight)
    {
        // Studio bands use stock weights, independent of active drop multipliers.
        Add(Uniques, weight switch { <= 0 => "?", <= 0.003 => "T0", <= 0.02 => "T1",
            <= 0.08 => "T2", _ => "T3+" });
        if (weight > 0 && (RarestWeight == 0 || weight < RarestWeight))
            (Rarest, RarestWeight) = (name, weight);
    }
}

public sealed partial class PlayerTelemetryService
{
    internal static readonly string StatsPath = Path.Combine("data", "mods", "balance-studio-character-stats.json");
    readonly Dictionary<string, StudioCharacterStats> _stats = new(StringComparer.OrdinalIgnoreCase);
    readonly object _saveLock = new();
    readonly LootCatalogBridge? _loot;
    bool _statsDirty;
    bool _statsLoadFailed;

    static string Key(string account, string name) => account + "\n" + name;

    StudioCharacterStats StatsLocked(string account, string name)
    {
        var key = Key(account, name);
        if (!_stats.TryGetValue(key, out var stats))
            _stats[key] = stats = new() { Name = name };
        _statsDirty = true;
        return stats;
    }

    internal (string Account, string Name)[] Characters()
    {
        lock (_dataLock)
            return _stats.Select(pair => (pair.Key.Split('\n')[0], pair.Value.Name))
                .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    internal StudioCharacterStats? Snapshot(string account, string name)
    {
        lock (_dataLock)
        {
            var key = Key(account, name);
            if (!_stats.TryGetValue(key, out var stats)) return null;
            if (_activeSessions.TryGetValue(key, out var session)) AdvanceLocked(session, DateTimeOffset.UtcNow);
            return stats.Copy();
        }
    }

    void LoadStats()
    {
        if (!File.Exists(StatsPath)) return;
        try
        {
            var records = JsonSerializer.Deserialize<Dictionary<string,StudioCharacterStats>>(File.ReadAllText(StatsPath), JsonOptions)
                ?? throw new InvalidDataException("Missing statistics");
            foreach (var (key, value) in records)
            {
                if (value is not { Name.Length: > 0, RecentSessions: not null, KillTypes: not null,
                    DeathAreas: not null, DeathKinds: not null, Maps: not null, Currency: not null,
                    Crafts: not null, Uniques: not null }) throw new InvalidDataException("Invalid statistics");
                _statsDirty |= value.Online;
                value.Online = false;
                _stats.Add(key, value);
            }
        }
        catch (Exception e)
        {
            _stats.Clear();
            _statsLoadFailed = true;
            _log($"[stats] Cannot load {StatsPath}, preserving file: {e.Message}");
        }
    }

    void SaveStats()
    {
        if (_statsLoadFailed) return;
        try
        {
            Dictionary<string, StudioCharacterStats> snapshot;
            lock (_dataLock)
            {
                if (!_statsDirty) return;
                snapshot = _stats.ToDictionary(x => x.Key, x => x.Value.Copy());
                _statsDirty = false;
            }
            string json = JsonSerializer.Serialize(snapshot, JsonOptions);
            Directory.CreateDirectory(Path.GetDirectoryName(StatsPath)!);
            File.WriteAllText(StatsPath + ".tmp", json);
            File.Move(StatsPath + ".tmp", StatsPath, true);
        }
        catch (Exception e)
        {
            lock (_dataLock) _statsDirty = true;
            _log($"[stats] Save failed: {e.Message}");
        }
    }

    internal void Session(string account, string name, DateTimeOffset now, bool entering)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        lock (_dataLock)
        {
            string key = Key(account, name);
            if (entering)
            {
                if (_activeSessions.ContainsKey(key)) return;
                var stats = StatsLocked(account, name);
                stats.Sessions++;
                stats.Online = true;
                stats.RecentSessions.Insert(0, 0);
                if (stats.RecentSessions.Count > 10) stats.RecentSessions.RemoveAt(10);
                _activeSessions[key] = new()
                {
                    Account = account,
                    Name = name,
                    SessionStartUtc = now,
                    LastFlushUtc = now,
                    BaselinePlayedSeconds = TryReadCorePlayedSeconds(name),
                };
            }
            else if (_activeSessions.Remove(key, out var session))
            {
                AdvanceLocked(session, now);
                StatsLocked(account, name).Online = false;
            }
        }
    }

    internal static long ParsePlayedSeconds(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0;
        return double.TryParse(raw.Trim(), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out double sec)
            && double.IsFinite(sec) && sec > 0
            ? (long)sec
            : 0;
    }

    internal static long TryReadCorePlayedSeconds(string charName)
    {
        if (string.IsNullOrWhiteSpace(charName) || !Saves.IsOpen) return 0;
        try { return ParsePlayedSeconds(CharacterSaves.ModuleData(charName, "commands.played-seconds")); }
        catch { return 0; }
    }

    internal long GetEffectivePlayedSeconds(string account, string name, long dbPlayedSeconds, bool isOnline)
    {
        long best = Math.Max(0, dbPlayedSeconds);
        if (string.IsNullOrWhiteSpace(name)) return best;
        lock (_dataLock)
        {
            string key = Key(account, name);
            if (isOnline && _activeSessions.TryGetValue(key, out var session))
            {
                long liveSec = session.BaselinePlayedSeconds
                    + (long)Math.Max(0, (DateTimeOffset.UtcNow - session.SessionStartUtc).TotalSeconds);
                if (liveSec > best) best = liveSec;
            }
            if (best == 0 && _stats.TryGetValue(key, out var stats) && stats.Seconds > 0)
                best = stats.Seconds;
        }
        return best;
    }

    internal static bool IsValidAreaKey(string? area)
    {
        if (string.IsNullOrWhiteSpace(area)) return false;
        string trimmed = area.Trim();
        return trimmed != "0" && trimmed != "-" && !trimmed.Equals("null", StringComparison.OrdinalIgnoreCase);
    }

    internal static string NormalizeDeathKindKey(string? kind)
    {
        if (string.IsNullOrWhiteSpace(kind)) return "hit";
        string k = kind.Trim();
        return k switch
        {
            "0" => "hit",
            "1" => "degen",
            _ => k.ToLowerInvariant(),
        };
    }

    internal static Dictionary<string, long> NormalizeDeathKinds(Dictionary<string, long> raw)
    {
        var result = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var (k, v) in raw)
        {
            if (v <= 0) continue;
            string nk = NormalizeDeathKindKey(k);
            result[nk] = result.GetValueOrDefault(nk) + v;
        }
        return result;
    }

    internal Dictionary<string, long> SanitizeDeathAreas(Dictionary<string, long> raw)
    {
        var result = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var (k, v) in raw)
        {
            if (v <= 0 || !IsValidAreaKey(k)) continue;
            string resolved = ResolveWorldAreaName(k.Trim());
            if (!IsValidAreaKey(resolved)) continue;
            result[resolved] = result.GetValueOrDefault(resolved) + v;
        }
        return result;
    }

    void AdvanceLocked(SessionTrack session, DateTimeOffset now)
    {
        long elapsed = (long)(now - session.LastFlushUtc).TotalSeconds;
        if (elapsed <= 0) return;
        session.LastFlushUtc = session.LastFlushUtc.AddSeconds(elapsed);
        GetOrCreateLocked(session.Account).PlaytimeSeconds += elapsed;
        _dirty = true;
        var stats = StatsLocked(session.Account, session.Name);
        stats.Seconds += elapsed;
        stats.RecentSessions[0] += elapsed;
    }

    internal void Pickup(string account, string name, string currency, long count)
    {
        lock (_dataLock) StudioCharacterStats.Add(StatsLocked(account, name).Currency, currency, count);
    }

    internal void KillForCharacter(string account, string name, string kind)
    {
        lock (_dataLock) StatsLocked(account, name).Kill(kind);
    }

    internal void DieForCharacter(string account, string name, string area, string kind)
    {
        lock (_dataLock) StatsLocked(account, name).Die(area, kind);
    }

    // Observe intent without taking over the game's pickup handler. Confirm both removal and inventory gain.
    sealed record Pending(uint Id, WorldItemObject Ground, string Name, long Before, long Started);
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<Player, Pending> _pending = new();
    readonly HookGuard _pickupGuard;

    bool RemovePending(Player player, Pending expected)
    {
        lock (_pending)
            return _pending.TryGetValue(player, out var current) && ReferenceEquals(current, expected) && _pending.Remove(player);
    }

    static long CountStack(Player player, Item item)
    {
        var inventory = Game.ItemsOf(player);
        long Count(byte row) => inventory.Items(row).Where(i => i.Item.TypeHash == item.TypeHash)
            .Sum(i => Math.Max(1L, i.Item.StackSize));
        return Count(PlayerInventories.MainInventory) +
            (Game.ExpandedInventoryGranted(player) ? Count(PlayerInventories.ExpandedInventory) : 0);
    }

    static string? CurrencyName(Item item)
    {
        var type = Program.Items?.ByHash(item.TypeHash);
        return type?.Id.StartsWith("Metadata/Items/Currency/", StringComparison.Ordinal) == true ? type.Name : null;
    }

    void ObservePickup(Player player, uint id, WorldItemObject ground)
    {
        if (ground.PlayerDropped || !player.EarnsProgress || CurrencyName(ground.Item) is not string name) return;
        ConfirmPickup(player);
        var pending = new Pending(id, ground, name, CountStack(player, ground.Item), Environment.TickCount64);
        lock (_pending) _pending.AddOrUpdate(player, pending);
    }

    Task ConfirmPickup(Player player)
    {
        try { return ConfirmPickupCore(player); }
        catch (Exception ex) { _pickupGuard.Report(ex); return Task.CompletedTask; }
    }

    Task ConfirmPickupCore(Player player)
    {
        if (!_pending.TryGetValue(player, out var p)) return Task.CompletedTask;
        bool expired = Environment.TickCount64 - p.Started > 10000;
        if (!expired && ReferenceEquals(player.Instance.Ground.Get(p.Id), p.Ground)) return Task.CompletedTask;
        if (RemovePending(player, p) && !expired)
        {
            var gain = CountStack(player, p.Ground.Item) - p.Before;
            if (gain > 0) Pickup(AccountOf(player), Program.PlayerOf(player).Character, p.Name,
                Math.Min(gain, Math.Max(1L, p.Ground.Item.StackSize)));
        }
        return Task.CompletedTask;
    }

    internal static long Taken(long stack, long remaining) => Math.Max(0, Math.Max(1, stack) - remaining);

    internal void PetPickup(Player player, WorldItemObject ground, long amount)
    {
        if (amount <= 0 || !player.EarnsProgress || CurrencyName(ground.Item) is not string name) return;
        if (_pending.TryGetValue(player, out var p) && ReferenceEquals(p.Ground, ground))
            RemovePending(player, p);
        Pickup(AccountOf(player), Program.PlayerOf(player).Character, name, amount);
    }
}
