using System.Collections.Concurrent;
using System.Reflection;
using GameServer.Core;
using GameServer.Core.World;

namespace BalanceStudio;

public sealed partial class MonsterDifficultyEngine
{
    // A generation begins at spawn or at an absolute assignment (including map Union).
    // Keep the unscaled origin. Repeated relative changes never use our last output.
    internal readonly record struct LifeInputs(int Scale, int Increased, int Flat, int PackStacks, int MapStacks)
    {
        public static LifeInputs Read(SpawnedMonster m)
        {
            var e = m.Effects;
            int Extra(string key) => m.TemporaryStats.TryGetValue(key, out var values)
                ? values.GetValueOrDefault(Stat.MaximumLifePlusPct) : 0;
            int flat = e[Stat.BaseMaximumLife];
            if (m.LifeConvertedToShield)
                flat = (int)((long)flat * (100 - Math.Clamp(e[Stat.MaximumLifePctToConvertToMaximumEnergyShield], 0, 100)) / 100);
            return new(Math.Max(1, e.MaxLife(100_000)), e[Stat.MaximumLifePlusPct], flat,
                Extra("monster_union_of_souls"), Extra("UnionOfSouls/"));
        }

        public double Relative(uint basis, LifeInputs origin)
        {
            // Use the exact increased ratio when the other factors are unchanged.
            double ratio = (double)Scale / origin.Scale;
            if (origin.Increased > -100 && Increased > -100)
            {
                double exact = (100d + Increased) / (100d + origin.Increased);
                if (Math.Abs(origin.Scale * exact - Scale) <= 1 + exact) ratio = exact;
            }
            return Math.Max(1, basis * ratio + ((long)Flat - origin.Flat) * Scale / 100_000d);
        }
    }

    internal static void ScaleLife(SpawnedMonster m, MonsterAppliedState applied, double factor,
        int limit = int.MaxValue)
    {
        uint before = Math.Max(1u, m.MaxLife);
        var input = LifeInputs.Read(m);
        bool changed = applied.HasAppliedLife && before != applied.AppliedMaxLife;
        bool absolute = !applied.HasAppliedLife || input.MapStacks != applied.PreviousInputs.MapStacks;
        if (!absolute && changed)
        {
            // Grants/Torment use RebuiltMonsterMaximum. Union floors each intervening
            // pack death. A write with unchanged inputs is an absolute replacement.
            var previous = applied.PreviousInputs;
            double expected = Math.Min(uint.MaxValue, input.Relative(applied.AppliedMaxLife, previous));
            bool pack = input.PackStacks != previous.PackStacks;
            if (pack) expected = Math.Min(int.MaxValue, expected);
            double tolerance = pack ? Math.Max(32, expected * 0.0001) : Math.Max(2, expected * 0.00005);
            absolute = input == previous || Math.Abs(before - expected) > tolerance;
        }
        if (absolute)
        {
            applied.Generation++;
            applied.BaseMaxLife = before;
            applied.OriginInputs = input;
        }
        applied.PreviousInputs = input;
        applied.OriginalMax = (uint)Math.Clamp(Math.Round(input.Relative(applied.BaseMaxLife, applied.OriginInputs)), 1, uint.MaxValue);
        if (absolute || changed || m.Life != applied.LastLife)
            applied.HealthFraction = Math.Min(1d, (double)m.Life / before);
        double raw = applied.OriginalMax * (double.IsFinite(factor) ? factor : 1);
        double budget = Math.Max((double)limit, applied.OriginalMax);
        uint max = factor == 1 ? applied.OriginalMax : (uint)Math.Clamp(Math.Round(raw), 1, budget);
        applied.PreCap = raw;
        applied.Saturated = raw > budget;
        applied.HpLimit = limit;
        applied.AppliedHpFactor = factor;
        applied.AppliedMaxLife = applied.LastMax = m.MaxLife = max;
        applied.LastLife = m.Life = (uint)Math.Clamp(Math.Round(applied.HealthFraction * max), 1, max);
        applied.HasAppliedLife = true;
    }

