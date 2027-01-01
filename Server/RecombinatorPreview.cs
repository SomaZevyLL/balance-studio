using System.Collections.Immutable;
using System.Reflection;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record RecombBaseDto(
    int Index,
    string Name,
    string ClassName,
    string ClassGroup,
    int MaxPrefix,
    int MaxSuffix);

public sealed record RecombModDto(
    int Index,
    string Label,
    int GenType,
    int Level,
    int[] Families,
    int[] BaseIndices);

public sealed record RecombSideResultDto(
    string Side,
    string Mode,
    bool Valid,
    uint? Gold,
    uint? Dust,
    uint? ChanceBps,
    string? Reason);

public sealed record RecombDeltaDto(long? Gold, long? Dust, int? ChanceBps);

public sealed record RecombCompareOutcome(
    int Status,
    string? Code,
    string? Error,
    int Revision,
    bool Compatible,
    string? Base0Name,
    string? Base1Name,
    int Ilvl0,
    int Ilvl1,
    RecombSideResultDto[] Rows,
    RecombDeltaDto? Delta)
{
    public bool Ok => Status == 200;

    public static RecombCompareOutcome Fail(int status, string code, string error, int revision = 0) =>
        new(status, code, error, revision, false, null, null, 0, 0, [], null);
}

/// <summary>
/// V14-49 Read-only Recombinator A/B comparison calculator (R-profile section <c>"recombinator"</c>).
/// Dynamically binds strictly to public static methods of <c>GameServer.Modules.Settlers.Operations.RecombinatorService</c>
/// (<c>ComputeCosts</c> and <c>ComputePredictableChanceBps</c>), refreshes bindings and catalog caches on
/// <c>GameData.Current.Revision</c> changes, degrades gracefully to 503 when Settlers is absent,
/// never mutates saves/stashes/RNG, and releases caches on <see cref="Dispose"/>.
/// </summary>
public sealed partial class RecombinatorPreview : IDisposable
{
    public const string SectionSlug = "recombinator";
    public const string ModePredictable = "predictable";
    public const string ModeUnpredictable = "unpredictable";
    const string RecombinatorTypeName = "GameServer.Modules.Settlers.Operations.RecombinatorService";
    const int MaxParamLength = 256;
    const int MaxModsPerBase = 24;
    const int MaxModsCatalogTotal = 160;

    static readonly string[] PreferredClassRepresentativeOrder =
    [
        "One Hand Sword",
        "Thrusting One Hand Sword",
        "Dagger",
        "Rune Dagger",
        "Staff",
        "Warstaff",
        "Body Armour",
        "Helmet",
        "Gloves",
        "Boots",
        "Ring",
        "Amulet",
        "Belt",
    ];

    static readonly string[] Classes318 = [.. PreferredClassRepresentativeOrder, "Shield", "Claw", "Wand", "One Hand Axe",
        "One Hand Mace", "Sceptre", "Bow", "Two Hand Sword", "Two Hand Axe", "Two Hand Mace", "Quiver"];

    readonly StatDescriptionFormatter? _formatter;
    readonly Action<string> _log;
    readonly object _gate = new();
    readonly object _cacheLock = new();

    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    CachedState? _cache;
    CachedState? _sentinelCache;
    int _subscribedToModules;
    int _disposed;

    internal bool? ForceUnavailableForTest { get; set; }
    internal int? RevisionOverrideForTest { get; set; }

    public RecombinatorPreview(StatDescriptionFormatter? formatter, Action<string> log)
    {
        _formatter = formatter;
        _log = log;
        if (Program.ServerModules is { } host)
        {
            host.Reloaded += OnModulesReloaded;
            Interlocked.Exchange(ref _subscribedToModules, 1);
        }
    }

    internal void InvalidateCache()
    {
        lock (_cacheLock)
        {
            Volatile.Write(ref _cache, null);
            Volatile.Write(ref _sentinelCache, null);
        }
    }

    void OnModulesReloaded(IReadOnlyList<string> _)
    {
        if (IsDisposed) return;
        InvalidateCache();
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(RecombinatorPreview));
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachRecombinator(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = SectionSlug,
        ParentTab = "crafting",
        TargetKey = "v1449",
        TitleRu = "Сравнение вариантов Recombinator",
        TitleEn = "Compare recombinator options",
        Kind = V14SheetKind.R,
        IsPrivate = false,
        PublishRules = false,
        HandleReadAsync = (ctx, _) => Task.FromResult(WebEditorServer.HandleV14RecombinatorCompare(ctx, this)),
    };

