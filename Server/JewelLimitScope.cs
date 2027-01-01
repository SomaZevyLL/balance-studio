using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal sealed class JewelLimitScope : IDisposable
{
    static readonly object Gate = new();
    readonly LimitSettings _limits;
    readonly Func<IReadOnlyDictionary<string, int>, bool> _fits;
    IReadOnlyDictionary<string, int>? _before, _written;
    JewelCap[] _applied = [];

    internal JewelLimitScope(LimitSettings limits, Func<IReadOnlyDictionary<string, int>, bool>? fits = null)
        => (_limits, _fits) = (limits, fits ?? TreesFit);

    internal bool Lost => _written != null && !ReferenceEquals(_limits.All, _written);
    internal static bool Available => ReferenceEquals(Program.Items?.Limits, LimitSettings.Default);
    internal static Dictionary<string, int> Defaults()
    {
        var keys = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["grand_spectrum"] = 3,
            ["impossible_escape"] = SystemSettings.Default.ImpossibleEscapeLimit,
            ["radius:Warrior's Tale"] = 1
        };
        foreach (var entry in RadiusJewelCatalogue.All)
            keys.TryAdd("radius:" + entry.Name, entry.Limit > 0 ? entry.Limit : SystemSettings.Default.RadiusJewelDefaultLimit);
        return keys;
    }

    // The provider copies the supplied dictionary. Its published reference is the ownership token.
    internal void Change(JewelCap[] rows, Action save)
    {
        lock (Gate)
        {
            if (_written == null && rows.Length == 0) { save(); return; }
            if (!Available && rows.Length > 0) throw new InvalidDataException("jewel_api");
            if (Lost)
            {
                if (rows.Length != 0) throw new InvalidDataException("jewel_owner");
                save();
                Forget();
                return;
            }
            if (_applied.SequenceEqual(rows)) { save(); return; }
            var current = _limits.All;
            var baseline = _before ?? current;
            var next = new Dictionary<string, int>(baseline, StringComparer.OrdinalIgnoreCase);
            var defaults = Defaults();
            foreach (var row in rows)
            {
                if (!defaults.ContainsKey(row.Key)) throw new InvalidDataException("jewel_input");
                if (!next.TryAdd(row.Key, row.Limit)) throw new InvalidDataException("jewel_owner");
            }
            var reductions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string key in rows.Concat(_applied).Select(x => x.Key).Distinct())
            {
                int original = defaults.GetValueOrDefault(key);
                int previous = current.GetValueOrDefault(key, original), limit = next.GetValueOrDefault(key, original);
                if (limit > 0 && (previous == 0 || previous > limit)) reductions[key] = limit;
            }
            if (reductions.Count > 0 && !_fits(reductions)) throw new InvalidDataException("jewel_tree");
            if (!ReferenceEquals(current, _limits.All)) throw new InvalidDataException("jewel_owner");
            _limits.Replace(next);
            var token = _limits.All;
            try { save(); }
            catch
            {
                if (ReferenceEquals(token, _limits.All))
                {
                    _limits.Replace(current);
                    if (_written != null) _written = _limits.All;
                }
                throw;
            }
            if (rows.Length == 0) Forget();
            else (_before, _written, _applied) = (baseline, token, rows);
        }
    }

    internal static bool Fits(IEnumerable<Item> tree, ItemCatalog items, IReadOnlyDictionary<string, int> reductions)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        bool Overflow(string key) => reductions.TryGetValue(key, out int cap) && (counts[key] = counts.GetValueOrDefault(key) + 1) > cap;
        foreach (var item in tree)
        {
            if (GrandSpectrum.IsSpectrum(item, items.Mods) && Overflow("grand_spectrum")) return false;
            if (ImpossibleEscapeCatalogue.Read(item, items.Mods) != null && Overflow("impossible_escape")) return false;
            if (RadiusJewelCatalogue.EntryOf(item, items.Mods) is { } entry)
            {
                if (Overflow("radius:" + entry.Name)) return false;
            }
            else if (RadiusJewelCatalogue.ReadConversion(item, items.Mods) is { TattooEffectPct: > 0 }
                && Overflow("radius:Warrior's Tale")) return false;
        }
        return true;
    }

    static bool TreesFit(IReadOnlyDictionary<string, int> reductions)
    {
        // Reductions are rare admin writes. Read complete rosters, never a truncated/public leaderboard.
        if (!Saves.IsOpen) return false;
        try
        {
            var leagues = LeagueCatalog.Startup.Loaded;
            if (!leagues.Any()) return false;
            foreach (var player in Program.InGame.Keys)
                if (player.LeavingArea || player.Closed || !Fits(Game.ItemsOf(player).Items(PlayerInventories.PassiveJewels)
                    .Select(it => it.Item).ToArray(), Game.ItemsFor(player), reductions)) return false;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var league in leagues)
                foreach (var character in CharacterSaves.TopLeagueCharacters(league.Name, int.MaxValue))
                {
                    if (!seen.Add(character.Name)) continue;
                    if (Saves.LoadCharacter(character.Name) is not { } save) return false;
                    if (save.Inventories.TryGetValue(PlayerInventories.PassiveJewels, out var jewels)
                        && !Fits(jewels.Select(it => CharacterSaves.FromSaved(it.Item, Program.Items)), Program.Items, reductions)) return false;
                }
            return true;
        }
        catch (Exception) { return false; } // A missing tree is not evidence that the lower cap is safe.
    }

    void Forget() => (_before, _written, _applied) = (null, null, Array.Empty<JewelCap>());

    public void Dispose()
    {
        lock (Gate)
        {
            if (_before != null && ReferenceEquals(_limits.All, _written)) _limits.Replace(_before);
            Forget();
        }
    }
}
