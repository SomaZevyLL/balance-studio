namespace BalanceStudio;

/// <summary>
/// Intercepts client chat/slash commands (C->S 0x0015) via GameEvents.ClientMessage,
/// which runs BEFORE ChatModule (ModuleRank), Client.DispatchCommandAsync, and ChatCommands.RunAsync.
/// </summary>
public sealed class AccessHooks : IDisposable
{
    readonly AccessControl _access;
    readonly Action<string> _log;
    IDisposable? _sub;

    internal Func<Player, string, Task>? TellOverride { get; set; }
    internal Func<Player, string, CommandCheckResult>? EvaluateOverride { get; set; }

    public AccessHooks(AccessControl access, Action<string> log)
    {
        _access = access;
        _log = log;
    }

    public void Register(string ownerId)
    {
        Interlocked.Exchange(ref _sub, GameEvents.ClientMessage.Add(ownerId, OnClientMessageAsync))?.Dispose();
    }

    async Task<bool> OnClientMessageAsync(ClientMessage msg)
    {
        if (string.IsNullOrWhiteSpace(msg.Text))
            return false;

        string trimmed = msg.Text.TrimStart();
        if (!trimmed.StartsWith('/'))
            return false;

        string extracted = AccessControl.ExtractCommandName(trimmed);
        CommandCheckResult result;
        try
        {
            result = EvaluateOverride is not null
                ? EvaluateOverride(msg.Player, trimmed)
                : _access.EvaluateCommand(msg.Player, trimmed);
        }
        catch (Exception ex)
        {
            SafeLog($"[access] ERROR evaluating command '/{extracted}': {ex.Message}");
            return ShouldFailClosedOnError(extracted);
        }

        if (result.Allowed)
            return false;

        try
        {
            bool ru = InGameText.Normalize(_access.Current.InGameLanguage) == "ru";
            string notice = result.Reason is "respec_disabled" or "bug_disabled"
                ? InGameText.L(ru,
                    $"[balance-studio] Команда /{result.CommandName} отключена в настройках сервера.",
                    $"[balance-studio] Command /{result.CommandName} is disabled in server settings.")
                : InGameText.L(ru,
                    $"[balance-studio] Команда /{result.CommandName} недоступна для обычных игроков.",
                    $"[balance-studio] Command /{result.CommandName} is restricted to server admins.");
            if (TellOverride is not null)
                await TellOverride(msg.Player, notice);
            else
                await Program.PlayerOf(msg.Player).Tell(notice);
        }
        catch (Exception ex)
        {
            SafeLog($"[access] WARN failed to send denial notice for '/{result.CommandName}': {ex.Message}");
        }
        return true;
    }

    bool ShouldFailClosedOnError(string cmd)
    {
        if (string.IsNullOrEmpty(cmd))
            return false;
        try
        {
            var cfg = _access.Current;
            if (_access.IsFailClosed)
                return true;
            if (cmd == "bug" && cfg.BugCommandAccess != "firewall") return true;
            if (AccessControl.IsStudioAdminCommand(cmd) || AccessControl.IsRespecCommand(cmd))
                return true;
            if (cfg.CommandFirewallEnabled && AccessControl.IsProtectedCoreDevCommand(cmd))
                return true;
            return cfg.CommandFirewallEnabled && !cfg.EmptyAdminsSafetyActive;
        }
        catch
        {
            return cmd == "bug" || AccessControl.IsProtectedCoreDevCommand(cmd)
                || AccessControl.IsStudioAdminCommand(cmd)
                || AccessControl.IsRespecCommand(cmd);
        }
    }

    void SafeLog(string line)
    {
        try { _log(line); } catch { }
    }

    public void Dispose()
    {
        Interlocked.Exchange(ref _sub, null)?.Dispose();
    }
}