    public (int Status, object Payload) GetCatalog(bool ru, bool historical = false)
    {
        if (IsDisposed)
            return (503, new { Ok = false, Code = "unavailable", Error = UnavailableText(ru) });

        var state = GetOrBuildCache(historical);
        if (state is null || !state.Available || state.ItemCatalog is null)
            return (503, new { Ok = false, Code = "unavailable", Error = UnavailableText(ru) });

        var bases = new RecombBaseDto[state.Bases.Length];
        for (int i = 0; i < state.Bases.Length; i++)
        {
            var b = state.Bases[i];
            bases[i] = new RecombBaseDto(i, b.BaseType.Name, b.BaseType.Class, NormalizeClassGroup(b.BaseType.Class), b.MaxPrefix, b.MaxSuffix);
        }

        var mods = new RecombModDto[state.Mods.Length];
        for (int i = 0; i < state.Mods.Length; i++)
        {
            var m = state.Mods[i];
            mods[i] = new RecombModDto(i, ru ? m.LabelRu : m.LabelEn, m.Def.GenerationType, m.Def.Level, m.Families, m.EligibleBaseIndices);
        }

        return (200, new
        {
            Ok = true,
            Available = true,
            Revision = state.Revision,
            Bases = bases,
            Mods = mods,
        });
    }

    public RecombCompareOutcome Compare(string? pairRaw, string? aRaw, string? bRaw, string? revRaw, bool ru)
    {
        if (IsDisposed)
            return RecombCompareOutcome.Fail(503, "unavailable", UnavailableText(ru));

        var state = GetOrBuildCache();
        if (state is null || !state.Available || state.ItemCatalog is null || state.Rolls is null || state.ComputeCosts is null || state.ComputeChance is null)
            return RecombCompareOutcome.Fail(503, "unavailable", UnavailableText(ru));

        if (!string.IsNullOrWhiteSpace(revRaw))
        {
            if (!int.TryParse(revRaw.Trim(), out int requestedRev))
                return RecombCompareOutcome.Fail(422, "range", ru ? "Некорректная ревизия данных." : "Invalid data revision.", state.Revision);
            if (requestedRev != state.Revision)
                return RecombCompareOutcome.Fail(409, "conflict", ru ? "Ревизия игровых данных изменилась. Обновите каталог." : "Game data revision changed. Refresh catalog.", state.Revision);
        }

        if (string.IsNullOrWhiteSpace(pairRaw) || pairRaw.Length > MaxParamLength)
            return RecombCompareOutcome.Fail(422, "range", ru ? "Параметр пары предметов обязателен." : "Item pair parameter is required.", state.Revision);
        if (string.IsNullOrWhiteSpace(aRaw) || aRaw.Length > MaxParamLength || string.IsNullOrWhiteSpace(bRaw) || bRaw.Length > MaxParamLength)
            return RecombCompareOutcome.Fail(422, "range", ru ? "Параметры вариантов A и B обязательны." : "Option parameters A and B are required.", state.Revision);

        if (!TryParsePair(pairRaw.Trim(), state, ru, out var item0, out var bt0, out int[] mods0, out var item1, out var bt1, out int[] mods1, out string pairErr))
            return RecombCompareOutcome.Fail(422, "range", pairErr, state.Revision);

        if (!TryParseOption(aRaw.Trim(), mods0.Length, mods1.Length, ru, out bool predA, out int[] selA0, out int[] selA1, out string errA))
            return RecombCompareOutcome.Fail(422, "range", errA, state.Revision);

        if (!TryParseOption(bRaw.Trim(), mods0.Length, mods1.Length, ru, out bool predB, out int[] selB0, out int[] selB1, out string errB))
            return RecombCompareOutcome.Fail(422, "range", errB, state.Revision);

        bool compatible = AreClassesCompatible(bt0.Class, bt1.Class);
        var resA = EvaluateSide("A", item0, bt0, item1, bt1, compatible, predA, selA0, selA1, state, ru);
        var resB = EvaluateSide("B", item0, bt0, item1, bt1, compatible, predB, selB0, selB1, state, ru);

        long? deltaGold = resA.Gold.HasValue && resB.Gold.HasValue ? (long)resB.Gold.Value - (long)resA.Gold.Value : null;
        long? deltaDust = resA.Dust.HasValue && resB.Dust.HasValue ? (long)resB.Dust.Value - (long)resA.Dust.Value : null;
        int? deltaChance = resA.Valid && resB.Valid && predA && predB && resA.ChanceBps.HasValue && resB.ChanceBps.HasValue
            ? (int)resB.ChanceBps.Value - (int)resA.ChanceBps.Value
            : null;

        return new RecombCompareOutcome(
            Status: 200,
            Code: null,
            Error: null,
            Revision: state.Revision,
            Compatible: compatible,
            Base0Name: bt0.Name,
            Base1Name: bt1.Name,
            Ilvl0: item0.ItemLevel,
            Ilvl1: item1.ItemLevel,
            Rows: [resA, resB],
            Delta: new RecombDeltaDto(deltaGold, deltaDust, deltaChance));
    }

