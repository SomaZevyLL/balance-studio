using System.Reflection;
using Progression = GameServer.Core.World.Progression;

namespace BalanceStudio;

internal sealed class SandboxQuickTools(BalanceStudioState state, AccessControl access, Func<bool>? active = null)
{
    const string Reason = "balance-studio sandbox";

    internal async Task<string> Run(string character, string action, int value, string? god, Player? expected = null)
    {
        var cfg = state.Current.EffectiveSandbox;
        string code = "unavailable";
        try
        {
            if (!cfg.ToolsEnabled) return code = "disabled";
            if (SandboxConfig.ToolsConflict) return code = "conflict";
            if (!cfg.AdminOnly || !cfg.Complete || !access.IsAdminAccount(cfg.Account)) return code = "isolation";
            if (action is "rename" or "RenameCharacter") return code = "rename_blocked";
            if (string.IsNullOrWhiteSpace(character) || character.Length > 128 || character.Any(char.IsControl))
                return code = "invalid_request";

            var target = new InspectEngine.Target(cfg.Account, cfg.League, AccountStash.Key(cfg.Account, cfg.League));
            var online = StashAdminService.GetOnlinePlayers()
                .Where(p => p.Character.Name == character && target.Matches(p)).Take(2).ToArray();
            if (online.Length == 0) return code = "offline";
            if (online.Length != 1 || (expected != null && !ReferenceEquals(expected, online[0]))) return code = "changed";
            var player = online[0];
            var frames = player.Frames;
            var area = frames.Area;
            var instance = player.Instance;
            var acl = access.Current;
            uint ticket = player.Ticket;
            if (!frames.Running || area == null || ticket == 0 || player.Character.Id is not Guid id
                || !SandboxGuard.AllowsTools(cfg, access, player)) return code = "isolation";

            bool Current() => active?.Invoke() != false && ReferenceEquals(state.Current.EffectiveSandbox, cfg)
                && ReferenceEquals(acl, access.Current)
                && ReferenceEquals(frames, player.Frames) && frames.Running && ReferenceEquals(area, frames.Area)
                && area.Owned && ReferenceEquals(instance, player.Instance) && Game.CurrentGameWork
                && player.HasClient && player.Connection.PlayerSent && player.Ticket == ticket
                && player.Character.Id == id && player.Character.Name == character && target.Matches(player)
                && player.Trade == null && player.Sale == null && player.Shop == null
                && SkipCampaignService.CanApply(player) && StashCommandsEngine.OutsideTransaction()
                && SandboxGuard.AllowsTools(cfg, access, player);

            code = await frames.Run(async () =>
            {
                // Run may fall back to an off-frame worker during an area handoff.
                if (!Current() || !LoadedStash(target.Key)) return "changed";
                var world = Program.WorldOf(player);
                if (action == "pantheon" && player.Character.QuestGate.CurrentCount != 1) return "changed";
                if (action == "pantheon" && PantheonCatalog.Default?.ById(god) is { } entry && ValidGod(entry)
                    && !AccountSafe(player, entry.UnlockFlag, 0)) return "account_progress";
                if (action != "level")
                    return await Apply(world, player.Pools.Level, action, value, god, Current,
                        () => Save(character, cfg, Current));

                string result = await Raise(player, world, id, value, Current);
                // SetCharacterLevel logs an Auth failure but still returns true.
                if (result == "ok" && (!Current() || SaveStateService.Accounts().GetCharacter(id)?.Level != value))
                    return "changed";
                return result;
            });
            return code;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[balance-studio] Sandbox action failed ({ex.GetType().Name} in {ex.TargetSite?.Name}).");
            return code = "unavailable";
        }
        finally
        {
            access.RecordLogRaw(cfg.Account, character, "sandbox." + action, code == "ok" ? "admin" : "blocked",
                action == "pantheon" && code == "ok" ? $"{code} {god}" : $"{code} {value}");
        }
    }

    // Use the same reentrant gate as RecordExperienceGain and SetCharacterLevel.
    // The synchronous part of SetLevelAsync commits XP before its first await.
    static Task<string> Raise(Player p, IPlayerWorld world, Guid id, int value, Func<bool> admit)
    {
        lock (Game.LevelUpdatesFor(p).Gate)
        {
            if (CharacterSaves.Experience(Program.CharacterName(p)) is not uint xp) return Task.FromResult("changed");
            int current = Progression.LevelFor(xp, CharacterStats.LevelStarts);
            if (value < current) return Task.FromResult("level_down");
            uint target = CharacterStats.ExperienceFor(value);
            if (value <= current || value > Progression.MaxLevel || value > CharacterStats.LevelStarts.Count
                || target <= xp || Progression.LevelFor(target, CharacterStats.LevelStarts) != value)
                return Task.FromResult("invalid_request");
            if (current != p.Pools.Level || current != Progression.LevelFor(p.Character.Experience, CharacterStats.LevelStarts)
                || current != SaveStateService.Accounts().GetCharacter(id)?.Level)
                return Task.FromResult("changed");
            if (!AccountSafe(p, null, value)) return Task.FromResult("account_progress");
            return Apply(world, current, "level", value, null, admit, () => false);
        }
    }

    // Game.AwardAchievementItemCore persists milestones in the account-wide Standard
    // stash. Only proceed if the native callbacks cannot add a missing achievement.
    internal static bool AccountSafe(Player p, string? pantheonFlag, int level)
    {
        if (pantheonFlag == null && level < 60) return true;
        if (p.Character.Account is not { Length: > 0 } account || !LoadedStash(account)) return false;
        var earned = Game.CompletedAchievementItems(p);
        if (pantheonFlag != null)
            return earned.Contains("SlayAGod") && (pantheonFlag != "a8q23-KilledBosses" || earned.Contains("KillLunarisSolaris"));
        return earned.Contains("Level60") && (level < 70 || earned.Contains("Level70"))
            && (level < 80 || earned.Contains("Level80")) && (level < 90 || earned.Contains("Level90"));
    }

