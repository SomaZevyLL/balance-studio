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

    public AccessHooks(AccessControl access, Action<string> log)
    {
        _access = access;
        _log = log;
    }

    public void Register(string ownerId)
    {
        _sub = GameEvents.ClientMessage.Add(ownerId, OnClientMessageAsync);
    }

    async Task<bool> OnClientMessageAsync(ClientMessage msg)
    {
        if (string.IsNullOrWhiteSpace(msg.Text))
            return false;

        string trimmed = msg.Text.TrimStart();
        if (!trimmed.StartsWith('/'))
            return false;

        var result = _access.EvaluateCommand(msg.Player, trimmed);
        if (result.Allowed)
            return false;

        bool ru = InGameText.Normalize(_access.Current.InGameLanguage) == "ru";
        string notice = result.Reason == "respec_disabled"
            ? InGameText.L(ru,
                $"[balance-studio] Команда /{result.CommandName} отключена в настройках сервера.",
                $"[balance-studio] Command /{result.CommandName} is disabled in server settings.")
            : InGameText.L(ru,
                $"[balance-studio] Команда /{result.CommandName} недоступна для обычных игроков.",
                $"[balance-studio] Command /{result.CommandName} is restricted to server admins.");
        await Program.PlayerOf(msg.Player).Tell(notice);
        return true;
    }

    public void Dispose()
    {
        _sub?.Dispose();
        _sub = null;
    }
}
