using GameServer.Core.Accounts;

namespace BalanceStudio;

// ClientTables, SystemSettings.Default and ExchangeRateStore.Options are shared
// across league runtimes in this process, even without our per-league hooks.
internal static class ProcessSettingsScope
{
    internal static string[] Names() => LeagueCatalog.Startup.Loaded.Select(l => l.Name)
        .Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase)
        .Order(StringComparer.OrdinalIgnoreCase).ToArray();

    internal static string Text(bool ru)
    {
        var names = Names();
        var text = ru ? "Весь процесс · все лиги сервера, включая лиги без Balance Studio"
            : "Process-wide · all server leagues, including those without Balance Studio";
        if (names.Length == 0) return text;
        return text + " · " + string.Join(", ", names.Select((n, i) => ru ? n : PatchNotes.EnglishLabel(n, $"League #{i + 1}")));
    }

    internal static object Labels() => new { Ru = Text(true), En = Text(false) };
}