    static RecombSideResultDto EvaluateSide(
        string side,
        Item item0,
        ItemCatalog.BaseType bt0,
        Item item1,
        ItemCatalog.BaseType bt1,
        bool compatible,
        bool predictable,
        int[] sel0,
        int[] sel1,
        CachedState state,
        bool ru)
    {
        string modeName = predictable ? ModePredictable : ModeUnpredictable;

        var exp0 = new List<ItemMod>();
        var exp1 = new List<ItemMod>();
        for (int i = 0; i < item0.Mods.Count; i++)
            if (item0.Mods[i].Section == ModSection.Explicit) exp0.Add(item0.Mods[i]);
        for (int i = 0; i < item1.Mods.Count; i++)
            if (item1.Mods[i].Section == ModSection.Explicit) exp1.Add(item1.Mods[i]);

        // Mirror CollectSelectedMods from RecombinatorService.cs:536.
        var selectedPairs = new List<(ItemMod Mod, ModCatalog.Mod Def)>();
        var selectedDefs = new List<ModCatalog.Mod>();
        var seen0 = new HashSet<int>();
        var seen1 = new HashSet<int>();
        foreach (int idx in sel0)
        {
            if (seen0.Add(idx) && idx >= 0 && idx < exp0.Count && state.ItemCatalog!.Mods.ByHash(exp0[idx].Hash) is { } def)
            {
                selectedPairs.Add((exp0[idx], def));
                selectedDefs.Add(def);
            }
        }
        foreach (int idx in sel1)
        {
            if (seen1.Add(idx) && idx >= 0 && idx < exp1.Count && state.ItemCatalog!.Mods.ByHash(exp1[idx].Hash) is { } def)
            {
                selectedPairs.Add((exp1[idx], def));
                selectedDefs.Add(def);
            }
        }

        if (!compatible)
        {
            return new RecombSideResultDto(
                side, modeName, false, null, null, null,
                ru ? "Несовместимые классы предметов" : "Incompatible item classes");
        }

        if (!predictable)
        {
            if (sel0.Length > 0 || sel1.Length > 0)
            {
                return new RecombSideResultDto(
                    side, modeName, false, null, null, null,
                    ru ? "В случайном режиме выбор свойств запрещён" : "Unpredictable mode forbids selecting modifiers");
            }
            var (uGold, uDust) = state.ComputeCosts!(item0, item1, selectedDefs, false, state.ItemCatalog!);
            return new RecombSideResultDto(side, modeName, true, uGold, uDust, null, null);
        }

        var (gold, dust) = state.ComputeCosts!(item0, item1, selectedDefs, true, state.ItemCatalog!);
        if (selectedPairs.Count == 0)
        {
            return new RecombSideResultDto(
                side, modeName, false, gold, dust, 0,
                ru ? "Выберите хотя бы одно свойство" : "Select at least one modifier");
        }

        // Check duplicate families & prefix/suffix capacities before/alongside service check for clear reason.
        int prefixes = 0, suffixes = 0;
        var seenFamilies = new HashSet<int>();
        bool dupFamily = false;
        foreach (var (_, def) in selectedPairs)
        {
            if (def.GenerationType == 1) prefixes++;
            else if (def.GenerationType == 2) suffixes++;
            foreach (int fam in def.Families)
            {
                if (!seenFamilies.Add(fam)) dupFamily = true;
            }
        }

        var (pCap0, sCap0) = state.Rolls!.RareMaxAffixes(item0);
        var (pCap1, sCap1) = state.Rolls!.RareMaxAffixes(item1);
        uint chanceBps = state.ComputeChance!(item0, item1, selectedPairs, state.ItemCatalog!, state.Rolls!);

        if (chanceBps == 0)
        {
            string reason = dupFamily
                ? (ru ? "Повтор семейства свойств" : "Duplicate modifier family")
                : (prefixes > Math.Min(pCap0, pCap1) || suffixes > Math.Min(sCap0, sCap1))
                    ? (ru ? "Превышен предел префиксов или суффиксов" : "Prefix or suffix limit exceeded")
                    : (ru ? "Недопустимый набор свойств" : "Invalid modifier selection");
            return new RecombSideResultDto(side, modeName, false, gold, dust, 0, reason);
        }

        return new RecombSideResultDto(side, modeName, true, gold, dust, chanceBps, null);
    }

