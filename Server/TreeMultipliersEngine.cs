using System.Reflection;
using System.Runtime.Loader;

namespace BalanceStudio;

internal sealed class TreeMultipliersEngine : IDisposable
{
    const string Donor = "passivemultiplier";
    readonly BalanceStudioState state;
    readonly SystemSettingsCoordinator coordinator;
    readonly Action<string> log;
    readonly Func<TreeMultipliersConfig, bool> safe;
    readonly string owner;
    readonly object gate = new();
    readonly FeatureConflict conflict;
    IDisposable? ready, levelUp;
    volatile Hooks? live;
    volatile bool disposed;
    int generation;

    internal static bool External => FeatureConflict.Detected(Donor);
    internal static bool AtlasLoaded => Binding.Find() != null;
    internal bool AtlasAvailable => AtlasLoaded;
    internal bool LevelConflict => coordinator.TreeLevelConflict;
    internal bool Active => live != null;
    internal TreeMultipliersConfig Applied => live?.Config ?? TreeMultipliersConfig.Default;

    internal TreeMultipliersEngine(BalanceStudioState state, string owner, SystemSettingsCoordinator coordinator,
        Action<string> log, Func<TreeMultipliersConfig, bool> safe)
    {
        this.state = state;
        this.owner = owner;
        this.coordinator = coordinator;
        this.log = log;
        this.safe = safe;
        conflict = new(owner, Donor, Sync);
        state.TreeMultipliersChanged += Sync;
        Program.ServerMods.Changed += Changed;
        Program.ServerModules.Reloaded += Reloaded;
        Sync();
    }

    static int Scale(int points, int factor, int cap = 10_000) =>
        (int)Math.Clamp((long)points * factor, 0, cap);

    // A new wrapper is created for every installation. A third-party wrapper
    // that retained our old delegate will only pass through after detachment.
    internal sealed class Hooks(TreeMultipliersConfig config, Binding? atlas)
    {
        internal readonly TreeMultipliersConfig Config = config;
        internal readonly Binding? Atlas = atlas;
        internal readonly Func<int, int>? PrevBook = QuestStaticRewards.BookPointsHook;
        internal readonly Func<string, int, int>? PrevAward = AscendancyRules.AwardPointsHook;
        internal readonly Func<byte, int, int>? PrevWildwood = DescendancyCatalog.BonusPointsHook;
        internal readonly Func<AtlasPointRules.Source, int, int>? PrevAtlas = AtlasPointRules.PointsHook;
        Func<int, int>? book;
        Func<string, int, int>? award;
        Func<byte, int, int>? wildwood;
        Func<AtlasPointRules.Source, int, int>? points;
        volatile bool detached;

        internal void Install()
        {
            if (Config.Books != 1) QuestStaticRewards.BookPointsHook = book = Books;
            if (Config.Ascendancy != 1) AscendancyRules.AwardPointsHook = award = Award;
            if (Config.Wildwood != 1) DescendancyCatalog.BonusPointsHook = wildwood = Wildwood;
            if (Config.Atlas != 1 && Atlas != null) AtlasPointRules.PointsHook = points = AtlasPoints;
        }

        internal void Restore()
        {
            detached = true;
            if (book != null && ReferenceEquals(QuestStaticRewards.BookPointsHook, book))
                QuestStaticRewards.BookPointsHook = PrevBook;
            if (award != null && ReferenceEquals(AscendancyRules.AwardPointsHook, award))
                AscendancyRules.AwardPointsHook = PrevAward;
            if (wildwood != null && ReferenceEquals(DescendancyCatalog.BonusPointsHook, wildwood))
                DescendancyCatalog.BonusPointsHook = PrevWildwood;
            if (points != null && ReferenceEquals(AtlasPointRules.PointsHook, points))
                AtlasPointRules.PointsHook = PrevAtlas;
        }

        int Books(int value)
        {
            int prior = PrevBook?.Invoke(value) ?? value;
            return detached ? prior : Scale(prior, Config.Books);
        }

        int Award(string key, int value)
        {
            int prior = PrevAward?.Invoke(key, value) ?? value;
            return detached || !AscendancyRules.AwardKeys.Contains(key) ? prior : Scale(prior, Config.Ascendancy, 1000);
        }

        int Wildwood(byte row, int value)
        {
            int prior = PrevWildwood?.Invoke(row, value) ?? value;
            return detached || !DescendancyCatalog.IsWildwood(row) ? prior : Scale(prior, Config.Wildwood);
        }

