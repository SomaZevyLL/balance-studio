using System.Text.Json.Serialization;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record SmartIdentifySimulationRequest
{
    public string ItemClass { get; init; } = "Ring";
    public string Ring3 { get; init; } = "locked";
    public double Ring3Score { get; init; } = 50;
    public double Baseline { get; init; } = 50;
    public SmartIdentifyConfig? Config { get; init; }

    [JsonIgnore]
    public bool Valid => double.IsFinite(Baseline) && Baseline is >= 0 and <= 1_000_000
        && Ring3 is "locked" or "empty" or "occupied"
        && double.IsFinite(Ring3Score) && Ring3Score is >= 0 and <= 1_000_000
        && ItemClass is { Length: > 0 and <= 40 }
        && SmartIdentifyEvaluator.ClassifyItemClass(ItemClass) != SmartIdentifySlotKind.None;
}

/// <summary>Score the same 500 native rare rolls for each draft. No player or ground hooks.</summary>
internal static class SmartIdentifySimulation
{
    internal const int Count = 500, Level = 84, Seed = 62084;
    internal sealed record Sample(string Name, double Score);
    internal sealed record Result(bool Ok, string ItemClass, int Count, int ItemLevel, int Seed, double Threshold,
        int Passed, double PassPct, double Median, double Top5Cutoff, Sample[] Examples, bool SlotEmpty, bool Eligible);

    internal static Result? Run(SmartIdentifySimulationRequest request, SmartIdentifyConfig current)
    {
        if (!request.Valid) return null;
        var catalog = Program.Items;
        var rolls = Program.Rolls;
        var skills = Program.Skills;
        var pool = catalog.All.Where(t => t.Class == request.ItemClass && t.DropLevel <= Level
                && t.MaxStack <= 1 && t.Quest is null && t.QuestContract is null
                && !t.Unmodifiable && t.Components.Contains("Mods") && ItemDrops.Droppable(t))
            .OrderBy(t => t.Id, StringComparer.Ordinal).ToArray();
        if (pool.Length == 0) return null;
        var cfg = SmartIdentifyConfig.Normalize(request.Config ?? current);
        bool empty = false, eligible = true;
        double baseline = request.Baseline;
        if (request.ItemClass == "Ring")
        {
            Dictionary<byte, EquippedSlotInfo> slots = new()
            {
                [PlayerInventories.Ring1] = new("Ring", false, baseline),
                [PlayerInventories.Ring2] = new("Ring", false, baseline)
            };
            if (request.Ring3 == "occupied") slots[PlayerInventories.Ring3] = new("Ring", false, request.Ring3Score);
            eligible = SmartIdentifyEvaluator.TryResolveBaseline("Ring", slots, cfg, out empty, out baseline, request.Ring3 != "locked");
        }
        double threshold = SmartIdentifyEvaluator.Threshold(baseline, cfg);
        var rng = new Random(Seed);
        var samples = new Sample[Count];
        int passed = 0;
        for (int i = 0; i < Count; i++)
        {
            var type = ItemDrops.PickLevelWeighted(pool, Level, rng);
            var input = ItemCatalog.Create(type, random: rng) with { ItemLevel = Level };
            var item = rolls.Roll(input, ItemRarity.Rare, rng);
            if (item.Rarity != ItemRarity.Rare) return null;
            double score = SmartIdentifyEvaluator.Evaluate(item, type, catalog, skills, cfg.Weights);
            if (eligible && (empty || score > threshold)) passed++;
            samples[i] = new(type.Name, score);
        }
        Array.Sort(samples, static (a, b) => a.Score.CompareTo(b.Score));
        double median = (samples[Count / 2 - 1].Score + samples[Count / 2].Score) * .5;
        return new(true, request.ItemClass, Count, Level, Seed, threshold, passed, passed * 100d / Count,
            median, samples[Count - Count / 20].Score, [samples[^1], samples[^2], samples[^3]], empty, eligible);
    }
}
