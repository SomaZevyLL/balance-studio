using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed class ExcitingHooks : IDisposable
{
    readonly BalanceStudioState _state;
    readonly ExcitingEngine _engine;
    readonly Action<string> _log;
    readonly ConditionalWeakTable<Player, ForcedExciting> _forced = new();

    public ExcitingHooks(BalanceStudioState state, Action<string> log)
    {
        _state = state;
        _engine = new ExcitingEngine();
        _log = log;
    }

    readonly List<IDisposable> _subs = [];
    int _disposed;

    public void Register(string ownerId)
    {
        if (_subs.Count != 0 || Volatile.Read(ref _disposed) != 0) return;
        _subs.Add(GameEvents.Drops.Add(ownerId, OnDrops));
        _subs.Add(GameEvents.ChestDrops.Add(ownerId, OnChestDrops));
        _subs.Add(GameEvents.GroundItemPreparing.Add(ownerId, OnGroundItemPreparing));
    }

    public void SetForced(ForcedExciting forced)
    {
        lock (_forced) _forced.AddOrUpdate(forced.For, forced);
    }

    /// <summary>Marks an item as already processed so ExcitingEngine skips it (e.g. replaced Voidborn foil uniques).</summary>
    public void MarkProcessed(Item item) => _state.DropPipeline.Get(item, OriginalDrop.Ground).Enter(DropStage.Exciting);

    ExcitingBalanceConfig ForDrops()
    {
        var cfg = _state.Current.Exciting;
        return (cfg.AscendantJewels.IsActive || cfg.EmpoweredGems.IsActive || cfg.Jackpot.IsActive)
            && ExcitingBalanceConfig.External ? cfg.WithoutExtras() : cfg;
    }

    // 1) Monster kills — full SpawnedMonster context via DropRoll.AddTransform
    internal void OnDrops(DropRoll roll)
    {
        var cfg = ForDrops();
        if (!cfg.HasItemEffects && !_forced.TryGetValue(roll.Player, out _)) return;

        AttachTransform(roll, cfg);
    }

    void AttachTransform(DropRoll roll, ExcitingBalanceConfig cfg)
    {
        double mult = LootBalanceHooks.Classify(roll, out _).Exciting(cfg.Scaling);
        var player = roll.Player;

        roll.AddTransform((drops, rng) =>
        {
            if (roll.Cancel || Volatile.Read(ref _disposed) != 0) return;
            for (int i = 0; i < drops.Count; i++)
            {
                var d = drops[i];
                var updated = TryProcess(player, d.Item, cfg, mult, rng, OriginalDrop.Monster);
                if (!ReferenceEquals(updated, d.Item))
                    drops[i] = d with { Item = updated };
            }
        });
    }

    // 2) Chests, Strongboxes, Vaal Vessels
    void OnChestDrops(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        var cfg = ForDrops();
        if (!cfg.HasItemEffects && !_forced.TryGetValue(player, out _)) return;

        var source = ItemDropPipeline.Chest(kind, id);
        double mult = source == OriginalDrop.Strongbox ? cfg.Scaling.StrongboxMultiplier : cfg.Scaling.ChestMultiplier;
        var rng = Game.AreaRng(player);
        for (int i = 0; i < drops.Count; i++)
        {
            var d = drops[i];
            var updated = TryProcess(player, d.Item, cfg, mult, rng, source);
            if (!ReferenceEquals(updated, d.Item))
                drops[i] = d with { Item = updated };
        }
    }

    // 3) All other ground drops (league chests, Blight, Legion, Expedition chests, Delirium, Breach Genesis Tree)
    internal Item OnGroundItemPreparing(Player player, Item item)
    {
        var cfg = ForDrops();
        if (!cfg.HasItemEffects && !_forced.TryGetValue(player, out _)) return item;

        if (_state.DropPipeline.Done(item, DropStage.Exciting)) return item;
        return TryProcess(player, item, cfg, cfg.Scaling.LeagueDropMultiplier, Game.AreaRng(player));
    }

    Item TryProcess(Player player, Item item, ExcitingBalanceConfig cfg, double mult, Random rng, OriginalDrop source = OriginalDrop.Ground)
    {
        if (!_state.DropPipeline.Get(item, source).Enter(DropStage.Exciting)) return item;

        _forced.TryGetValue(player, out var forced);
        var (changed, effects, isExciting) = _engine.ProcessItem(ExcitingCatalogs.For(player), item, cfg, mult, rng, forced);
        if (ReferenceEquals(changed, item)) return item;

        _state.DropPipeline.Transfer(item, changed);
        // A changed record is still the same drop. Do not roll Synthesis again on landing.
        if (forced is not null)
        {
            lock (_forced)
                if (_forced.TryGetValue(player, out var current) && ReferenceEquals(current, forced))
                    _forced.Remove(player);
        }

        string baseName = Game.ItemsFor(player).ByHash(changed.TypeHash)?.Name ?? "item";
        string summary = $"{changed.Rarity} {baseName}: {string.Join(", ", effects)}";
        if (isExciting || forced is not null)
        {
            _log($"[exciting] {summary}");
            if (cfg.Presentation.AnnounceChat)
                _ = Program.PlayerOf(player).Tell($"* [Balance Studio] {summary}");
        }
        return changed;
    }

    internal static double ChestMultiplier(ExcitingScalingConfig sc, string kind) =>
        kind is "strongbox" or "corrupted strongbox" ? sc.StrongboxMultiplier : sc.ChestMultiplier;

    public string BuildChatSummary()
    {
        var cfg = _state.Current.Exciting;
        if (!cfg.AnyActive)
            return "[balance-studio] Exciting & Well-Rolled: OFF (vanilla). Use /bs_exciting next [wellrolled|fractured|alva|veiled|delve|implicit|empowered|extra|all].";

        var parts = new List<string>();
        if (cfg.WellRolled.IsActive)
            parts.Add($"Well-Rolled(×{cfg.WellRolled.RerollCount}, cut {cfg.WellRolled.CutBottomTiersPct}%, ilvl {cfg.WellRolled.MinItemLevel}+)");
        if (cfg.AffixTierWindow.IsActive)
        {
            var tw = cfg.AffixTierWindow;
            parts.Add($"AffixTierWindow(T{tw.MinTier}-T{tw.MaxTier}, ilvl {tw.MinItemLevel}+)");
        }
        if (cfg.PerfectRolls.IsActive) parts.Add($"PerfectRolls(ilvl {cfg.PerfectRolls.MinItemLevel}+)");
        if (cfg.SpecialMods.Fractured.Enabled) parts.Add($"Fractured(1/{cfg.SpecialMods.Fractured.ChanceOneIn})");
        if (cfg.SpecialMods.Alva.Enabled) parts.Add($"Alva(1/{cfg.SpecialMods.Alva.ChanceOneIn})");
        if (cfg.SpecialMods.Veiled.Enabled) parts.Add($"Syndicate(1/{cfg.SpecialMods.Veiled.ChanceOneIn})");
        if (cfg.SpecialMods.Delve.Enabled) parts.Add($"Delve(1/{cfg.SpecialMods.Delve.ChanceOneIn})");
        if (cfg.Implicits.Enabled) parts.Add($"UniqueImplicits(1/{cfg.Implicits.ChanceOne}, {cfg.Implicits.Mode})");
        if (cfg.Empowered.Enabled) parts.Add($"Empowered(1/{cfg.Empowered.ChanceOneIn}, +{cfg.Empowered.MinPct}-{cfg.Empowered.MaxPct}%)");
        if (cfg.ExtraFractured.Enabled) parts.Add($"[EXP]ExtraFractured(1/{cfg.ExtraFractured.ChanceOneIn})");
        if (cfg.AscendantJewels.IsActive) parts.Add($"Ascendant Jewels ({cfg.AscendantJewels.ChancePct:G}%)");
        if (cfg.EmpoweredGems.IsActive) parts.Add($"Empowered Gems ({cfg.EmpoweredGems.ChancePct:G}%)");
        if (cfg.Jackpot.IsActive) parts.Add($"Jackpot (4/3/2: {cfg.Jackpot.FourPct:G}/{cfg.Jackpot.ThreePct:G}/{cfg.Jackpot.TwoPct:G}%)");
        if (cfg.Symbiotic.IsActive) parts.Add($"Symbiotic ({cfg.Symbiotic.BossChancePct:G}/{cfg.Symbiotic.StrongboxChancePct:G}%)");
        return "[balance-studio] Exciting: " + string.Join("; ", parts);
    }

    public static void AppendPatchNotes(List<string> lines, BalanceSnapshot snap, bool ru)
    {
        var cfg = snap.Exciting;
        if (cfg is null || !cfg.AnyActive) return;

        lines.Add("");
        lines.Add(ru ? "=== Необычные предметы и Умный лут ===" : "=== Exciting Items & Well-Rolled ===");

        if (cfg.WellRolled.IsActive)
        {
            lines.Add(ru
                ? $"• Умный лут (Well-Rolled): {cfg.WellRolled.RerollCount} переролл(ов), отсечение нижних {cfg.WellRolled.CutBottomTiersPct}% тиров (ilvl {cfg.WellRolled.MinItemLevel}+)"
                : $"• Smart Loot (Well-Rolled): {cfg.WellRolled.RerollCount} reroll(s), cut bottom {cfg.WellRolled.CutBottomTiersPct}% tiers (ilvl {cfg.WellRolled.MinItemLevel}+)");
        }

        if (cfg.PerfectRolls.IsActive)
        {
            var p = cfg.PerfectRolls;
            var sources = string.Join(", ", new[] {
                (p.ApplyToCurrencyCrafting, ru ? "валюта" : "currency"),
                (p.ApplyToGroundDrops, ru ? "дроп" : "drops"),
                (p.ApplyToCraftingBench && p.PerfectExplicitMods, ru ? "верстак" : "bench"),
                (p.ApplyToGamble, ru ? "азартные игры" : "gambling"),
            }.Where(x => x.Item1).Select(x => x.Item2));
            lines.Add((ru ? "• Лучшие значения свойств" : "• Perfect rolls") + $" (ilvl {p.MinItemLevel}+ · {sources})");
        }

        if (cfg.AffixTierWindow.IsActive)
        {
            var tw = cfg.AffixTierWindow;
            string sources = string.Join(", ",
                new[]
                {
                    (tw.ApplyToDrops, ru ? "дроп" : "drops"),
                    (tw.ApplyToCrafting, ru ? "крафт" : "crafting"),
                    (tw.ApplyToGamble, ru ? "гамба" : "gamble"),
                }.Where(x => x.Item1).Select(x => x.Item2));
            lines.Add(ru
                ? $"• Окно тиров аффиксов: T{tw.MinTier}–T{tw.MaxTier} (ilvl {tw.MinItemLevel}+; {sources})"
                : $"• Affix Tier Window: T{tw.MinTier}–T{tw.MaxTier} (ilvl {tw.MinItemLevel}+; {sources})");
        }

        var sm = cfg.SpecialMods;
        if (sm.Fractured.Enabled) lines.Add($"• {(ru ? "Раскол (3+3)" : "Fractured (3+3)")}: 1/{sm.Fractured.ChanceOneIn} (×{sm.Fractured.Count}, ilvl {sm.Fractured.MinItemLevel}+)");
        if (sm.Alva.Enabled) lines.Add($"• {(ru ? "Свойства Альвы" : "Alva Temple Mods")}: 1/{sm.Alva.ChanceOneIn} (ilvl {sm.Alva.MinItemLevel}+)");
        if (sm.Veiled.Enabled) lines.Add($"• {(ru ? "Свойства Синдиката" : "Syndicate Mods")}: 1/{sm.Veiled.ChanceOneIn} (ilvl {sm.Veiled.MinItemLevel}+)");
        if (sm.Delve.Enabled) lines.Add($"• {(ru ? "Свойства Спуска" : "Delve Mods")}: 1/{sm.Delve.ChanceOneIn} (ilvl {sm.Delve.MinItemLevel}+)");

        if (cfg.Implicits.Enabled)
            lines.Add($"• {(ru ? "Уникальные имплициты" : "Unique Implicits")}: 1/{cfg.Implicits.ChanceOne} / 1/{cfg.Implicits.ChanceTwo} / 1/{cfg.Implicits.ChanceThree} ({cfg.Implicits.Mode})");
        if (cfg.Empowered.Enabled)
            lines.Add($"• {(ru ? "Усиленный мод" : "Empowered Mod")}: 1/{cfg.Empowered.ChanceOneIn} (+{cfg.Empowered.MinPct}–{cfg.Empowered.MaxPct}%)");
        if (cfg.ExtraFractured.Enabled)
            lines.Add($"• {(ru ? "[Экспериментально] Доп. расколотый мод (сверх 3+3)" : "[Experimental] Extra Fractured Mod (above 3+3)")}: 1/{cfg.ExtraFractured.ChanceOneIn}");
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        foreach (var sub in _subs) { try { sub.Dispose(); } catch { } }
        _subs.Clear();
        _engine.ClearCaches();
        _forced.Clear();
    }
}