        int AtlasPoints(AtlasPointRules.Source source, int value)
        {
            int prior = PrevAtlas?.Invoke(source, value) ?? value;
            return detached || !Known(source) ? prior : Scale(prior, previewFactor ?? Config.Atlas);
        }
    }

    static bool Known(AtlasPointRules.Source source) => source is AtlasPointRules.Source.NormalMaps
        or AtlasPointRules.Source.UniqueMaps or AtlasPointRules.Source.NightmareMaps or AtlasPointRules.Source.MavenInvitations
        or AtlasPointRules.Source.PinnacleBooks or AtlasPointRules.Source.MemoryBooks;

    internal static int PreviewBook(int points, int factor)
    {
        if (points <= 0) return points;
        var previous = QuestStaticRewards.BookPointsHook;
        if (previous?.Target is Hooks hooks) previous = hooks.PrevBook;
        return Scale(previous?.Invoke(points) ?? points, factor);
    }

    internal static int PreviewAward(string award, int points, int factor)
    {
        if (!AscendancyRules.AwardKeys.Contains(award)) throw new InvalidDataException();
        var previous = AscendancyRules.AwardPointsHook;
        if (previous?.Target is Hooks hooks) previous = hooks.PrevAward;
        return Scale(previous?.Invoke(award, points) ?? points, factor, 1000);
    }

    internal static int PreviewWildwood(byte row, int points, int factor)
    {
        if (!DescendancyCatalog.IsWildwood(row)) return points;
        var previous = DescendancyCatalog.BonusPointsHook;
        if (previous?.Target is Hooks hooks) previous = hooks.PrevWildwood;
        return Scale(previous?.Invoke(row, points) ?? points, factor);
    }

    internal static int PreviewAtlas(AtlasPointRules.Source source, int points, int factor)
    {
        if (!Known(source) || points <= 0) return points;
        var previous = AtlasPointRules.PointsHook;
        if (previous?.Target is Hooks hooks) previous = hooks.PrevAtlas;
        return Scale(previous?.Invoke(source, points) ?? points, factor);
    }

    internal sealed record Binding(Type Module, Func<Player, ISavedData, int> Expected, Func<Player, string, Task<int>> Sync)
    {
        internal static Binding? Bind(Type module)
        {
            var expected = module.GetMethod("ExpectedAtlasPassivePoints", [typeof(Player), typeof(ISavedData)]);
            var sync = module.GetMethod("SyncAtlasPassivePoints", [typeof(Player), typeof(string)]);
            if (expected is not { IsStatic: true } || expected.ReturnType != typeof(int)
                || sync is not { IsStatic: true } || sync.ReturnType != typeof(Task<int>)) return null;
            return new(module, expected.CreateDelegate<Func<Player, ISavedData, int>>(),
                sync.CreateDelegate<Func<Player, string, Task<int>>>());
        }

        internal static Binding? Find()
        {
            if (ModHost.RankOf("Atlas") != GameEventOwners.ModuleRank) return null;
            Binding? found = null;
            // Unloading contexts can remain visible to AppDomain.GetAssemblies.
            foreach (var context in AssemblyLoadContext.All)
            foreach (var assembly in context.Assemblies)
            {
                try
                {
                    if (assembly.GetType("GameServer.Modules.Atlas.AtlasModule") is not { } module) continue;
                    if (found != null || Bind(module) is not { } binding) return null;
                    found = binding;
                }
                catch (Exception) { return null; }
            }
            return found;
        }
    }

    // A scoped override on the synchronous ExpectedAtlasPassivePoints call lets
    // preflight and campaign calculate the unscaled pool without touching hooks.
    [ThreadStatic] static int? previewFactor;
    internal static int? ExpectedAtlas(Player p, ISavedData data, int factor)
    {
        if (factor is < 0 or > 10_000) return null;
        var current = AtlasPointRules.PointsHook;
        var hooks = current?.Target as Hooks;
        var api = hooks?.Atlas ?? Binding.Find();
        if (api == null) return null;
        var prior = previewFactor;
        try
        {
            previewFactor = factor;
            int expected = api.Expected(p, data);
            if (hooks != null || factor == 1) return expected;
            // Before first installation, a single aggregate multiplication is
            // exact only while no individual source can hit the per-source cap.
            if ((long)expected * factor <= 10_000) return expected * factor;
            if (current != null) return null;
            return CappedPreview(api.Module, p, data, expected, factor);
        }
        finally { previewFactor = prior; }
    }

