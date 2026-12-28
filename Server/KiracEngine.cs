using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using GameServer.Core;

namespace BalanceStudio;

/// <summary>
/// V14-38 Map device rules runtime engine.
/// Owns two independent resources (both removed on disable and Dispose):
/// 1) <see cref="GameEvents.MapOpening"/> subscription for free enhancement and mod guards;
/// 2) <see cref="GameData.AddFxModifiers"/> delta overlay for <c>map_monsters_have_onslaught</c> (baseline 20%).
/// </summary>
public sealed class KiracEngine : IDisposable
{
    internal const string OnslaughtStatName = "map_monsters_have_onslaught";
    internal static readonly string[] OnslaughtTargets =
    [
        "attack_speed_+%",
        "base_cast_speed_+%",
        "base_movement_velocity_+%",
    ];

    static readonly object AppliedMarker = new();

    readonly Action<string> _log;
    readonly Func<MapDevice?> _mapDeviceProvider;
    readonly object _gate = new();
    readonly ConditionalWeakTable<MapOpening, object> _appliedOpenings = new();

    KiracConfig? _activeConfig;
    IDisposable? _openingSub;
    IDisposable? _onslaughtOverlay;
    int _appliedOnslaughtDelta;
    int _checkedOnslaughtRev = -1;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    string _ownerId = "balance-studio";
    long _activationGen;
    int _disposed;

