using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record ConsoleOnlinePlayer(string Name, string Account, string Location);

public sealed record ConsoleCommandInfo(
    string Name,
    string Usage,
    string ShortUsage,
    string Description,
    string[] Arguments,
    string[] Subcommands,
    string[][] Choices);

public sealed record ConsoleMeta(
    string? SelectedPlayer,
    IReadOnlyList<ConsoleOnlinePlayer> Players,
    IReadOnlyList<ConsoleCommandInfo> Commands);

public sealed record ConsoleCompletion(string Value, string Detail);

public sealed record ConsoleExecuteRequest
{
    public string? Player { get; init; }
    public string? Command { get; init; }
    public bool EchoToChat { get; init; } = true;
}

public sealed record ConsoleExecuteResult(bool Ok, string Command, string Player, string[] Lines, string? Error, string? Code = null);

/// <summary>
/// Web console for the server's chat commands: lists online players and commands, completes arguments
/// (area / monster / item / ...) and runs a command line on behalf of an online player, capturing its replies.
/// Uses only public Gateway APIs; nothing in src/ or Modules/Core/ is touched.
/// </summary>
public sealed class ConsoleCommandService
{
    static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);
    static readonly TimeSpan LockWait = TimeSpan.FromSeconds(10);
    public const int MaxLimit = 100;

    /// <summary>Completion kinds the Gateway can list (Program.CompletionValues) plus the online players.</summary>
    public static readonly string[] Kinds = ["area", "monster", "item", "gem", "stat", "npc", "quest_flag", "player"];

    static bool GameOnly(string name) =>
        name.Equals("spectres", StringComparison.OrdinalIgnoreCase) || StashCommandsEngine.IsGameOnly(name);

    static readonly HashSet<string> BuiltinCommands = new(StringComparer.OrdinalIgnoreCase)
    {
        "module", "module_reload", "mod", "mod_reload", "mod_enable", "mod_disable", "reload", "lastpackets",
    };

    // Single bracketed words that are placeholders, not literal sub-commands ("/lastpackets [n]").
    static readonly HashSet<string> Placeholders = new(StringComparer.OrdinalIgnoreCase)
    {
        "n", "x", "y", "id", "ids", "count", "page", "name", "league", "account", "type", "level", "amount", "value",
        "num", "number", "seed", "tier", "player", "quantity", "qty", "rarity", "mod", "args", "text", "query", "line",
        "index", "time", "seconds", "min", "max", "area", "monster", "item", "gem", "stat", "npc", "flag", "pos",
    };

    sealed record CacheEntry(DateTime AtUtc, List<ConsoleCompletion> Items);

    readonly ConcurrentDictionary<string, CacheEntry> _cache = new(StringComparer.OrdinalIgnoreCase);
    readonly ConditionalWeakTable<Player, SemaphoreSlim> _locks = new();
    readonly AccessControl _access;
    readonly Action<string> _log;

    public ConsoleCommandService(AccessControl access, Action<string> log)
    {
        _access = access;
        _log = log;
    }

    // ---- meta ----------------------------------------------------------------------------------------

    public static List<ConsoleOnlinePlayer> OnlinePlayers()
    {
        var list = new List<ConsoleOnlinePlayer>();
        foreach (var p in StashAdminService.GetOnlinePlayers())
        {
            try
            {
                string name = Program.CharacterName(p);
                if (string.IsNullOrWhiteSpace(name)) continue;
                string area = "";
                try { area = p.Layout?.Id ?? ""; } catch { }
                list.Add(new ConsoleOnlinePlayer(name, PlayerTelemetryService.AccountOf(p), area));
            }
            catch { }
        }
        return [.. list.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)];
    }

    static Player? FindPlayer(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        name = name.Trim();
        foreach (var p in StashAdminService.GetOnlinePlayers())
        {
            try
            {
                if (string.Equals(Program.CharacterName(p), name, StringComparison.OrdinalIgnoreCase)) return p;
            }
            catch { }
        }
        return null;
    }

    public ConsoleMeta GetMeta(string? playerName)
    {
        var players = OnlinePlayers();
        var selected = FindPlayer(playerName);

        IEnumerable<(string Name, string Usage, string[] Arguments)> usages;
        try { usages = selected is not null ? Program.Commands(selected).Usages.ToList() : Program.CommandUsages().ToList(); }
        catch (Exception ex)
        {
            _log($"console: command list failed: {ex.Message}");
            usages = [];
        }

        var commands = usages.Where(u => !GameOnly(u.Name))
            .Select(u => BuildInfo(u.Name, u.Usage, u.Arguments)).ToList();
        return new ConsoleMeta(selected is null ? null : Program.CharacterName(selected), players, commands);
    }

    internal static ConsoleCommandInfo BuildInfo(string name, string usage, string[] arguments)
    {
        string shortUsage = ShortUsage(usage);
        string description = "";
        int cut = CutIndex(usage);
        if (cut >= 0)
        {
            description = usage[(cut + 1)..].Trim();
            // " (explanation)" / " — explanation"
            if (description.StartsWith('(') || description.StartsWith('—')) description = description.TrimStart('(', '—', ' ');
            if (description.EndsWith(')')) description = description[..^1];
            description = description.Trim();
        }

        var choices = ParseChoices(shortUsage);
        string[] subs = choices.Length > 0 ? choices[0] : [];
        return new ConsoleCommandInfo(name, usage, shortUsage, description, arguments ?? [], subs, choices);
    }

    static int CutIndex(string usage)
    {
        int a = usage.IndexOf(" (", StringComparison.Ordinal);
        int b = usage.IndexOf(" — ", StringComparison.Ordinal);
        if (a < 0) return b < 0 ? -1 : b + 2;
        if (b < 0) return a + 1;
        return Math.Min(a + 1, b + 2);
    }

    static string ShortUsage(string usage)
    {
        int a = usage.IndexOf(" (", StringComparison.Ordinal);
        int b = usage.IndexOf(" — ", StringComparison.Ordinal);
        int cut = a < 0 ? b : b < 0 ? a : Math.Min(a, b);
        return (cut >= 0 ? usage[..cut] : usage).TrimEnd();
    }

    /// <summary>Per-argument literal choices from a short usage: "/item give|tab" or "/idols [rescue]".</summary>
    static string[][] ParseChoices(string shortUsage)
    {
        var tokens = System.Text.RegularExpressions.Regex.Replace(shortUsage, @"\s*\|\s*", "|")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var result = new List<string[]>();
        for (int i = 1; i < tokens.Length; i++)
        {
            string tok = tokens[i];
            bool angle = tok.StartsWith('<') || tok.StartsWith("[<");
            string core = tok.Trim('[', ']', '<', '>', '(', ')');
            string[] opts = [];
            if (core.Length > 0 && !core.Contains("..."))
            {
                if (core.Contains('|'))
                {
                    opts = [.. core.Split('|', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim('[', ']', '<', '>', '(', ')'))
                        .Where(s => s.Length > 0 && s.All(c => char.IsLetterOrDigit(c) || c is '_' or '-'))
                        .Distinct(StringComparer.OrdinalIgnoreCase)];
                }
                else if (!angle && tok.StartsWith('[') && core.All(c => char.IsLetter(c) || c == '_') && core.Length >= 3
                    && !Placeholders.Contains(core))
                {
                    opts = [core];
                }
            }
            result.Add(opts);
        }
        // trim trailing empties
        while (result.Count > 0 && result[^1].Length == 0) result.RemoveAt(result.Count - 1);
        return [.. result];
    }

    // ---- completion ----------------------------------------------------------------------------------

    public IReadOnlyList<ConsoleCompletion> Complete(string? kind, string? query, int limit)
    {
        kind = (kind ?? "").Trim().ToLowerInvariant();
        limit = Math.Clamp(limit <= 0 ? 25 : limit, 1, MaxLimit);
        query = (query ?? "").Trim();

        List<ConsoleCompletion> source;
        if (kind == "player")
            source = [.. OnlinePlayers().Select(p => new ConsoleCompletion(p.Name, $"{p.Account} · {p.Location}"))];
        else if (Array.IndexOf(Kinds, kind) >= 0)
            source = Values(kind);
        else
            return [];

        if (query.Length == 0) return [.. source.Take(limit)];

        var scored = new List<(int Score, ConsoleCompletion Item)>();
        foreach (var item in source)
        {
            int score;
            if (item.Value.StartsWith(query, StringComparison.OrdinalIgnoreCase)) score = 0;
            else if (item.Value.Contains(query, StringComparison.OrdinalIgnoreCase)) score = 1;
            else if (item.Detail.StartsWith(query, StringComparison.OrdinalIgnoreCase)) score = 2;
            else if (item.Detail.Contains(query, StringComparison.OrdinalIgnoreCase)) score = 3;
            else continue;
            scored.Add((score, item));
        }
        return [.. scored.OrderBy(s => s.Score).ThenBy(s => s.Item.Value.Length).Take(limit).Select(s => s.Item)];
    }

    List<ConsoleCompletion> Values(string kind)
    {
        if (_cache.TryGetValue(kind, out var hit) && DateTime.UtcNow - hit.AtUtc < CacheTtl)
            return hit.Items;

        var items = new List<ConsoleCompletion>();
        try
        {
            if (Program.GameLogicOrNull?.CompletionValues(kind) is { } values)
                foreach (var (value, detail) in values)
                    if (!string.IsNullOrEmpty(value)) items.Add(new ConsoleCompletion(value, detail ?? ""));
        }
        catch (Exception ex)
        {
            _log($"console: completion '{kind}' failed: {ex.Message}");
        }
        // An empty list (game logic not loaded yet) is not cached for long: next request retries.
        if (items.Count > 0) _cache[kind] = new CacheEntry(DateTime.UtcNow, items);
        return items;
    }

    public void ClearCache() => _cache.Clear();

    // ---- execute -------------------------------------------------------------------------------------

    internal sealed class ReplyCapture
    {
        readonly AsyncLocal<bool> _ours = new();
        readonly List<string> _lines = new();
        bool _closed;

        internal void Start() => _ours.Value = true;

        internal bool TryCapture(string text)
        {
            if (!_ours.Value) return false;
            lock (_lines)
            {
                if (_closed) return false;
                _lines.AddRange(text.Split('\n'));
                return true;
            }
        }

        internal void Stop()
        {
            _ours.Value = false;
            lock (_lines) _closed = true;
        }

        internal string[] Output() { lock (_lines) return Trim(_lines); }
    }

    public async Task<ConsoleExecuteResult> ExecuteAsync(ConsoleExecuteRequest req)
    {
        string line = (req.Command ?? "").Trim();
        string playerName = (req.Player ?? "").Trim();
        if (!line.StartsWith('/')) line = "/" + line;
        string name = AccessControl.ExtractCommandName(line);
        if (name.Length == 0 || line.Length > 2048 || line.Any(char.IsControl))
            return new(false, line, playerName, [], "Enter a single command.", "console_invalid");

        if (GameOnly(name))
            return new(false, line, playerName, [], "Run this command in game.", "console_blocked");
        var player = FindPlayer(playerName);
        if (player is null || player.Closed)
            return new(false, line, playerName, [], "Player is not online.", "console_offline");
        playerName = Program.CharacterName(player);

        var gate = _locks.GetValue(player, static _ => new SemaphoreSlim(1, 1));
        if (!await gate.WaitAsync(LockWait))
            return new(false, line, playerName, [], "Another command is still running for this player.", "console_busy");

        var capture = new ReplyCapture();
        string? error = null;
        bool ok = true;
        var previous = player.Commands;
        ChatCommands? captured = null;
        try
        {
            if (player.Closed || player.LeavingArea || !ReferenceEquals(player, FindPlayer(playerName)))
                return new(false, line, playerName, [], "Player is not online.", "console_offline");
            if (!_access.EvaluateCommand(player, line).Allowed)
                return new(false, line, playerName, [], "Command blocked by the command firewall.", "console_blocked");

            // Raw wire of this connection: echo to the in-game chat and Send go through it.
            var real = Program.Commands(player);
            captured = new ChatCommands
            {
                Send = real.Send,
                Reply = async text =>
                {
                    bool ours = capture.TryCapture(text ?? "");
                    // An unrelated chat reply on this player belongs to the game, even with console echo off.
                    if ((!ours || req.EchoToChat) && !player.Closed) await real.Reply(text ?? "");
                },
            };
            GameEvents.RunCommandsBuilding(player, captured);

            player.Commands = captured;
            capture.Start();
            if (Client.IsCommand(line))
            {
                ok = await Client.DispatchCommandAsync(player, line);
                if (!ok) error = "Command was not handled.";
            }
            else if (BuiltinCommands.Contains(name))
            {
                // Gateway built-ins live only in Program.Commands(player); their replies go to player.Commands (= captured).
                ok = await real.RunAsync(line);
            }
            else if (name.Equals("commands", StringComparison.OrdinalIgnoreCase) || name.Equals("com", StringComparison.OrdinalIgnoreCase))
            {
                // The captured table holds only module/mod commands: list from the full one, reply through captured.
                string[] parts = line[1..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                string text = parts.Length < 2 ? real.List(1) : int.TryParse(parts[1], out int page) ? real.List(page) : real.Lookup(parts[1]);
                await captured.Reply(text);
            }
            else
            {
                ok = await captured.RunAsync(line);
            }
        }
        catch (Exception ex)
        {
            ok = false;
            error = ex.Message;
            _log($"console: '/{name}' as {playerName} failed: {ex.GetType().Name}");
        }
        finally
        {
            capture.Stop();
            // Restore only what we replaced; a reload meanwhile may already have emptied the table.
            // Another in-game command or hot reload can replace the dispatcher during await.
            if (captured is not null && ReferenceEquals(player.Commands, captured)) player.Commands = previous;
            gate.Release();
        }

        string[] output = capture.Output();
        if (!ok && error is null && output.Length > 0 && output.Any(l => l.StartsWith("Unknown command", StringComparison.Ordinal)))
            error = output.First(l => l.StartsWith("Unknown command", StringComparison.Ordinal));
        else if (!ok && error is null)
            error = "Command failed.";
        bool unknown = error?.StartsWith("Unknown command", StringComparison.Ordinal) == true;
        _log($"console: {playerName}: /{name} -> {(ok ? "ok" : "failed")}");
        return new(ok, line, playerName, output, error, ok ? null : unknown ? "console_unknown" : "console_failed");
    }

    static string[] Trim(List<string> lines)
    {
        int start = 0, end = lines.Count;
        while (start < end && string.IsNullOrWhiteSpace(lines[start])) start++;
        while (end > start && string.IsNullOrWhiteSpace(lines[end - 1])) end--;
        return [.. lines.Skip(start).Take(end - start).Select(l => l.TrimEnd('\r'))];
    }
}