    // Mirror the six native buckets only for a capped cold preview. Refuse an
    // unknown module shape or any discrepancy with the native unscaled total.
    static int? CappedPreview(Type module, Player player, ISavedData data, int expected, int factor)
    {
        const BindingFlags fields = BindingFlags.Static | BindingFlags.NonPublic;
        static T Property<T>(object source, string name) => (T)source.GetType().GetProperty(name)!.GetValue(source)!;
        var assembly = module.Assembly;
        var progress = assembly.GetType("GameServer.Modules.Atlas.AtlasProgress", true)!;
        var feature = assembly.GetType("GameServer.Modules.Atlas.AtlasFeature", true)!;
        var completed = (IReadOnlySet<string>)progress.GetMethod("BonusCompleted", [typeof(ISavedData)])!.Invoke(null, [data])!;
        int normal = 0, unique = 0, nightmare = 0;
        foreach (object node in (System.Collections.IEnumerable)progress.GetProperty("Maps")!.GetValue(null)!)
        {
            if (!completed.Contains(Property<string>(node, "Id"))) continue;
            if (Property<bool>(node, "IsNightmareMap")) nightmare++;
            else if (Property<bool>(node, "IsUniqueMap")) unique++;
            else if (Property<bool>(node, "IsNormalMap") && !Property<bool>(node, "RequiresSpecificItem")) normal++;
        }
        int uniqueCap = (int)feature.GetField("UniqueMapPointsCap", fields)!.GetValue(null)!;
        var books = (System.Collections.IDictionary)feature.GetProperty("AtlasSkillBooks", fields)!.GetValue(null)!;
        var fights = (int[])feature.GetField("_mavenInvitationFlags", fields)!.GetValue(null)!;
        int pinnacle = 0, memory = 0, maven = 0;
        var flags = player.Character.LeagueQuestFlags;
        lock (flags)
        {
            foreach (object book in books.Values)
            {
                if (!flags.Contains(Property<int>(book, "LeagueFlag"))) continue;
                int value = Property<int>(book, "PassivePoints");
                if (value >= 2) memory += value;
                else pinnacle += value;
            }
            foreach (int flag in fights) if (flags.Contains(flag)) maven++;
        }
        int[] sources = [Math.Min(100, normal), Math.Min(uniqueCap, unique), Math.Min(5, nightmare), maven, pinnacle, memory];
        return sources.Sum() == expected ? sources.Sum(count => Scale(count, factor)) : null;
    }

    internal static int? CurrentAtlas(Player p, ISavedData data)
    {
        var current = AtlasPointRules.PointsHook?.Target as Hooks;
        var api = current?.Atlas ?? Binding.Find();
        return api?.Expected(p, data);
    }

    void Changed(string line)
    {
        if (line.Contains(Donor, StringComparison.OrdinalIgnoreCase)
            && state.Current.EffectiveTreeMultipliers.Active && Active == conflict.Active) Sync();
    }

    void Reloaded(IReadOnlyList<string> ids)
    {
        if (!ids.Any(id => id.Equals("Atlas", StringComparison.OrdinalIgnoreCase)
            || id.EndsWith("/Atlas", StringComparison.OrdinalIgnoreCase)
            || id.EndsWith(".Atlas", StringComparison.OrdinalIgnoreCase))) return;
        if (live?.Atlas != null || state.Current.EffectiveTreeMultipliers is { Active: true, Atlas: not 1 }) Sync();
    }

    bool Preflight(TreeMultipliersConfig target)
    {
        try { return safe(target); }
        catch (Exception ex)
        {
            log($"[tree-points] Preflight failed ({ex.GetType().Name}).");
            return false;
        }
    }