    public KiracEngine(Action<string> log, Func<MapDevice?>? mapDeviceProvider = null)
    {
        _log = log;
        _mapDeviceProvider = mapDeviceProvider ?? (static () => Game.MapDevices);
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;
    public bool IsActive => Volatile.Read(ref _activeConfig) is not null;
    public bool HasOpeningSubscription => Volatile.Read(ref _openingSub) is not null;
    public bool HasOnslaughtOverlay => Volatile.Read(ref _onslaughtOverlay) is not null;
    public int AppliedOnslaughtDelta => Volatile.Read(ref _appliedOnslaughtDelta);

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(KiracEngine));
        _ownerId = v14Engine.OwnerId;
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachKirac(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = KiracConfig.SectionSlug,
        ParentTab = "leagues",
        PresetScope = "leagues",
        TargetKey = "v1438",
        TitleRu = "Правила устройства карт",
        TitleEn = "Map device rules",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Kirac",
        DefaultConfig = static () => KiracConfig.DefaultJsonElement,
        Validate = KiracConfig.Validate,
        IsActive = static el => KiracConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildKiracMetaFromContext(ctx, snap, this),
        DescribeChange = static el => KiracConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => KiracConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    /// <summary>
    /// Verifies that the three base <c>map_monsters_have_onslaught</c> rows in the active game data match
    /// the expected unconditional flat 20% entries for attack, cast, and movement speed.
    /// </summary>
    internal static IEnumerable<(string Stat, string TargetStat, double Scale)> ReadFxAreaMonsterStats(bool merged)
    {
        object? raw = merged
            ? typeof(GameData).GetMethod("FxAreaMonsterStatsFor")?.Invoke(null, [null])
            : typeof(GameData).GetProperty("Current")?.GetValue(null)?.GetType().GetProperty("FxAreaMonsterStats")?.GetValue(typeof(GameData).GetProperty("Current")!.GetValue(null));
        if (raw is not IEnumerable seq) yield break;
        foreach (object? item in seq)
        {
            if (item is null) continue;
            var t = item.GetType();
            string stat = t.GetProperty("Stat")?.GetValue(item) as string ?? "";
            string target = t.GetProperty("TargetStat")?.GetValue(item) as string ?? "";
            double scale = t.GetProperty("Scale")?.GetValue(item) is double d ? d : double.NaN;
            yield return (stat, target, scale);
        }
    }

    static IDisposable AddOnslaughtFxOverlay(string ownerId, int delta)
    {
        var gameDataType = typeof(GameData);
        var addMethod = gameDataType.GetMethod("AddFxModifiers", [typeof(string), typeof(IReadOnlyList<>).MakeGenericType(
            AppDomain.CurrentDomain.GetAssemblies()
                .Select(static a => a.GetType("GameServer.Storage.GameDataStore+FxModifierEntry", throwOnError: false))
                .First(static t => t is not null)!), typeof(bool)]);
        if (addMethod is null)
            throw new InvalidOperationException("GameData.AddFxModifiers is unavailable.");

        var entryType = addMethod.GetParameters()[1].ParameterType.GetGenericArguments()[0];
        var ctor = entryType.GetConstructors()[0];
        var list = Array.CreateInstance(entryType, OnslaughtTargets.Length);
        for (int i = 0; i < OnslaughtTargets.Length; i++)
        {
            object?[] args =
            [
                OnslaughtStatName,
                i,
                OnslaughtTargets[i],
                "flat",
                (double)delta,
                "[]",
                "enemies_area",
                null,
                null,
            ];
            list.SetValue(ctor.Invoke(args), i);
        }
        return addMethod.Invoke(null, [ownerId, list, false]) as IDisposable
            ?? throw new InvalidOperationException("GameData.AddFxModifiers returned null handle.");
    }

    public bool IsOnslaughtBaselineValid(out string? reason, int? expectedExistingDelta = null)
    {
        reason = null;
        var baseRows = ReadFxAreaMonsterStats(merged: false)
            .Where(static r => string.Equals(r.Stat, OnslaughtStatName, StringComparison.Ordinal))
            .ToList();
        if (baseRows.Count != 3)
        {
            reason = "Monster Onslaught baseline rows are unavailable.";
            return false;
        }
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in baseRows)
        {
            if (!OnslaughtTargets.Contains(row.TargetStat, StringComparer.Ordinal))
            {
                reason = "Unexpected Monster Onslaught target row.";
                return false;
            }
            if (!seen.Add(row.TargetStat))
            {
                reason = "Duplicate Monster Onslaught target row.";
                return false;
            }
            if (!double.IsFinite(row.Scale) || Math.Abs(row.Scale - KiracConfig.OnslaughtBase) > 1e-6)
            {
                reason = "Monster Onslaught baseline differs from 20%.";
                return false;
            }
        }

        // Verify raw fx_modifiers properties when store is open (flat, no conditions, no per, enabled).
        object? store = typeof(GameData).GetProperty("Store")?.GetValue(null);
        if (store is not null)
        {
            try
            {
                var loadRows = store.GetType().GetMethod("LoadRows", [typeof(string), typeof(string)]);
                if (loadRows?.Invoke(store, ["fx_modifiers", "stat, ord"]) is IEnumerable<IReadOnlyDictionary<string, object?>> rawSeq)
                {
                    var rawRows = rawSeq
                        .Where(static r => string.Equals(Convert.ToString(r.GetValueOrDefault("stat")), OnslaughtStatName, StringComparison.Ordinal))
                        .ToList();
                    if (rawRows.Count != 3)
                    {
                        reason = "Monster Onslaught source definition count changed.";
                        return false;
                    }
                    foreach (var r in rawRows)
                    {
                        string target = Convert.ToString(r.GetValueOrDefault("target")) ?? "";
                        string how = Convert.ToString(r.GetValueOrDefault("how")) ?? "";
                        string cond = Convert.ToString(r.GetValueOrDefault("conditions")) ?? "[]";
                        object? per = r.GetValueOrDefault("per");
                        long enabled = r.GetValueOrDefault("enabled") is null ? 0 : Convert.ToInt64(r.GetValueOrDefault("enabled"));
                        double scale = r.GetValueOrDefault("scale") is null ? double.NaN : Convert.ToDouble(r.GetValueOrDefault("scale"));
                        if (enabled != 1 || target != "enemies_area" || how != "flat"
                            || (cond.Length > 0 && cond.Trim() != "[]")
                            || (per is not null && !string.IsNullOrWhiteSpace(Convert.ToString(per)))
                            || !double.IsFinite(scale) || Math.Abs(scale - KiracConfig.OnslaughtBase) > 1e-6)
                        {
                            reason = "Monster Onslaught source definition no longer matches unconditional flat 20%.";
                            return false;
                        }
                    }
                }
            }
            catch
            {
                // Ignore if an isolated test store does not expose LoadRows("fx_modifiers").
            }
        }

        // Detect external fx overlay conflict (outside our own applied delta).
        int ourDelta = expectedExistingDelta ?? Volatile.Read(ref _appliedOnslaughtDelta);
        var merged = ReadFxAreaMonsterStats(merged: true)
            .Where(static r => string.Equals(r.Stat, OnslaughtStatName, StringComparison.Ordinal))
            .ToList();
        foreach (string tgt in OnslaughtTargets)
        {
            double sum = 0;
            foreach (var row in merged)
            {
                if (string.Equals(row.TargetStat, tgt, StringComparison.Ordinal))
                    sum += row.Scale;
            }
            if (Math.Abs(sum - (KiracConfig.OnslaughtBase + ourDelta)) > 1e-6)
            {
                reason = "Another overlay already modifies Monster Onslaught.";
                return false;
            }
        }

        return true;
    }

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(KiracEngine));
        if (!KiracConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid map device rules configuration.");

        if (parsed.HasOnslaughtOverride)
        {
            int existing = Volatile.Read(ref _appliedOnslaughtDelta);
            if (!IsOnslaughtBaselineValid(out string? reason, existing))
                throw new InvalidOperationException(reason ?? "Monster Onslaught override is unavailable.");
        }
        return parsed;
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(KiracEngine));
        var cfg = prepared as KiracConfig ?? KiracConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(KiracEngine));
            _ownerId = string.IsNullOrWhiteSpace(ownerId) ? _ownerId : ownerId;

            int newDelta = cfg.HasOnslaughtOverride ? cfg.OnslaughtPct - KiracConfig.OnslaughtBase : 0;
            int currentDelta = _appliedOnslaughtDelta;

            if (newDelta != currentDelta || (newDelta == 0 && _onslaughtOverlay is not null))
            {
                IDisposable? newOverlay = null;
                if (newDelta != 0)
                {
                    if (!IsOnslaughtBaselineValid(out string? reason, currentDelta))
                        throw new InvalidOperationException(reason ?? "Monster Onslaught override is unavailable.");

                    newOverlay = AddOnslaughtFxOverlay(_ownerId, newDelta);
                }

                var oldOverlay = _onslaughtOverlay;
                _onslaughtOverlay = newOverlay;
                oldOverlay?.Dispose();
                Volatile.Write(ref _appliedOnslaughtDelta, newDelta);
                _checkedOnslaughtRev = GameData.Current.Revision;
            }

            Volatile.Write(ref _activeConfig, cfg.HasActiveEffect ? cfg : null);

            bool wantHook = cfg.HasOpeningHookEffect;
            if (wantHook && _openingSub is null)
            {
                _openingSub = GameEvents.MapOpening.Add(_ownerId, OnMapOpening);
            }
            else if (!wantHook && _openingSub is not null)
            {
                var oldSub = _openingSub;
                _openingSub = null;
                oldSub.Dispose();
            }

            long gen = Interlocked.Increment(ref _activationGen);
            return new ActivationHandle(this, gen);
        }
    }

    void DeactivateIfGeneration(long gen)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _activationGen) != gen)
                return;
            Volatile.Write(ref _activeConfig, null);
            var oldSub = _openingSub;
            _openingSub = null;
            oldSub?.Dispose();

            var oldOverlay = _onslaughtOverlay;
            _onslaughtOverlay = null;
            Volatile.Write(ref _appliedOnslaughtDelta, 0);
            oldOverlay?.Dispose();
        }
    }

    void ReconcileOnslaughtRevisionIfNeeded()
    {
        int rev = GameData.Current.Revision;
        if (rev == Volatile.Read(ref _checkedOnslaughtRev) || Volatile.Read(ref _onslaughtOverlay) is null)
            return;
        lock (_gate)
        {
            if (rev == _checkedOnslaughtRev || _onslaughtOverlay is null) return;
            _checkedOnslaughtRev = rev;
            if (!IsOnslaughtBaselineValid(out string? reason, _appliedOnslaughtDelta))
            {
                _log($"[v14-kirac] removing Monster Onslaught overlay after game data revision {rev}: {reason}");
                var old = _onslaughtOverlay;
                _onslaughtOverlay = null;
                Volatile.Write(ref _appliedOnslaughtDelta, 0);
                old.Dispose();
            }
        }
    }

    void OnMapOpening(MapOpening request)
    {
        var cfg = Volatile.Read(ref _activeConfig);
        if (cfg is null || !cfg.HasOpeningHookEffect) return;
        ReconcileOnslaughtRevisionIfNeeded();
        var devices = _mapDeviceProvider();
        if (devices is null) return;
        ApplyOpening(request, cfg, devices);
    }

    internal bool ApplyOpeningForCheck(MapOpening request, MapDevice devices)
    {
        var cfg = Volatile.Read(ref _activeConfig);
        if (cfg is null || !cfg.HasOpeningHookEffect) return false;
        return ApplyOpening(request, cfg, devices);
    }

    bool ApplyOpening(MapOpening request, KiracConfig cfg, MapDevice devices)
    {
        // Preserve foreign cancellations and leave campaign openings untouched.
        if (request.Campaign || request.Opening is not { } opening)
            return false;

        var area = opening.Area;
        if (area.Hash16 == 0 || string.IsNullOrEmpty(area.Id))
            return false;
        if (!area.UsesAtlas || area.IsUniqueMapArea || opening.BossOption != 0)
            return false;
        if (devices.IsRecipeArea(area.Hash16) || !devices.IsRandomLeagueMapArea(area.Hash16))
            return false;
        if (devices.Atlas?.ByHash16(area.Hash16) is { RequiresSpecificItem: true })
            return false;
        if (!MatchesUnambiguousWorldArea(area.Id, area.Hash16))
            return false;

        // 1) Independent protection guard runs FIRST regardless of free enhancement or tier bounds.
        if (cfg.BlockNoRegen || cfg.BlockNoEsRecharge)
        {
            if (TryResolveSingleIdentifiedMapSlot(request, out bool isIdentifiedMap) && isIdentifiedMap)
            {
                if (cfg.BlockNoRegen && opening.Mods.Stats.GetValueOrDefault(Stat.MapPlayerNoRegeneration) != 0)
                {
                    request.Opening = null;
                    request.Reason = InGameText.L(
                        "Устройство карт: карты без регенерации заблокированы правилом сервера.",
                        "Map device: maps with no regeneration are blocked by server rules.");
                    return true;
                }
                if (cfg.BlockNoEsRecharge && opening.Mods.Stats.GetValueOrDefault(Stat.MapPlayerCannotRechargeEnergyShield) != 0)
                {
                    request.Opening = null;
                    request.Reason = InGameText.L(
                        "Устройство карт: карты без перезарядки энергощита заблокированы правилом сервера.",
                        "Map device: maps without energy shield recharge are blocked by server rules.");
                    return true;
                }
            }
        }

        // 2) Free enhancement strictly within [MinTier, MaxTier], applied at most once per request instance.
        if (!cfg.HasBonusEffect)
            return false;
        if (area.Tier < cfg.MinTier || area.Tier > cfg.MaxTier)
            return false;
        if (_appliedOpenings.TryGetValue(request, out _))
            return false;

        uint statId = cfg.Effect switch
        {
            "shrines" => Stat.MapNumExtraShrines,
            "boxes" => Stat.MapNumExtraStrongboxes,
            "pack" => Stat.MapPackSizePlusPct,
            _ => 0,
        };
        if (statId == 0) return false;

        int nextValue;
        try
        {
            nextValue = checked(opening.Mods.Fragments.GetValueOrDefault(statId) + cfg.Amount);
        }
        catch (OverflowException)
        {
            return false;
        }

        var updatedMods = opening.Mods.WithFragmentStats(new Dictionary<uint, int> { [statId] = nextValue });
        request.Opening = opening with { Mods = updatedMods };
        _appliedOpenings.AddOrUpdate(request, AppliedMarker);
        return true;
    }

    static bool TryResolveSingleIdentifiedMapSlot(MapOpening request, out bool identifiedSingleMap)
    {
        identifiedSingleMap = false;
        var slots = request.Slots;
        if (slots.Count == 0) return false;

        int mapCount = 0;
        bool mapIdentified = false;

        if (request.ConsumeSlots is { } consume)
        {
            var seen = new HashSet<int>();
            for (int i = 0; i < consume.Count; i++)
            {
                int idx = consume[i];
                if (idx < 0 || idx >= slots.Count || !seen.Add(idx))
                    return false;
                var slot = slots[idx];
                if (!slot.IsMap) continue;
                mapCount++;
                mapIdentified = slot.Identified;
            }
        }
        else
        {
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (!slot.IsMap) continue;
                mapCount++;
                mapIdentified = slot.Identified;
            }
        }

        if (mapCount != 1) return false;
        identifiedSingleMap = mapIdentified;
        return true;
    }

    static bool MatchesUnambiguousWorldArea(string areaId, ushort hash16)
    {
        if (!ClientTables.Has("WorldAreas")) return true;
        var table = ClientTables.Table("WorldAreas");
        int matches = 0;
        bool hashMatches = false;
        foreach (var row in table)
        {
            string? id = row.TextOrNull("Id");
            if (!string.Equals(id, areaId, StringComparison.Ordinal)) continue;
            if (row.IntOrNull("HASH16") is int h && h is > 0 and <= ushort.MaxValue)
            {
                if (matches > 0 && h != hash16) return false;
                matches++;
                if ((ushort)h == hash16 && row.BoolOrNull("IsMapArea") == true && row.BoolOrNull("IsUniqueMapArea") != true)
                    hashMatches = true;
            }
        }
        return matches == 1 && hashMatches;
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        ReconcileOnslaughtRevisionIfNeeded();
        bool onslaughtOk = IsOnslaughtBaselineValid(out _, Volatile.Read(ref _appliedOnslaughtDelta));
        var leagues = snap.Leagues;
        bool leaguesActive = leagues?.Enabled == true;
        return new
        {
            Effects = new object[]
            {
                new { Id = "shrines", Unit = "count", Max = KiracConfig.MaxCountAmount },
                new { Id = "boxes", Unit = "count", Max = KiracConfig.MaxCountAmount },
                new { Id = "pack", Unit = "pct", Max = KiracConfig.MaxPackAmount },
            },
            Free = true,
            GuardAvailable = true,
            OnslaughtBase = KiracConfig.OnslaughtBase,
            OnslaughtAvailable = onslaughtOk,
            LeaguesExtras = new
            {
                Active = leaguesActive,
                Shrines = leaguesActive ? (int)Math.Round(leagues!.GetValue("shrine_extra", 0)) : 0,
                Boxes = leaguesActive ? (int)Math.Round(leagues!.GetValue("sb_extra", 0)) : 0,
                Pack = leaguesActive ? (int)Math.Round(leagues!.GetValue("atlas_pack_size", 0)) : 0,
            },
            ApplyToNonAtlasMaps = leagues?.ApplyToNonAtlasMaps ?? false,
        };
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        IDisposable? openingSub;
        IDisposable? overlay;
        IDisposable? v14Reg;
        V14Engine? v14ToDetach;
        lock (_gate)
        {
            Interlocked.Increment(ref _activationGen);
            Volatile.Write(ref _activeConfig, null);
            openingSub = _openingSub;
            _openingSub = null;
            overlay = _onslaughtOverlay;
            _onslaughtOverlay = null;
            Volatile.Write(ref _appliedOnslaughtDelta, 0);
            v14Reg = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
        }

        v14ToDetach?.DetachKirac(this);
        try { openingSub?.Dispose(); }
        catch (Exception ex) { _log($"[v14-kirac] opening dispose warning: {ex.Message}"); }
        try { overlay?.Dispose(); }
        catch (Exception ex) { _log($"[v14-kirac] onslaught overlay dispose warning: {ex.Message}"); }
        try { v14Reg?.Dispose(); }
        catch (Exception ex) { _log($"[v14-kirac] registration dispose warning: {ex.Message}"); }
    }

    sealed class ActivationHandle(KiracEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