    static bool TryParsePair(
        string raw,
        CachedState state,
        bool ru,
        out Item item0,
        out ItemCatalog.BaseType bt0,
        out int[] modIndices0,
        out Item item1,
        out ItemCatalog.BaseType bt1,
        out int[] modIndices1,
        out string error)
    {
        item0 = default!;
        bt0 = default!;
        modIndices0 = [];
        item1 = default!;
        bt1 = default!;
        modIndices1 = [];
        error = ru ? "Некорректный формат пары предметов." : "Invalid item pair format.";

        string[] parts = raw.Split('|');
        if (parts.Length != 2) return false;

        if (!TryParseItemSpec(parts[0], state, ru, out item0, out bt0, out modIndices0, out error))
            return false;
        if (!TryParseItemSpec(parts[1], state, ru, out item1, out bt1, out modIndices1, out error))
            return false;

        return true;
    }

    static bool TryParseItemSpec(
        string spec,
        CachedState state,
        bool ru,
        out Item item,
        out ItemCatalog.BaseType bt,
        out int[] modIndices,
        out string error)
    {
        item = default!;
        bt = default!;
        modIndices = [];
        error = ru ? "Некорректное описание предмета." : "Invalid item specification.";

        string[] segs = spec.Split(':');
        if (segs.Length is < 2 or > 3) return false;

        if (!int.TryParse(segs[0], out int baseIdx) || baseIdx < 0 || baseIdx >= state.Bases.Length)
        {
            error = ru ? "Неизвестная база предмета." : "Unknown item base.";
            return false;
        }
        if (!int.TryParse(segs[1], out int ilvl) || ilvl is < 1 or > 100)
        {
            error = ru ? "Уровень предмета должен быть от 1 до 100." : "Item level must be between 1 and 100.";
            return false;
        }

        var baseEntry = state.Bases[baseIdx];
        bt = baseEntry.BaseType;
        if (IsRetiredSafe(bt.Id) || !bt.Supported)
        {
            error = ru ? "Выбранная база недоступна." : "Selected base is unavailable.";
            return false;
        }

        var parsedMods = new List<int>();
        var seen = new HashSet<int>();
        if (segs.Length == 3 && segs[2].Length > 0)
        {
            foreach (string tok in segs[2].Split('.'))
            {
                if (!int.TryParse(tok, out int mIdx) || mIdx < 0 || mIdx >= state.Mods.Length)
                {
                    error = ru ? "Неизвестное свойство в предмете." : "Unknown modifier on item.";
                    return false;
                }
                if (!seen.Add(mIdx))
                {
                    error = ru ? "Повторяющийся индекс свойства на предмете." : "Duplicate modifier index on item.";
                    return false;
                }
                var modEntry = state.Mods[mIdx];
                if (!modEntry.EligibleBaseSet.Contains(baseIdx))
                {
                    error = ru ? "Свойство не принадлежит выбранной базе." : "Modifier does not belong to the selected base.";
                    return false;
                }
                if (modEntry.Def.Level > ilvl)
                {
                    error = ru ? "Уровень свойства превышает уровень предмета." : "Modifier level exceeds item level.";
                    return false;
                }
                parsedMods.Add(mIdx);
            }
        }

        int prefixes = 0, suffixes = 0;
        var builtMods = new List<ItemMod>(parsedMods.Count);
        foreach (int mIdx in parsedMods)
        {
            var def = state.Mods[mIdx].Def;
            if (def.GenerationType == 1) prefixes++;
            else if (def.GenerationType == 2) suffixes++;
            int[] values = new int[def.Stats.Count];
            for (int s = 0; s < def.Stats.Count; s++)
            {
                var (min, max) = def.RangeAt(s);
                values[s] = min <= max ? min : max;
            }
            builtMods.Add(new ItemMod(ModSection.Explicit, def.Hash, values));
        }

        if (prefixes > baseEntry.MaxPrefix || suffixes > baseEntry.MaxSuffix)
        {
            error = ru ? "Превышено число префиксов или суффиксов для предмета." : "Item exceeds prefix or suffix capacity.";
            return false;
        }

        item = ItemCatalog.Create(bt) with
        {
            ItemLevel = (byte)ilvl,
            Rarity = builtMods.Count > 0 ? ItemRarity.Rare : ItemRarity.Normal,
            Identified = true,
            Mods = builtMods,
        };
        modIndices = [.. parsedMods];
        return true;
    }

