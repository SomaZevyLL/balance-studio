using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using ClientTables = GameServer.Core.ClientTables;

namespace BalanceStudio;

public sealed partial class ConvenienceService
{
    readonly ConditionalWeakTable<InstanceState, Container[]> _containers = new();

    bool StillHere(Player p, InstanceState instance, ConvenienceConfig cfg) =>
        Volatile.Read(ref _disposed) == 0 && !p.Closed && !p.LeavingArea && p.PlayerLife != 0
            && ReferenceEquals(p.Instance, instance) && ReferenceEquals(_state.Current.Convenience, cfg);

    readonly record struct Container((int X, int Y) At, bool Breakable);

    // CampaignChests has no public read-only plan. Inspect its immutable placement list once per instance,
    // never its open/loot methods. Refuse unknown layouts, special walls and ambiguous coordinates.
    static class ContainerPlan
    {
        const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        static readonly Type Host = typeof(CampaignChests);
        static readonly object? Areas = Host.GetField("Areas", Static)?.GetValue(null);
        static readonly MethodInfo? Find = Areas?.GetType().GetMethod("TryGetValue");
        static readonly FieldInfo? Chests = Host.GetNestedType("Area", BindingFlags.NonPublic)?.GetField("Chests");
        static readonly FieldInfo? Catalog = Host.GetField("Catalog", Static);
        static readonly PropertyInfo? Tier = Host.GetNestedType("ChestDef", BindingFlags.NonPublic)?.GetProperty("Tier");
        static readonly Type? Placement = Host.GetNestedType("PlacedChest", BindingFlags.NonPublic);
        static readonly PropertyInfo? Id = Placement?.GetProperty("Type"), X = Placement?.GetProperty("X"),
            Y = Placement?.GetProperty("Y"), Wall = Placement?.GetProperty("Wall");

        // Barrel1/2 and their old variants carry ChestBarrelExplosion. Reject every modified chest,
        // including future hazards, and restrict this to the stock flat ordinary-chest namespace.
        internal static readonly HashSet<string> Ordinary = ClientTables.TableOrEmpty("Chests")
            .Where(r => !r.Ints("ModsKeys").Any()
                && r.TextOrNull("InheritsFrom") is null or "" or "Metadata/Chests/Chest")
            .Select(r => r.TextOrNull("Id") ?? "")
            .Where(id => id.StartsWith("Metadata/Chests/", StringComparison.Ordinal)
                && !id.AsSpan("Metadata/Chests/".Length).Contains('/')
                && !id.Contains("StrongBox", StringComparison.OrdinalIgnoreCase)
                && !id.Contains("Quest", StringComparison.OrdinalIgnoreCase))
            .ToHashSet(StringComparer.Ordinal);

        internal static Container[]? Read(InstanceState instance)
        {
            if (Id is null || X is null || Y is null || Wall is null || Tier is null
                || Catalog?.GetValue(null) is not IDictionary catalog) return [];
            object?[] args = [instance, null];
            if (Find?.Invoke(Areas, args) is not true || Chests?.GetValue(args[1]) is not IList entries) return null;
            var candidates = new Dictionary<(int, int), bool?>();
            foreach (var entry in entries)
            {
                if (entry is null || X.GetValue(entry) is not int x || Y.GetValue(entry) is not int y) return [];
                var at = (x, y);
                if (candidates.ContainsKey(at) || Wall.GetValue(entry) is not null
                    || Id.GetValue(entry) is not string type || !Ordinary.Contains(type) || catalog[type] is not { } def)
                {
                    candidates[at] = null;
                    continue;
                }
                candidates[at] = Tier.GetValue(def)?.ToString() switch
                {
                    "Breakable" => true,
                    "Standard" or "Rich" => false,
                    _ => null,
                };
            }
            return candidates.Where(p => p.Value.HasValue).Select(p => new Container(p.Key, p.Value == true)).ToArray();
        }
    }

    internal static bool SafeContainerType(string id) => ContainerPlan.Ordinary.Contains(id);

    internal static bool InContainerRange(ConvenienceConfig cfg, bool breakable, int dx, int dy) =>
        (breakable ? cfg.AutoOpenBreakables : cfg.AutoOpenChests)
        && (long)dx * dx + (long)dy * dy <= cfg.AutoOpenRadius * cfg.AutoOpenRadius;

    static bool OnlyHandler(GameEvent<Func<Player, (int X, int Y), int, Task>> handlers, Player player,
        Func<Player, (int X, int Y), int, Task> expected)
    {
        using var current = handlers.For(player).GetEnumerator();
        return current.MoveNext() && current.Current == expected && !current.MoveNext();
    }

    async Task OpenOrdinaryContainers(Player player, InstanceState instance, ConvenienceConfig cfg, (int X, int Y) pos)
    {
        // Promenade and Grain Gate also have special campaign chests. No lab, trials or league rooms.
        var layout = player.Layout;
        if (layout.Id is "2_8_3" or "2_8_9" || LabyrinthTrials.For(layout.Id) is not null) return;
        if (!_containers.TryGetValue(instance, out var plan))
        {
            var read = ContainerPlan.Read(instance);
            if (read is null) return;
            plan = _containers.GetValue(instance, _ => read);
        }
        foreach (var (at, breakable) in plan)
        {
            if (!InContainerRange(cfg, breakable, at.X - pos.X, at.Y - pos.Y)
                || instance.ChestOpened(at.X, at.Y) || layout.InFeatureArea(at.X, at.Y)) continue;
            if (!StillHere(player, instance, cfg)) return;

            // RunChestsOpened normally fans out to MapStrongboxes, quests and leagues.
            // RunBreakablesHit can also smash doors. Use a verified single handler at a single
            // cell when broadcasting would affect anything else. Never synthesize object clicks.
            if (!breakable && OnlyHandler(GameEvents.ChestsOpened, player, CampaignChests.OpenNear))
                await GameEvents.RunChestsOpened(player, at, 0);
            else if (breakable && cfg.AutoOpenCampaignDoors
                && OnlyHandler(GameEvents.BreakablesHit, player, CampaignChests.BreakablesHit))
                await GameEvents.RunBreakablesHit(player, at, 0);
            else
                await CampaignChests.OpenNear(player, at, 0);
        }
    }
}
