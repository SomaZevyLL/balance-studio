using GameServer.Core.World;

namespace BalanceStudio;

public sealed partial class DeathRecapService
{
    // Keep an independent time window of amounts, never attacker references.
    // Hits in one simulation frame share a cell. DoT keeps tick times so a
    // half-second display group can be clipped exactly at the left boundary.
    internal struct WindowSum
    {
        public int Events;
        public long Damage, Physical, Fire, Cold, Lightning, Chaos;
        public double First, Last;
        public DeathAmounts Incoming, Taken, Dot;
        public long Unknown;

        public void Add(double timestamp, long amount, long p, long f, long c, long l, long ch, int events)
        {
            if (Events == 0 || timestamp < First) First = timestamp;
            if (Events == 0 || timestamp > Last) Last = timestamp;
            Events += events;
            Damage += amount;
            Physical += p;
            Fire += f;
            Cold += c;
            Lightning += l;
            Chaos += ch;
        }

        public DeathRecapPro ToPro(DeathAttacker[] attackers, LiveAilments symptoms, bool ignite, bool bleed, int poisons) =>
            new(Incoming, Taken, Incoming.MitigatedBy(Taken), Dot, Unknown, attackers, Math.Round(Last - First, 4),
                symptoms.Describe(ignite, bleed, poisons));
    }

    internal sealed class DamageWindow
    {
        readonly record struct DotTick(double At, long Group, int Amount, DamageType Type);
        readonly record struct HitSource(double At, uint Id, string Name, long Damage);
        const double Slack = 0.001;
        readonly Queue<WindowSum> _hits = new(256);
        readonly Queue<DotTick> _ticks = new(128);
        readonly Queue<HitSource> _sources = new(256);
        WindowSum _frame;

        public void Reset()
        {
            _frame = default;
            _hits.Clear();
            _ticks.Clear();
            _sources.Clear();
        }

        public void Hit(in DamageSample s, DamagePacket? packet)
        {
            if (_frame.Events > 0 && s.Timestamp != _frame.First)
            {
                if (_frame.First >= s.Timestamp - DeathRecapConfig.MaxWindowSeconds - Slack)
                    _hits.Enqueue(_frame);
                _frame = default;
                Trim(s.Timestamp);
            }
            _frame.Add(s.Timestamp, s.TotalDamage, s.TakenPhys, s.TakenFire, s.TakenCold, s.TakenLightning, s.TakenChaos, 1);
            _frame.Incoming += new DeathAmounts(s.InPhys, s.InFire, s.InCold, s.InLightning, s.InChaos);
            if (s.TotalDamage <= 0) return;
            var paid = AllocateTaken(packet, s.TotalDamage);
            _frame.Taken += paid;
            _frame.Unknown += s.TotalDamage - paid.Total;
            if (s.Kind == DamageSampleKind.Hit || s.Attacker is not null)
                _sources.Enqueue(new(s.Timestamp, s.AttackerId, ResolveMonsterName(s.Attacker), s.TotalDamage));
        }

        void Trim(double now)
        {
            double first = now - DeathRecapConfig.MaxWindowSeconds - Slack;
            while (_hits.TryPeek(out var hit) && hit.First < first) _hits.Dequeue();
            while (_ticks.TryPeek(out var dot) && dot.At < first) _ticks.Dequeue();
            while (_sources.TryPeek(out var source) && source.At < first) _sources.Dequeue();
        }

        public void Dot(double now, long group, int amount, DamageType type)
        {
            Trim(now);
            _ticks.Enqueue(new(now, group, amount, type));
        }

        public WindowSum Read(double end, double seconds, List<DamageSample> details, out DeathAttacker[] attackers)
        {
            double start = end - seconds - Slack;
            WindowSum sum = default;
            void Include(in WindowSum row)
            {
                if (row.Events > 0 && row.First >= start && row.First <= end + Slack)
                {
                    sum.Add(row.First, row.Damage, row.Physical, row.Fire, row.Cold, row.Lightning, row.Chaos, row.Events);
                    sum.Incoming += row.Incoming;
                    sum.Taken += row.Taken;
                    sum.Unknown += row.Unknown;
                }
            }
            foreach (var hit in _hits) Include(hit);
            Include(_frame);
            attackers = [.. _sources.Where(s => s.At >= start && s.At <= end + Slack)
                .GroupBy(s => (s.Id, s.Name))
                .Select(g => new DeathAttacker(g.Key.Name, g.Count(), g.Sum(s => s.Damage)))
                .OrderByDescending(a => a.Damage).ThenBy(a => a.Source, StringComparer.Ordinal).Take(4)];
            if (_ticks.Count == 0) return sum;
            var groups = new Dictionary<long, (long Amount, int Count)>();
            foreach (var tick in _ticks)
            {
                if (tick.At < start || tick.At > end + Slack) continue;
                var prior = groups.GetValueOrDefault(tick.Group);
                groups[tick.Group] = (prior.Amount + tick.Amount, prior.Count + 1);
                int amount = tick.Amount;
                var dot = new DeathAmounts(tick.Type == DamageType.Physical ? amount : 0,
                    tick.Type == DamageType.Fire ? amount : 0, tick.Type == DamageType.Cold ? amount : 0,
                    tick.Type == DamageType.Lightning ? amount : 0, tick.Type == DamageType.Chaos ? amount : 0);
                sum.Dot += dot;
                sum.Unknown += amount - dot.Total;
                sum.Add(tick.At, amount, dot.Physical, dot.Fire, dot.Cold, dot.Lightning, dot.Chaos,
                    prior.Count == 0 ? 1 : 0);
            }
            for (int i = 0; i < details.Count; ++i)
            {
                var row = details[i];
                if (row.Kind != DamageSampleKind.Dot || !groups.TryGetValue(row.DotGroup, out var group)
                    || row.DotTicks == group.Count) continue;
                row.DotTicks = group.Count;
                row.TotalDamage = group.Amount;
                row.InPhys = row.InFire = row.InCold = row.InLightning = row.InChaos = 0;
                row.TakenPhys = row.TakenFire = row.TakenCold = row.TakenLightning = row.TakenChaos = 0;
                AddTypedDamage(ref row, row.DotType, group.Amount);
                details[i] = row;
            }
            return sum;
        }
    }
}