    static bool TryParseOption(
        string raw,
        int modCount0,
        int modCount1,
        bool ru,
        out bool predictable,
        out int[] sel0,
        out int[] sel1,
        out string error)
    {
        predictable = true;
        sel0 = [];
        sel1 = [];
        error = ru ? "Некорректный формат варианта." : "Invalid option format.";

        int colon = raw.IndexOf(':');
        string modeTok = colon >= 0 ? raw[..colon] : raw;
        string rest = colon >= 0 ? raw[(colon + 1)..] : "";

        if (modeTok is "p" or ModePredictable) predictable = true;
        else if (modeTok is "u" or ModeUnpredictable) predictable = false;
        else return false;

        if (rest.Length == 0)
            return true;

        var list0 = new List<int>();
        var list1 = new List<int>();
        var seen0 = new HashSet<int>();
        var seen1 = new HashSet<int>();
        foreach (string pair in rest.Split(','))
        {
            if (pair.Length == 0) return false;
            string[] sc = pair.Split('.');
            if (sc.Length != 2) return false;
            if (!int.TryParse(sc[0], out int slot) || slot is not (0 or 1)) return false;
            if (!int.TryParse(sc[1], out int idx) || idx < 0) return false;
            if (slot == 0)
            {
                if (idx >= modCount0 || !seen0.Add(idx))
                {
                    error = ru ? "Некорректный индекс свойства первого предмета." : "Invalid modifier index for first item.";
                    return false;
                }
                list0.Add(idx);
            }
            else
            {
                if (idx >= modCount1 || !seen1.Add(idx))
                {
                    error = ru ? "Некорректный индекс свойства второго предмета." : "Invalid modifier index for second item.";
                    return false;
                }
                list1.Add(idx);
            }
        }

        sel0 = [.. list0];
        sel1 = [.. list1];
        return true;
    }

    public static bool AreClassesCompatible(string class0, string class1)
    {
        if (string.Equals(class0, class1, StringComparison.Ordinal)) return true;
        return NormalizeClassGroup(class0) == NormalizeClassGroup(class1);
    }

    public static string NormalizeClassGroup(string c) => c switch
    {
        "Thrusting One Hand Sword" => "One Hand Sword",
        "Rune Dagger" => "Dagger",
        "Warstaff" => "Staff",
        _ => c,
    };

    CachedState? GetOrBuildCache(bool historical = false)
    {
        if (IsDisposed) return null;
        if (ForceUnavailableForTest == true)
            return null;

        int rev = CurrentDataRevision();
        ref var slot = ref (historical ? ref _sentinelCache : ref _cache);
        var cached = Volatile.Read(ref slot);
        if (cached is not null && cached.Revision == rev && cached.Available)
            return cached;

        lock (_cacheLock)
        {
            if (IsDisposed) return null;
            cached = Volatile.Read(ref slot);
            if (cached is not null && cached.Revision == rev && cached.Available)
                return cached;

            var built = BuildCache(rev, historical);
            if (built.Available)
                Volatile.Write(ref slot, built);
            return built;
        }
    }

