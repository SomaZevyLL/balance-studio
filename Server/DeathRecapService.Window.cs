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
        public double First;

        public void Add(double timestamp, long amount, long p, long f, long c, long l, long ch, int events)
        {
            if (Events == 0 || timestamp < First) First = timestamp;
            Events += events;
            Damage += amount;
            Physical += p;
            Fire += f;
            Cold += c;
            Lightning += l;
            Chaos += ch;
        }
    }

    internal sealed class DamageWindow
    {
        readonly record struct DotTick(double At, long Group, int Amount, DamageType Type);
        const double Slack = 0.001;
        readonly Queue<WindowSum> _hits = new(256);
        readonly Queue<DotTick> _ticks = new(128);
        WindowSum _frame;

        public void Reset()
        {
            _frame = default;
            _hits.Clear();
            _ticks.Clear();
        }

        public void Hit(in DamageSample s)
        {
            if (_frame.Events > 0 && s.Timestamp != _frame.First)
            {
                if (_frame.First >= s.Timestamp - DeathRecapConfig.MaxWindowSeconds - Slack)
                    _hits.Enqueue(_frame);
                _frame = default;
                Trim(s.Timestamp);
            }
            _frame.Add(s.Timestamp, s.TotalDamage, s.TakenPhys, s.TakenFire, s.TakenCold, s.TakenLightning, s.TakenChaos, 1);
        }

        void Trim(double now)
        {
            double first = now - DeathRecapConfig.MaxWindowSeconds - Slack;
            while (_hits.TryPeek(out var hit) && hit.First < first) _hits.Dequeue();
            while (_ticks.TryPeek(out var dot) && dot.At < first) _ticks.Dequeue();
        }

        public void Dot(double now, long group, int amount, DamageType type)
        {
            Trim(now);
            _ticks.Enqueue(new(now, group, amount, type));
        }

        public WindowSum Read(double end, double seconds, List<DamageSample> details)
        {
            double start = end - seconds - Slack;
            WindowSum sum = default;
            void Include(in WindowSum row)
            {
                if (row.Events > 0 && row.First >= start && row.First <= end + Slack)
                    sum.Add(row.First, row.Damage, row.Physical, row.Fire, row.Cold, row.Lightning, row.Chaos, row.Events);
            }
            foreach (var hit in _hits) Include(hit);
            Include(_frame);
            if (_ticks.Count == 0) return sum;
            var groups = new Dictionary<long, (long Amount, int Count)>();
            foreach (var tick in _ticks)
            {
                if (tick.At < start || tick.At > end + Slack) continue;
                var prior = groups.GetValueOrDefault(tick.Group);
                groups[tick.Group] = (prior.Amount + tick.Amount, prior.Count + 1);
                int amount = tick.Amount;
                sum.Add(tick.At, amount, tick.Type == DamageType.Physical ? amount : 0,
                    tick.Type == DamageType.Fire ? amount : 0, tick.Type == DamageType.Cold ? amount : 0,
                    tick.Type == DamageType.Lightning ? amount : 0, tick.Type == DamageType.Chaos ? amount : 0,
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
