using System.Text.Json;

namespace BalanceStudio;

internal sealed record BossPityKey(string Account, string League, string BossKey, bool IsUber, string TargetItem);
internal sealed record BossPityCounter(BossPityKey Key, int DryKills);

internal sealed class BossPityStore : IDisposable
{
    internal static readonly string FilePath = Path.Combine("data", "mods", "balance-studio-boss-pity.json");
    readonly object _gate = new();
    readonly object _writeGate = new();
    readonly Dictionary<BossPityKey, int> _counts = new();
    readonly Action<string> _log;
    readonly Timer _timer;
    bool _dirty, _disposed, _damaged;

    public BossPityStore(Action<string> log)
    {
        _log = log;
        _timer = new Timer(_ => Flush());
        try
        {
            string text = File.ReadAllText(FilePath);
            foreach (var row in JsonSerializer.Deserialize<BossPityCounter[]>(text) ?? throw new JsonException())
                if (row is { Key: not null, DryKills: > 0 }) _counts[row.Key] = Math.Min(500, row.DryKills);
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        catch (Exception ex)
        {
            _damaged = true;
            log($"Cannot read {FilePath}, preserving original. {ex.Message}");
        }
    }

    internal BossPityCounter[] Snapshot()
    {
        lock (_gate) return _counts.Select(x => new BossPityCounter(x.Key, x.Value)).ToArray();
    }

    internal bool Available => !_damaged;

    internal int Highest(BossPityKey[] party)
    {
        lock (_gate) return party.Max(k => _counts.GetValueOrDefault(k));
    }

    internal void Award(BossPityKey[] party, bool dropped)
    {
        lock (_gate)
        {
            if (_disposed || _damaged) return;
            bool changed = false;
            foreach (var key in party)
            {
                if (dropped) changed |= _counts.Remove(key);
                else
                {
                    _counts[key] = Math.Min(500, _counts.GetValueOrDefault(key) + 1);
                    changed = true;
                }
            }
            if (changed && !_dirty)
            {
                _dirty = true;
                _timer.Change(1500, Timeout.Infinite);
            }
        }
    }

    internal void Reset(BossPityKey? key)
    {
        lock (_gate)
        {
            if (_damaged || _disposed) throw new InvalidOperationException("Pity storage unavailable");
            if (key == null) _counts.Clear();
            else _counts.Remove(key);
            _dirty = true;
        }
        Flush();
    }

    void Flush()
    {
        lock (_writeGate)
        {
            BossPityCounter[] copy;
            lock (_gate)
            {
                if (!_dirty || _damaged) return;
                copy = Snapshot();
                _dirty = false;
            }
            try { BalanceJsonFile.Write(FilePath, copy, JsonSerializerOptions.Default, _log); }
            catch (BalanceSaveException)
            {
                lock (_gate)
                {
                    _dirty = true;
                    if (!_disposed) _timer.Change(5000, Timeout.Infinite);
                }
            }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _timer.Dispose();
        }
        Flush();
    }
}