    CachedState BuildCache(int rev, bool historical)
    {
        var (costsFn, chanceFn) = historical ? (null, null) : ResolveSettlersDelegates();
        var catalog = TryGetProgramItems();
        // Only the Settlers side-by-side computation needs the optional station delegates.
        if (catalog is null || !historical && (costsFn is null || chanceFn is null))
            return new CachedState(rev, false, null, null, null, null, [], []);

        var rolls = TryGetProgramRolls(catalog);
        var bases = new List<BaseEntry>();
        var alternatives = new List<BaseEntry>();
        foreach (string className in historical ? Classes318 : PreferredClassRepresentativeOrder)
        {
            ItemCatalog.BaseType? picked = null, higher = null;
            foreach (var bt in catalog.All)
            {
                if (!bt.Supported || IsRetiredSafe(bt.Id)) continue;
                if (!string.Equals(bt.Class, className, StringComparison.Ordinal)) continue;
                if (!bt.Components.Contains("Mods") || bt.Unmodifiable) continue;
                if (bt.DropLevel <= 0) continue;
                if (historical && (bt.Id.Contains("Royale", StringComparison.Ordinal) || bt.Name.Contains("Playtest", StringComparison.Ordinal))) continue;
                if (historical && (higher == null || bt.DropLevel > higher.DropLevel)) higher = bt;
                if (picked is null || bt.DropLevel < picked.DropLevel || (bt.DropLevel == picked.DropLevel && string.CompareOrdinal(bt.Id, picked.Id) < 0))
                    picked = bt;
            }
            if (picked is null) continue;
            var probe = ItemCatalog.Create(picked) with { Rarity = ItemRarity.Rare, Identified = true };
            var (maxP, maxS) = rolls.RareMaxAffixes(probe);
            bases.Add(new BaseEntry(picked, maxP, maxS));
            if (higher != null && higher.Name != picked.Name)
                alternatives.Add(new BaseEntry(higher, maxP, maxS));
        }
        bases.AddRange(alternatives);

        // Gather eligible explicit modifiers across the selected bases.
        var modsByRow = new Dictionary<int, (ModCatalog.Mod Def, HashSet<int> BaseSet)>();
        var perBaseCount = new int[bases.Count * (historical ? 2 : 1)];
        foreach (var mod in catalog.Mods.All)
        {
            if (mod.Domain != 1 || mod.GenerationType is not (1 or 2)) continue;
            if (historical && (mod.Id.Contains("Veiled", StringComparison.OrdinalIgnoreCase)
                || mod.Id.StartsWith("RecombinatorSpecial", StringComparison.Ordinal))) continue;
            if (mod.Stats.Count == 0 || mod.Level is < 1 or > 100) continue;

            for (int bIdx = 0; bIdx < bases.Count; bIdx++)
            {
                int counter = historical && mod.GenerationType == 2 ? bases.Count + bIdx : bIdx;
                if (perBaseCount[counter] >= MaxModsPerBase && !modsByRow.ContainsKey(mod.Row))
                    continue;
                int weight = mod.WeightFor(bases[bIdx].BaseType.Tags);
                if (weight <= 0) continue;

                if (!modsByRow.TryGetValue(mod.Row, out var entry))
                {
                    if (modsByRow.Count >= (historical ? 768 : MaxModsCatalogTotal)) continue;
                    entry = (mod, new HashSet<int>());
                    modsByRow[mod.Row] = entry;
                }
                if (entry.BaseSet.Add(bIdx))
                    perBaseCount[counter]++;
            }
        }

        var modEntries = new List<ModEntry>(modsByRow.Count);
        foreach (var (def, baseSet) in modsByRow.Values.OrderBy(v => v.Def.GenerationType).ThenBy(v => v.Def.Level).ThenBy(v => v.Def.Row))
        {
            string labelRu = FormatModLabel(def, ru: true);
            string labelEn = FormatModLabel(def, ru: false);
            int[] baseArr = [.. baseSet.Order()];
            modEntries.Add(new ModEntry(
                def,
                labelRu,
                labelEn,
                [.. def.Families],
                baseArr,
                baseSet.ToImmutableHashSet()));
        }

        return new CachedState(
            rev,
            Available: bases.Count > 0 && modEntries.Count > 0,
            ItemCatalog: catalog,
            Rolls: rolls,
            ComputeCosts: costsFn,
            ComputeChance: chanceFn,
            Bases: [.. bases],
            Mods: [.. modEntries]);
    }

    string FormatModLabel(ModCatalog.Mod def, bool ru)
    {
        string side = def.GenerationType == 1
            ? (ru ? "Префикс" : "Prefix")
            : (ru ? "Суффикс" : "Suffix");

        string? formatted = null;
        if (_formatter is not null)
        {
            try
            {
                formatted = _formatter.FormatMod(def);
            }
            catch { }
        }

        if (string.IsNullOrWhiteSpace(formatted) || V14JsonStrict.HasCyrillic(formatted) && !ru)
            formatted = $"{side} ({(ru ? "ур." : "lvl")} {def.Level})";
        else if (ru)
            formatted = $"{side} ({def.Level}): {formatted}";
        else
            formatted = $"{side} ({def.Level}): {formatted}";

        return formatted.Length > 96 ? formatted[..96] : formatted;
    }

