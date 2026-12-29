using static BalanceStudio.BalanceStudioState;

namespace BalanceStudio;

internal static class BuiltInLeagueProfiles
{
    internal sealed record Profile(string Id, string Name, string NameEn, double IIQ, double IIR,
        double Gold, double Chest, double Divine, double Fracture, double Mirror, double Rare,
        double Chance, int Rolls, double Gamble, int Forest, int Wisps, int Hp, int Damage,
        int Xp, int Speed, double Uber = 1, bool Lab = false)
    {
        public bool BuiltIn => true;
        public string Description => Id == "vanilla" ? "Стандартный баланс · 0 правок" :
            FormattableString.Invariant($"IIQ ×{IIQ} · IIR ×{IIR} · Золото ×{Gold} · Сундуки ×{Chest} · HP +{Hp}% · Урон +{Damage}% · Опыт ×{Xp} · Скорость +{Speed}% · Viridian Wildwood {Forest}% · Огоньки +{Wisps}% · T0 ×{Rare} · Шанс {Chance}%") + (Uber > 1 ? " · Уберы ×3" : "");
        public string DescriptionEn => Id == "vanilla" ? "Stock balance · 0 edits" :
            FormattableString.Invariant($"IIQ ×{IIQ} · IIR ×{IIR} · Gold ×{Gold} · Chests ×{Chest} · HP +{Hp}% · Damage +{Damage}% · XP ×{Xp} · Speed +{Speed}% · Wildwood {Forest}% · Wisps +{Wisps}% · T0 ×{Rare} · Chance {Chance}%") + (Uber > 1 ? " · Ubers ×3" : "");

        public BalanceSnapshot Build()
        {
            bool active = Id != "vanilla";
            var loot = new LootBalanceConfig
            {
                Global = new() { Quantity = IIQ, Rarity = IIR, Gold = Gold },
                Chests = new() { ChestMultiplier = Chest },
                TierBoosts = new() { RareUniques = new(0.02, Rare) },
            };
            if (active)
            {
                const string prefix = "Metadata/Items/Currency/Currency";
                loot.ItemWeights[prefix + "ModValues"] = Divine;
                loot.ItemWeights[prefix + "Duplicate"] = Mirror;
                loot.ItemWeights[prefix + "HinekorasLock"] = Mirror;
                if (Fracture > 1)
                {
                    loot.ItemWeights[prefix + "FractureRare"] = Fracture;
                    loot.ItemWeights[prefix + "RerollDefences"] = Fracture;
                }
            }
            if (Uber > 1) loot.MonsterProfiles["uber_boss"] = new() { Quantity = Uber };
            var gamba = new GambaBalanceConfig
            {
                Chance = new() { BaseUniqueChancePct = active ? Chance : ChanceGambaConfig.ServerChancePct,
                    UseLootWeights = false, RareUniques = new(0.02, Gamble) },
                Ancient = new() { UseLootWeights = false, RareUniques = new(0.02, Gamble) },
                Voidborn = new() { Enabled = Gamble > 1, RareUniques = new(0.05, Gamble) },
            };
            var leagues = new LeagueMechanicsConfig { Enabled = active };
            if (active)
                foreach (string key in new[] { "wildwood_wild", "wildwood_vivid", "wildwood_primal" })
                    leagues.Values[key] = Wisps;
            var crafting = Lab ? new CraftingPoolsConfig
            {
                Pools = new() { Enabled = true, HighTierWeightMultiplier = 10 },
                Synthesis = new() { Enabled = true, Weight1Implicit = 10, Weight2Implicits = 30, Weight3Implicits = 60 },
            } : new();
            return new(new Dictionary<string, GemOverride>(StringComparer.OrdinalIgnoreCase), NormalizeAwakened(new()),
                new Dictionary<string, UniqueOverride>(StringComparer.OrdinalIgnoreCase), NormalizeIdols(new()),
                NormalizeLoot(loot), NormalizeExciting(new() { WellRolled = new() { Enabled = Rolls > 1, RerollCount = Rolls } }),
                NormalizeGamba(gamba), NormalizeCosmetics(new()), NormalizeCrafting(crafting), NormalizeLeagues(leagues),
                NormalizeDifficulty(new() { Monsters = new() { Enabled = Hp + Damage > 0,
                    GlobalHpMultiplier = 1 + Hp / 100d, GlobalDamageMultiplier = 1 + Damage / 100d } }),
                NormalizeChallenges(new()), NormalizeLadder(new()), NormalizeSkipCampaign(new()),
                active ? new FastCampaignConfig(true, Xp, Speed).Normalized() : new(),
                active ? new(Enabled: true, ForestChancePct: Forest, EnablePrimalist: true, EnableWarden: true, EnableWarlock: true) : new(), NormalizeConvenience(new()), Trees: new(), ChatHub: new ChatHubConfig(), DropFeed: new DropFeedConfig(), DeathRecap: new DeathRecapConfig(), CurrencyExchange: new CurrencyExchangeConfig(), LabEnchantOrb: new LabEnchantOrbConfig(), CadiroFated: new CadiroFatedConfig(), MirageRestored: new MirageRestoredConfig());
        }
    }

    internal static IReadOnlyList<Profile> All { get; } = Array.AsReadOnly<Profile>([
        // IIQ, IIR, gold, chest, divine, fracture/sacred, mirror/lock, rare, chance, rolls, gamble, forest, wisps, HP, damage, XP, speed
        new("vanilla", "Vanilla", "Vanilla",
            1, 1, 1, 1, 1, 1, 1, 1, ChanceGambaConfig.ServerChancePct, 1, 1, 0, 0, 0, 0, 1, 0),
        new("ssf-plus", "SSF+ Сбалансированное Соло", "SSF+ Balanced Solo",
            1.5, 1.5, 2, 1.5, 2, 3, 5, 2.5, 0.8, 2, 1, 30, 75, 20, 0, 2, 25),
        new("turbo", "Turbo / Выходной Бласт", "Turbo Weekend Blast",
            2.5, 2, 3, 2, 4, 5, 10, 5, 1.5, 3, 2.5, 60, 150, 30, 10, 4, 45),
        new("endgame-challenge", "Endgame Challenge", "Endgame Challenge",
            2, 2, 2.5, 1.25, 2, 3, 5, 2.5, 0.5, 1, 1, 50, 150, 80, 20, 2, 20, Uber: 3),
        new("sandbox", "Sandbox / Тест билдов", "Sandbox Build Lab",
            5, 4, 10, 3, 10, 1, 35, 10, 5, 10, 10, 100, 300, 0, 0, 10, 100, Lab: true),
    ]);

    internal static Profile? Find(string? id) => All.FirstOrDefault(p => p.Id.Equals(id?.Trim(), StringComparison.OrdinalIgnoreCase));
}
