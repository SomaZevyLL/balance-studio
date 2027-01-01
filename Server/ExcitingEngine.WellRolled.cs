using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class ExcitingEngine
{
    // Pool identity also separates added tags, influences, mod catalogs and tables
    // belonging to different leagues. Never cache an item's reserved affixes.
    readonly record struct RollKey(uint Base, int Level, int Revision, object Pool, int Prefix, int Suffix, int Cut);
    readonly Dictionary<RollKey, RollTable> _wellTables = [];
    readonly object _wellGate = new();
    object? _wellRevision;

    sealed record RollTable(IReadOnlyList<(ModCatalog.Mod Mod, int Weight)> Open,
        Dictionary<int, int> Highest, Dictionary<int, int> Minimum)
    {
        public static RollTable Create(ItemRolls rolls, Item item, (int Prefix, int Suffix) max, int cut)
        {
            var open = rolls.AffixesToAdd(item, max).Where(p => p.Weight > 0).ToArray();
            var highest = new Dictionary<int, int>();
            var minimum = new Dictionary<int, int>();
            foreach (var group in open.GroupBy(p => Family(p.Mod)))
            {
                var levels = group.Select(p => p.Mod.Level).Distinct().Order().ToArray();
                highest[group.Key] = levels[^1];
                if (cut > 0 && levels.Length > 1)
                    minimum[group.Key] = levels[Math.Min(levels.Length - 1, (int)(levels.Length * (cut / 100d)))];
            }
            return new(open, highest, minimum);
        }
    }

    static int Family(ModCatalog.Mod mod) => mod.Families.Count == 0 ? mod.Row : mod.Families[0];

    RollTable Levels(ItemRolls rolls, Item item, (int Prefix, int Suffix) max, int cut, int reserved, object pool)
    {
        if (reserved != 0) return RollTable.Create(rolls, item, max, cut);
        var key = new RollKey(item.TypeHash, item.ItemLevel, GameData.Current.Revision, pool, max.Prefix, max.Suffix, cut);
        var revision = ClientTables.CacheKey;
        lock (_wellGate)
        {
            if (!ReferenceEquals(revision, _wellRevision)) { _wellTables.Clear(); _wellRevision = revision; }
            if (_wellTables.TryGetValue(key, out var hit)) return hit;
        }
        var result = RollTable.Create(rolls, item, max, cut);
        lock (_wellGate)
        {
            if (_wellTables.Count >= 512) _wellTables.Clear();
            if (ReferenceEquals(revision, _wellRevision)) _wellTables[key] = result;
        }
        return result;
    }

    // Keep the same sequence, relative weights, fallback and RNG calls as
    // ItemRolls.AffixesToAdd. Each step checks the current tag-dependent pool.
    internal sealed class WellSelector(ItemCatalog catalog, ItemCatalog.BaseType type,
        (int Prefix, int Suffix) max, Dictionary<int, int> minimum)
    {
        readonly List<ModCatalog.Mod> _present = new(6);
        readonly HashSet<int> _blocked = [];
        int _prefix, _suffix;
        bool _noAttack, _noCaster;

        public void Begin(Item item)
        {
            _present.Clear();
            _blocked.Clear();
            _prefix = _suffix = 0;
            _noAttack = _noCaster = false;
            foreach (var mod in item.Mods)
                if (mod.Section == ModSection.Explicit && catalog.Mods.ByHash(mod.Hash) is { } row) Add(row, mod);
        }

        public void Add(ModCatalog.Mod mod, ItemMod roll)
        {
            _present.Add(mod);
            if (mod.GenerationType == ItemRolls.Prefix) _prefix++;
            if (mod.GenerationType == ItemRolls.Suffix) _suffix++;
            for (int i = 0; i < mod.Families.Count; i++) _blocked.Add(mod.Families[i]);
            for (int i = 0; i < mod.Stats.Count && i < roll.Values.Count; i++)
            {
                if (roll.Values[i] <= 0) continue;
                if (mod.Stats[i].Id == Stat.ItemGenerationCannotRollAttackAffixes) _noAttack = true;
                if (mod.Stats[i].Id == Stat.ItemGenerationCannotRollCasterAffixes) _noCaster = true;
            }
        }

        internal bool Eligible(ModCatalog.Mod row)
        {
            if ((row.GenerationType == ItemRolls.Prefix ? _prefix >= max.Prefix : _suffix >= max.Suffix)
                || (_noAttack && row.Tags.Contains("attack")) || (_noCaster && row.Tags.Contains("caster"))) return false;
            for (int i = 0; i < row.Families.Count; i++)
                if (_blocked.Contains(row.Families[i])) return false;
            return row.CanGenerateWith(type.Tags, _present);
        }

        public ModCatalog.Mod? Next(IReadOnlyList<(ModCatalog.Mod Mod, int Weight)> pool, Random rng)
        {
            int[]? rented = null;
            Span<int> index = pool.Count <= 512 ? stackalloc int[pool.Count]
                : (rented = System.Buffers.ArrayPool<int>.Shared.Rent(pool.Count));
            try
            {
                int count = 0, low = pool.Count;
                long sum = 0, fallback = 0;
                for (int i = 0; i < pool.Count; i++)
                {
                    var (mod, weight) = pool[i];
                    if (weight <= 0 || !Eligible(mod)) continue;
                    if (minimum.TryGetValue(Family(mod), out int min) && mod.Level < min)
                    {
                        index[--low] = i;
                        fallback += weight;
                        continue;
                    }
                    index[count++] = i;
                    sum += weight;
                }
                bool allLow = count == 0;
                if (allLow) { count = pool.Count - low; sum = fallback; }
                if (sum <= 0) return null;
                long pick = sum <= int.MaxValue ? rng.Next((int)sum) : rng.NextInt64(sum);
                for (int i = 0; i < count; i++)
                {
                    var entry = pool[index[allLow ? pool.Count - i - 1 : i]];
                    if ((pick -= entry.Weight) < 0) return entry.Mod;
                }
                return null;
            }
            finally { if (rented is not null) System.Buffers.ArrayPool<int>.Shared.Return(rented); }
        }
    }
}