    (ComputeCostsDelegate?, ComputeChanceDelegate?) ResolveSettlersDelegates()
    {
        try
        {
            var type = AppDomain.CurrentDomain.GetAssemblies().Reverse()
                .Select(a => a.GetType(RecombinatorTypeName, throwOnError: false))
                .FirstOrDefault(t => t is not null);
            if (type is null) return (null, null);

            var costMethod = type.GetMethod(
                "ComputeCosts",
                BindingFlags.Public | BindingFlags.Static,
                binder: null,
                types: [typeof(Item), typeof(Item), typeof(IReadOnlyList<ModCatalog.Mod>), typeof(bool), typeof(ItemCatalog)],
                modifiers: null);

            var chanceMethod = type.GetMethod(
                "ComputePredictableChanceBps",
                BindingFlags.Public | BindingFlags.Static,
                binder: null,
                types: [typeof(Item), typeof(Item), typeof(IReadOnlyList<(ItemMod Mod, ModCatalog.Mod Def)>), typeof(ItemCatalog), typeof(ItemRolls)],
                modifiers: null);

            if (costMethod is null || chanceMethod is null)
                return (null, null);

            var costsDel = costMethod.CreateDelegate<ComputeCostsDelegate>();
            var chanceDel = chanceMethod.CreateDelegate<ComputeChanceDelegate>();
            return (costsDel, chanceDel);
        }
        catch (Exception ex)
        {
            _log($"[v14-49] Settlers RecombinatorService binding failed: {ex.Message}");
            return (null, null);
        }
    }

    static string UnavailableText(bool ru) =>
        ru ? "Расчёт недоступен" : "Calculation unavailable";

    int CurrentDataRevision()
    {
        if (RevisionOverrideForTest is { } ov) return ov;
        try { return GameData.Current.Revision; }
        catch { return -1; }
    }

    static ItemCatalog? TryGetProgramItems()
    {
        try { return Program.Items; }
        catch { return null; }
    }

    static ItemRolls TryGetProgramRolls(ItemCatalog catalog)
    {
        try
        {
            if (Program.Rolls is { } existing) return existing;
        }
        catch { }
        return new ItemRolls(catalog);
    }

    static bool IsRetiredSafe(string id)
    {
        try { return ItemDrops.IsRetired(id); }
        catch { return false; }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        if (Interlocked.Exchange(ref _subscribedToModules, 0) != 0)
        {
            try
            {
                if (Program.ServerModules is { } host)
                    host.Reloaded -= OnModulesReloaded;
            }
            catch { }
        }
        IDisposable? reg;
        V14Engine? v14;
        lock (_gate)
        {
            InvalidateCache();
            reg = _v14Registration;
            _v14Registration = null;
            v14 = _attachedV14;
            _attachedV14 = null;
        }
        v14?.DetachRecombinator(this);
        try { reg?.Dispose(); }
        catch { }
    }

    delegate (uint GoldCost, uint DustCost) ComputeCostsDelegate(
        Item item0,
        Item item1,
        IReadOnlyList<ModCatalog.Mod> selectedMods,
        bool predictableMode,
        ItemCatalog catalog);

    delegate uint ComputeChanceDelegate(
        Item item0,
        Item item1,
        IReadOnlyList<(ItemMod Mod, ModCatalog.Mod Def)> selected,
        ItemCatalog catalog,
        ItemRolls rolls);

    sealed record BaseEntry(ItemCatalog.BaseType BaseType, int MaxPrefix, int MaxSuffix);

    sealed record ModEntry(
        ModCatalog.Mod Def,
        string LabelRu,
        string LabelEn,
        int[] Families,
        int[] EligibleBaseIndices,
        ImmutableHashSet<int> EligibleBaseSet);

    sealed record CachedState(
        int Revision,
        bool Available,
        ItemCatalog? ItemCatalog,
        ItemRolls? Rolls,
        ComputeCostsDelegate? ComputeCosts,
        ComputeChanceDelegate? ComputeChance,
        BaseEntry[] Bases,
        ModEntry[] Mods);
}
