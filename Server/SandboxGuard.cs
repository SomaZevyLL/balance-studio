using GameServer.Core.Accounts;

namespace BalanceStudio;

internal static class SandboxGuard
{
    // LoginServerSession rejects migration to Void. SSF alone would permit a manual exit.
    internal static bool Isolated(LeagueCatalog catalog, string name) =>
        catalog.Errors.Count == 0 && catalog.FindLoaded(name) is
        {
            Private: true, Ssf: true, IsMain: true, Disabled: false, Ended: false,
            Parent: HardcoreDeathRules.VoidLeague, Hardcore: false, Form: null, DeathLeague: null,
            SsfParent: "", FormParent: "", HardcoreParent: ""
        } league && name == league.Name && league.Base == name && !string.IsNullOrWhiteSpace(league.Password)
        && !catalog.Loaded.Any(l => name.Equals(l.Parent, StringComparison.OrdinalIgnoreCase)
            || name.Equals(l.EntryOf, StringComparison.OrdinalIgnoreCase));

    internal static string Inspect(SandboxConfig cfg, AccessControl access, LeagueCatalog catalog,
        IAccountStore accounts, Player? player = null)
    {
        if (!cfg.Complete || !Isolated(catalog, cfg.League)) return "isolation";
        if (!access.IsAdminAccount(cfg.Account) || accounts.FindAccount(cfg.Account) is not { } owner
            || owner.Name != cfg.Account || owner.Id == Guid.Empty || accounts.GetAccount(owner.Id)?.Name != owner.Name)
            return "account";
        var roster = accounts.CharactersOf(owner.Id);
        if (roster.Count == 0 || roster.Any(c => c.League != cfg.League || c.AccountId != owner.Id
            || c.Id == Guid.Empty || string.IsNullOrWhiteSpace(c.Name) || c.HardcoreDeath != null)) return "account";
        if (player != null && (!access.IsAdmin(player) || player.Closed || player.LeavingArea
            || player.GuildStashOpen || player.TradeStashOpen || !Program.InGame.ContainsKey(player)
            || player.LeagueModule?.Id != cfg.League || !player.Character.Ssf || player.Character.Hardcore
            || player.Character.LeagueForm != null || player.PendingTransfer != null
            || player.Character.Account != owner.Name || player.Character.League != cfg.League
            || !roster.Any(c => c.Id == player.Character.Id && c.Name == player.Character.Name)
            || accounts.FindCharacter(player.Character.Name!)?.Id != player.Character.Id)) return "isolation";

        string key = AccountStash.Key(owner.Name, cfg.League);
        if (!StashAdminService.PersonalKey(owner.Name, key, cfg.League)
            || Saves.LoadStash(key) is not { } header) return "tabs";
        var published = StashAdminService.PublicTabs(header);
        foreach (int id in cfg.TabIds)
            if (id >= header.Tabs.Count || published.Contains(id) || !SandboxWithdraw.AllowedTab(header.Tabs[id]))
                return "tabs";
        return "ready";
    }

    internal static string Status(SandboxConfig cfg, AccessControl access, Player? player = null)
    {
        try { return Inspect(cfg, access, LeagueCatalog.Startup, SaveStateService.Accounts(), player); }
        catch (Exception) { return "unavailable"; }
    }

    internal static bool AllowsTools(SandboxConfig cfg, AccessControl access, Player player) =>
        cfg.ToolsEnabled && !SandboxConfig.ToolsConflict && access.IsAdmin(player)
        && player.Character.Account == cfg.Account && player.Character.League == cfg.League
        && Status(cfg, access, player) == "ready";

    internal static bool Allows(SandboxConfig cfg, AccessControl access, Player player) =>
        cfg.Enabled && !SandboxConfig.WithdrawConflict && access.IsAdmin(player)
        && player.Character.Account == cfg.Account && player.Character.League == cfg.League
        && Status(cfg, access, player) == "ready";
}
