using GameServer.Core.Accounts;
using GameServer.Core.World;

namespace BalanceStudio;

internal static class SandboxRoster
{
    internal sealed record Row(string Name, string Class, string Ascendancy, bool Taken);

    internal sealed record Plan(string Code, int Limit, int Used, int Free, int PassivePoints, int AscendancyPoints, Row[] Rows)
    {
        public bool Fits => Code == "ok" && Rows.Length > 0 && Rows.Length <= Free && !Rows.Any(r => r.Taken);
    }

    static Plan Refuse(string code) => new(code, 0, 0, 0, 0, 0, []);

    // The caller has authenticated the owner and checked SandboxGuard. Only a projection:
    // AddCharacter would bypass Auth's slot lock and its asynchronous creation effects.
    internal static Plan Preview(SandboxConfig cfg, TreeMultipliersConfig points, string prefix, int level, string? ascendancy)
    {
        if (!cfg.Complete || prefix is not { Length: >= 3 and <= 8 } || !prefix.All(char.IsAsciiLetter)
            || level < 1 || level > Progression.MaxLevel || ascendancy?.Length > 64) return Refuse("invalid_request");
        try
        {
            if (!Saves.IsOpen || Game.Ascendancies is not { Loaded: true, GraphLoaded: true } catalog
                || Game.AscendancyRules is not { } rules) return Refuse("unavailable");
            var choices = catalog.Definitions.Where(d => d.Identity.Family == AscendancyFamily.Normal)
                .OrderBy(d => d.BaseClass).ThenBy(d => d.ClassNo).ToArray();
            if (choices.Length == 0 || choices.Any(d => !Enum.IsDefined((CharacterClass)d.BaseClass)
                || string.IsNullOrWhiteSpace(d.Identity.Id) || string.IsNullOrWhiteSpace(d.Name))) return Refuse("unavailable");
            if (!string.IsNullOrEmpty(ascendancy))
            {
                choices = choices.Where(d => d.Name.Equals(ascendancy, StringComparison.OrdinalIgnoreCase)
                    || d.Identity.Id.Equals(ascendancy, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (choices.Length != 1) return Refuse("invalid_request");
            }

            // Level points already include the coordinator's 06 layer. No campaign flags,
            // books or extra points are inferred from a character's requested level.
            int perLevel = Progression.PassivePointsPerLevel;
            var target = points.Enabled ? TreeMultipliersConfig.Normalize(points) : TreeMultipliersConfig.Default;
            var awards = SkipCampaignService.ResolveAscendancyAwardKeys(8);
            int earned = awards.Sum(a => TreeMultipliersEngine.PreviewAward(a, 2, target.Ascendancy));
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var budgets = new List<TreeBudget>();
            foreach (var choice in choices)
            {
                string name = prefix + choice.Name;
                if (name.Length > 23 || !name.All(char.IsAsciiLetter) || !names.Add(name)) return Refuse("unavailable");
                var progress = rules.Select(choice.BaseClass, null, choice.Identity);
                foreach (string award in awards) progress = rules.Award(choice.BaseClass, progress, award);
                if (!progress.EarnedAwards.SequenceEqual(awards) || progress.EarnedPoints != earned)
                    return Refuse("lockout");
                budgets.Add(new(name, cfg.League, level, Awards: awards));
            }
            if (!TreeLockoutGuard.Evaluate(target, target with { Level = 1 }, budgets, perLevel).Allowed)
                return Refuse("lockout");

            var accounts = SaveStateService.Accounts();
            var service = new AccountService(accounts);
            return Saves.Atomically(() =>
            {
                if (accounts.FindAccount(cfg.Account) is not { } owner || owner.Id == Guid.Empty
                    || owner.Name != cfg.Account || accounts.GetAccount(owner.Id)?.Name != cfg.Account)
                    return Refuse("unavailable");
                var members = accounts.CharactersOf(owner.Id);
                if (members.Count == 0 || members.Any(c => c.AccountId != owner.Id || c.League != cfg.League
                    || c.Id == Guid.Empty || c.HardcoreDeath != null || string.IsNullOrWhiteSpace(c.Name)))
                    return Refuse("unavailable");
                var rows = choices.Select((d, i) =>
                {
                    string name = budgets[i].Character;
                    return new Row(name, ((CharacterClass)d.BaseClass).ToString(), d.Name,
                        accounts.FindCharacter(name) != null || Saves.CharacterExperience(name).Saved);
                }).ToArray();
                return new Plan("ok", service.MaxCharacters, members.Count, Math.Max(0, service.MaxCharacters - members.Count),
                    Progression.PassivePoints(level, perLevel), earned, rows);
            });
        }
        catch (Exception) { return Refuse("unavailable"); }
    }
}
