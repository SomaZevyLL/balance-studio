using System.Buffers.Binary;

namespace BalanceStudio;

// One counter bank per run. A late callback from a previous run can only reach its old bank.
internal sealed class LiveOps : IDisposable
{
    sealed class Bank
    {
        internal readonly long[] Counts = new long[ushort.MaxValue + 1];
        internal void Observe(Player _, byte[] packet)
        {
            if (packet is { Length: >= 2 })
                Interlocked.Increment(ref Counts[BinaryPrimitives.ReadUInt16BigEndian(packet)]);
        }
    }

    readonly object _gate = new();
    Bank? _bank;
    bool _disposed;
    long _refreshAt;
    object? _overview;

    static void Subscribe(Bank bank, bool add)
    {
        Action<Player, byte[]>? before, after;
        do
        {
            before = Volatile.Read(ref Program.Outgoing);
            after = add ? before + bank.Observe : before - bank.Observe;
        } while (!ReferenceEquals(Interlocked.CompareExchange(ref Program.Outgoing, after, before), before));
    }

    public void SetEnabled(bool enabled)
    {
        lock (_gate)
        {
            if (_disposed || enabled == (_bank != null)) return;
            if (enabled) Subscribe(_bank = new Bank(), true);
            else
            {
                Subscribe(_bank!, false);
                _bank = null;
            }
        }
    }

    internal static object ReportCounts(IEnumerable<BugReport> reports) =>
        reports.GroupBy(report => new
        {
            Category = report.Category switch
            {
                BugReportCategory.Gameplay or BugReportCategory.Combat or BugReportCategory.Quest
                    or BugReportCategory.Ui or BugReportCategory.Crash => report.Category,
                _ => BugReportCategory.Other
            },
            Status = report.Status switch
            {
                BugReportStatus.Draft or BugReportStatus.Reported or BugReportStatus.Failed => report.Status,
                _ => "unknown"
            }
        }).Select(g => new { g.Key.Category, g.Key.Status, Count = g.Count() }).ToArray();

    static object Overview()
    {
        var areas = AreaFrames.LiveAreas()
            .GroupBy(x => x.View.Layout.Id)
            .Select(g => new { Area = g.Key, Instances = g.Count() })
            .OrderByDescending(row => row.Instances).ThenBy(row => row.Area, StringComparer.Ordinal).ToArray();
        object? reports = null;
        int? activeMods = null;
        try
        {
            activeMods = BugReportDiagnostics.CaptureEnvironment().ActiveMods.Count;
            // ListRecent already deserializes the records. Never return report text, identifiers or diagnostics.
            reports = ReportCounts(BugReportService.Default.Store.ListRecent(20));
        }
        catch (Exception) { /* Unavailable diagnostics must not leak IO errors or block the stop control. */ }
        return new { Areas = areas, Reports = reports, ActiveMods = activeMods };
    }

    internal sealed record Frequency(ushort Opcode, long Count);
    internal Frequency[] Top()
    {
        lock (_gate)
        {
            if (_bank is not { } bank) return [];
            var rows = new List<Frequency>();
            for (int i = 0; i < bank.Counts.Length; ++i)
            {
                long count = Volatile.Read(ref bank.Counts[i]);
                if (count > 0) rows.Add(new((ushort)i, count));
            }
            return rows.OrderByDescending(x => x.Count).Take(32).ToArray();
        }
    }

    public object Read()
    {
        lock (_gate)
        {
            long now = Environment.TickCount64;
            if (_overview == null || now >= _refreshAt)
            {
                _overview = Overview();
                _refreshAt = now + 1500;
            }
            return new { Ok = true, Enabled = _bank != null, Opcodes = Top(), Overview = _overview };
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            SetEnabled(false);
            _disposed = true;
            _overview = null;
        }
    }
}

public sealed partial class WebEditorServer
{
    readonly LiveOps _ops = new();

    async Task<bool> TryHandleLiveOpsAsync(StudioHttpContext ctx, string method, string path)
    {
        if (path is not ("/api/admin/ops" or "/api/admin/ops/start" or "/api/admin/ops/stop")) return false;
        bool read = path == "/api/admin/ops";
        if (!IsLocalRequest(ctx) || !read && ctx.Request.Headers["X-BS-Ops"] != "1")
            await WriteJsonAsync(ctx, 403, new { Ok = false, Code = "local_only" });
        else if (method != (read ? "GET" : "POST"))
            await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method" });
        else
        {
            if (!read) _ops.SetEnabled(path == "/api/admin/ops/start");
            await WriteJsonAsync(ctx, 200, _ops.Read());
        }
        return true;
    }
}