    // Cold AccountStash.For may create or repair tabs, even for an apparent read.
    static bool LoadedStash(string key) =>
        typeof(AccountStash).GetField("ByAccount", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null)
            is System.Collections.Concurrent.ConcurrentDictionary<string, AccountStash> loaded && loaded.ContainsKey(key);

    internal static bool ValidGod(PantheonCatalog.God? god) =>
        god is { Disabled: false, Row: >= 0 and < byte.MaxValue } && !string.IsNullOrWhiteSpace(god.Id)
        && !string.IsNullOrWhiteSpace(god.UnlockFlag) && god.UnlockFlag != "NEVER_SET";

    internal static async Task<string> Apply(IPlayerWorld world, int currentLevel, string action, int value,
        string? god, Func<bool> admit, Func<bool> save)
    {
        if (!admit()) return "isolation";
        switch (action)
        {
            case "rename" or "RenameCharacter": return "rename_blocked";
            case "level":
                if (value < currentLevel) return "level_down";
                if (currentLevel is < 1 or > 100 || value > 100 || value == currentLevel) return "invalid_request";
                return await world.SetLevelAsync(value, Reason) ? "ok" : "changed";
            case "gold":
                if (value is < 1 or > 2_000_000_000) return "invalid_request";
                long target = (long)world.Gold + value;
                if (target > uint.MaxValue) return "invalid_request";
                return await world.AddGoldAsync(value, Reason) == target ? "ok" : "changed";
            case "refund":
                if (value is < 1 or > 500 || value <= world.RefundPoints) return "invalid_request";
                return await world.SetRefundPointsAsync((ushort)value) == value ? "ok" : "changed";
            case "pantheon":
                var catalog = PantheonCatalog.Default;
                var entry = catalog?.ById(god);
                if (entry == null || !ValidGod(entry) || catalog!.ByWire(entry.Wire) != entry
                    || catalog.Gods.Count(g => g.Id == entry.Id) != 1) return "invalid_pantheon";
                await world.SetQuestFlagsAsync([entry.UnlockFlag!], on: true);
                return "ok";
            case "waypoints":
                await world.GrantWaypointsAsync(SkipCampaignService.ResolveAllCampaignWaypoints(), Reason);
                return "ok";
            case "refresh":
                await world.RefreshStats();
                return "ok";
            case "save": return save() ? "ok" : "save_global";
            default: return "invalid_request";
        }
    }

    // Program.SaveUnsavedProgressNow flushes every player and every module.
    // FlushSession also expands to all dirty entries of the account, including
    // the bare account key. Inspect the exact owner maps under the save lock,
    // as SaveStateService does. Never open a fallback stash to probe it.
    internal static bool CanFlush(string character, string account, string league)
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        string key = AccountStash.Key(account, league);
        string guild = "guild:" + key;
        if (typeof(Saves).GetField("_characterOwners", flags)?.GetValue(null) is not Dictionary<string, string> owners
            || typeof(Saves).GetField("_stashOwners", flags)?.GetValue(null) is not Dictionary<string, string> stashes
            || !StashAdminService.PersonalKey(account, key, league) || key == account
            || owners.GetValueOrDefault(character) != account || stashes.GetValueOrDefault(key) != account
            || stashes.GetValueOrDefault(account) != account || stashes.GetValueOrDefault(guild) != account
            || owners.Any(kv => kv.Value.Equals(account, StringComparison.OrdinalIgnoreCase) && kv.Key != character)
            || stashes.Any(kv => kv.Value.Equals(account, StringComparison.OrdinalIgnoreCase)
                && kv.Key != account && kv.Key != key && kv.Key != guild)
            || (!character.Equals(account, StringComparison.OrdinalIgnoreCase) && (owners.ContainsKey(account)
                || typeof(Saves).GetMethod("HasDirtyCharacter", flags)?.Invoke(null, [account]) is not false))) return false;
        foreach (string method in new[] { "HasDirtyStashHeader", "HasDirtyStashTab" })
        {
            var predicate = typeof(Saves).GetMethod(method, flags);
            if (predicate == null || predicate.Invoke(null, [account]) is not false || predicate.Invoke(null, [guild]) is not false)
                return false;
        }
        // A checkpoint must not flush pending writes on unrelated personal pages.
        return typeof(Saves).GetMethod("HasDirtyStashTab", flags)?.Invoke(null, [key]) is false;
    }

    internal static bool Save(string character, SandboxConfig cfg, Func<bool> admit)
    {
        if (!cfg.ToolsEnabled || !cfg.AdminOnly || !admit()) return false;
        var accounts = SaveStateService.Accounts();
        string key = AccountStash.Key(cfg.Account, cfg.League);
        if (accounts.FindAccount(key) != null || accounts.FindAccount("guild:" + key) != null
            || (accounts.FindCharacter(cfg.Account) is { } collision && collision.Name != character)
            || PlayerInventories.Current(character) is not { } items) return false;
        bool Safe() => CanFlush(character, cfg.Account, cfg.League);
        if (!Saves.Atomically(Safe) || !admit()) return false;
        CharacterSaves.SaveExperience(character);
        items.SaveUnsaved();
        if (!admit() || !ReferenceEquals(items, PlayerInventories.Current(character))) return false;
        return Saves.Atomically(() =>
        {
            if (!Safe()) return false;
            Saves.FlushSession(character, cfg.Account, cfg.League);
            return true;
        });
    }
}