    // Gateway has no public non-consuming dirty reader. Snapshot only keys, never
    // call TakeMarked here. Unavailable layout -> conservative full verification.
    static readonly FieldInfo? MarkedField = typeof(MonsterTable).GetField("marked",
        BindingFlags.Instance | BindingFlags.NonPublic);

    static void CaptureChanges(GameArea area, AreaScanState scan)
    {
        scan.Changed.Clear();
        if (!scan.Applied || scan.Marked is null || scan.Marked.IsEmpty) return;
        foreach (var pair in scan.Marked)
            if (pair.Key.ObjectId != 0) scan.Changed.Add(pair.Key);
    }

    internal sealed record CombatSample(int Level, long HpBase, double HpRaw, long HpApplied,
        bool HpSaturated, double Hit, double AttacksPerSecond, double Dps, double CastsPerSecond,
        bool DpsLimited, long Saturations);
    CombatSample? _sample;
    long _lastSample, _saturations;
    internal CombatSample? LatestSample => Volatile.Read(ref _sample);
    static readonly DamagePacket StandardHit = DamagePacket.Of(DamageType.Physical, 1000, 1000);

    static (double Hit, double Attacks, double Casts) Measure(MonsterModEffects e, byte level) =>
        (e.Hit(StandardHit, level).AverageTotal, 1 / Math.Max(1e-6, e.AttackSeconds(1)),
            1 / Math.Max(1e-6, e.CastSeconds(1)));

    // Limit the model explicitly shown in the editor. Evaluate the actual additive
    // damage, extra-as and speed inputs, holding the same map and rarity constant.
    static readonly uint[] DpsStats = [Stat.DamagePlusPct, Stat.AttackAndCastSpeedPlusPct,
        Stat.PhysicalDamagePctToAddAsFire, Stat.PhysicalDamagePctToAddAsCold,
        Stat.PhysicalDamagePctToAddAsLightning, Stat.PhysicalDamagePctToAddAsChaos];

    internal static bool LimitDps(MonsterModEffects baseline, byte level, Dictionary<uint, int> bonus, double limit)
    {
        if (limit < 1 || bonus.Count == 0) return false;
        var vanilla = Measure(baseline, level);
        double maxAttack = vanilla.Hit * vanilla.Attacks * limit, maxCast = vanilla.Hit * vanilla.Casts * limit;
        bool Fits()
        {
            var hit = Measure(baseline.Combine(bonus), level);
            return hit.Hit * hit.Attacks <= maxAttack && hit.Hit * hit.Casts <= maxCast;
        }
        if (Fits()) return false;
        Span<int> original = stackalloc int[DpsStats.Length];
        for (int i = 0; i < DpsStats.Length; ++i) original[i] = bonus.GetValueOrDefault(DpsStats[i]);
        int lo = 0, hi = 1024;
        while (lo + 1 < hi)
        {
            int mid = (lo + hi) / 2;
            for (int i = 0; i < original.Length; ++i)
                if (original[i] > 0) bonus[DpsStats[i]] = original[i] * mid / 1024;
            if (Fits()) lo = mid;
            else hi = mid;
        }
        for (int i = 0; i < original.Length; ++i)
            if (original[i] > 0) bonus[DpsStats[i]] = original[i] * lo / 1024;
        return true;
    }

    void Sample(SpawnedMonster m, MonsterAppliedState applied, MonsterModEffects? baseline,
        Dictionary<uint, int> bonus, bool limited)
    {
        long now = Environment.TickCount64;
        if (applied.Saturated) Interlocked.Increment(ref _saturations);
        if (baseline is null || (LatestSample is not null && now - _lastSample < 1000 && !applied.Saturated)) return;
        var hit = Measure(baseline.Combine(bonus), m.Level);
        _lastSample = now;
        Volatile.Write(ref _sample, new CombatSample(m.Level,
            applied.HasAppliedLife ? applied.OriginalMax : m.MaxLife, applied.HasAppliedLife ? applied.PreCap : m.MaxLife,
            m.MaxLife, applied.Saturated, Math.Round(hit.Hit, 2), Math.Round(hit.Attacks, 4),
            Math.Round(hit.Hit * hit.Attacks, 2), Math.Round(hit.Casts, 4), limited,
            Interlocked.Read(ref _saturations)));
    }
}