    void Sync()
    {
        lock (gate)
        {
            if (disposed) return;
            var requested = state.Current.EffectiveTreeMultipliers;
            conflict.Watch(requested.Active);
            bool blocked = requested.Active && conflict.Active;
            var next = requested.Active && !blocked ? requested : TreeMultipliersConfig.Default;
            var previous = live;
            if (previous == null && !next.Active) return;
            var api = next.Atlas == 1 ? null : Binding.Find();
            bool lostAtlas = next.Atlas != 1 && api == null;
            bool allowed = Preflight(next);
            if (!allowed && !blocked && !lostAtlas) return;
            if (lostAtlas)
            {
                if (previous == null) return;
                Preflight(TreeMultipliersConfig.Default);
                next = TreeMultipliersConfig.Default;
            }
            if (next.Ascendancy > 1 || next.Wildwood > 1) return;
            if ((previous?.Config.Level ?? 1) != next.Level && !coordinator.TrySetTreeLevel(next.Level))
            {
                log("[tree-points] External passive_points_per_level owner. Change refused.");
                return;
            }

            previous?.Restore();
            var current = next.Active ? new Hooks(next, api) : null;
            current?.Install();
            live = current;
            if (current == null) DetachEvents();
            else
            {
                ready ??= GameEvents.ClientReady.Add(owner, SyncPlayer);
                levelUp ??= GameEvents.LevelUp.Add(owner, (p, _, _) => SyncPlayer(p));
            }
            int version = Interlocked.Increment(ref generation);
            if (!blocked) RefreshOnline(version, previous?.Atlas != null || api != null);
        }
    }

    void DetachEvents()
    {
        ready?.Dispose();
        levelUp?.Dispose();
        ready = levelUp = null;
    }

    Task SyncPlayer(Player p) => live is { } hooks ? Publish(p, hooks, hooks.Atlas != null) : Task.CompletedTask;

    async Task Publish(Player p, Hooks? current, bool sendAtlas)
    {
        if (disposed || p.Closed || p.LeavingArea || !p.Connection.PlayerSent || !ReferenceEquals(current, live)) return;
        await Game.SendPassives(p);
        if (!sendAtlas || disposed || conflict.Active || !ReferenceEquals(current, live) || p.Closed || p.LeavingArea
            || p.LeagueModule?.Modules.Contains("Atlas") != true) return;

        if (current?.Atlas is { } api && ReferenceEquals(AtlasPointRules.PointsHook?.Target, current))
        {
            var data = Program.WorldOf(Program.PlayerOf(p)).AccountData;
            int expected = Math.Min(ushort.MaxValue, api.Expected(p, data));
            if (expected > p.Character.AtlasPassivePoints)
            {
                // The native sync only grants missing points. Never rewrite earned
                // books or withdraw a tree allocation on a reduction.
                await api.Sync(p, "balance-studio tree points");
                if (!ReferenceEquals(current, live) || p.Closed || p.LeavingArea) return;
            }
        }
        // Reconcile the campaign once, also on a transition back to vanilla.
        var campaign = state.Current.Difficulty.Campaign;
        if (campaign.Enabled && (campaign.AtlasObjectiveBonusPct > 0 || campaign.FlatBonusAtlasPoints > 0))
            await CampaignProgressionEngine.SyncAtlasBonusPointsAsync(p, campaign);
        if (!disposed && ReferenceEquals(current, live) && !p.Closed && !p.LeavingArea)
            await Game.SendAtlasSlots(p, "balance-studio tree points");
    }

    void RefreshOnline(int version, bool sendAtlas)
    {
        if (Program.InGame.IsEmpty) return;
        _ = Task.Run(async () =>
        {
            foreach (var p in Program.InGame.Keys)
            {
                if (Volatile.Read(ref generation) != version) return;
                try
                {
                    var frames = p.Frames;
                    if (p.Closed || p.LeavingArea || !frames.Running) continue;
                    await frames.Run(() => Volatile.Read(ref generation) == version
                        && ReferenceEquals(frames, p.Frames) && frames.Area is { Owned: true }
                        ? Publish(p, live, sendAtlas) : Task.CompletedTask);
                }
                catch (Exception ex) { log($"[tree-points] Player sync failed ({ex.GetType().Name})."); }
            }
        });
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            Interlocked.Increment(ref generation);
            state.TreeMultipliersChanged -= Sync;
            Program.ServerMods.Changed -= Changed;
            Program.ServerModules.Reloaded -= Reloaded;
            conflict.Dispose();
            if (live is not { } previous) return;
            // The host cannot cancel an unload. Record the full preflight first,
            // then release only delegates we still own even if the roster is unreadable.
            Preflight(TreeMultipliersConfig.Default);
            live = null;
            DetachEvents();
            previous.Restore();
            if (previous.Config.Level != 1) coordinator.TrySetTreeLevel(1);
        }
    }
}
