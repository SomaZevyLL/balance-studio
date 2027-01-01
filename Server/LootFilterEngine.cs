using System.Text;
using System.Text.RegularExpressions;
namespace BalanceStudio;

internal sealed class LootFilterEngine
{
    internal const string Start = "# === LocalExile Balance Studio Priority Block ===";
    const string End = "# === End LocalExile Balance Studio Priority Block ===";
    internal const string Fields = "Class BaseType Rarity ItemLevel AreaLevel DropLevel Sockets LinkedSockets Quality Corrupted FracturedItem SynthesisedItem StackSize MapTier GemLevel Mirrored HasInfluence MemoryStrands Foulborn Replica BlightedMap UberBlightedMap TransfiguredGem SocketGroup Width Height";

    static readonly string[] Rarities = ["Normal", "Magic", "Rare", "Unique"];
    static readonly HashSet<string> InfluenceNames = new(StringComparer.Ordinal)
        { "Shaper", "Elder", "Crusader", "Redeemer", "Hunter", "Warlord", "None" };
    static readonly HashSet<string> BoolFields = new(StringComparer.Ordinal)
        { "Corrupted", "FracturedItem", "SynthesisedItem", "Mirrored", "Foulborn", "Replica", "BlightedMap", "UberBlightedMap", "TransfiguredGem" };
    static readonly HashSet<string> NumericFields = new(StringComparer.Ordinal)
        { "ItemLevel", "AreaLevel", "DropLevel", "Sockets", "LinkedSockets", "Quality", "StackSize", "MapTier", "GemLevel", "MemoryStrands", "Width", "Height" };
    static readonly Regex SocketGroupRegex = new(@"\A([1-6])?([RGBWAD]+)\z", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly string[] QuestClasses = ["Quest Items", "Labyrinth Items", "Labyrinth Trinkets", "Labyrinth Map Items", "Heist Targets", "Cursed Ducat"];
    static readonly string[] MapExtraClasses = ["Expedition Logbooks", "Contracts", "Blueprints", "Sanctum Research", "Chart"];
    static readonly string[] League329FallbackClasses = ["Idols", "Wombgifts", "Chart", "Charms"];
    static readonly string[] SpecialMapBases = ["Valdo Map", "Nightmare Map", "Shaper Guardian Map", "Vaal Temple Map"];
    static readonly string[] CampaignCurrencyBases = ["Orb of Transmutation", "Orb of Augmentation", "Orb of Alchemy", "Orb of Alteration", "Portal Scroll", "Scroll of Wisdom"];

    record Block(string Name, bool Show, int Tier, FilterStyle Style, FilterCondition[] Conditions, string[] Bases, string Reason);

    readonly List<Block> blocks = [];
    readonly LootFilterConfig config;
    readonly FilterStyle[] styles;
    readonly int changes;
    readonly Dictionary<(string Base, string Block), (int Original, int Effective)> dropTiers = new();
    readonly string[] unlocks;
    readonly IReadOnlySet<string>? validBases;

    static readonly int[] CurrencyMaxTier = [10, 9, 6, 4, 2, 2, 2];
    static readonly int[] StandardMaxTier = [10, 9, 6, 4, 2, 1, 0];
    static readonly int[] ScarabMaxTier = [10, 9, 6, 4, 3, 2, 1];
    static readonly int[] ChaseGemMaxTier = [10, 9, 6, 4, 2, 1, 1];
    static readonly int[] LeagueMaxTier = [10, 9, 6, 4, 3, 2, 1];
    static readonly int[] GoldMaxTier = [10, 9, 6, 4, 4, 4, 4];
    static readonly int[] RareBaseMaxTier = [10, 9, 4, 2, 1, 0, -1];
    static readonly int[] VendorMaxTier = [10, 9, 4, 2, -1, -1, -1];

    internal static int MaxTierFor(string group, int strictness)
    {
        int s = Math.Clamp(strictness, 0, 6);
        return group switch
        {
            // Chaos (T2), Divine (T1), Mirror (T0) remain Show through S6 even at StackSize == 1.
            "currency" => CurrencyMaxTier[s],
            "scarab" or "fragment" => ScarabMaxTier[s],
            "awakened" or "affliction" => ChaseGemMaxTier[s],
            "league" => LeagueMaxTier[s],
            "gold" => GoldMaxTier[s],
            "base" => RareBaseMaxTier[s],
            "vendor" or "chance" => VendorMaxTier[s],
            _ => StandardMaxTier[s],
        };
    }

    static string[] SanitizeBases(string[] bases, IReadOnlySet<string>? valid)
    {
        int keep = 0;
        for (int i = 0; i < bases.Length; i++)
            if (LootFilterCatalog.IsValidBaseType(bases[i], valid)) keep++;
        if (keep == bases.Length) return bases;
        if (keep == 0) return [];
        var filtered = new string[keep];
        int j = 0;
        for (int i = 0; i < bases.Length; i++)
            if (LootFilterCatalog.IsValidBaseType(bases[i], valid)) filtered[j++] = bases[i];
        return filtered;
    }

    static string[] ParseValues(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return [];
        if (!raw.Contains('"')) return [raw];
        var list = new List<string>();
        int i = 0;
        while (i < raw.Length)
        {
            while (i < raw.Length && char.IsWhiteSpace(raw[i])) i++;
            if (i >= raw.Length) break;
            if (raw[i] != '"') return [];
            i++;
            var sb = new StringBuilder();
            bool closed = false;
            while (i < raw.Length)
            {
                char ch = raw[i++];
                if (ch == '\\' && i < raw.Length) { sb.Append(raw[i++]); continue; }
                if (ch == '"') { closed = true; break; }
                sb.Append(ch);
            }
            if (!closed || sb.Length == 0) return [];
            list.Add(sb.ToString());
        }
        return [.. list];
    }

    static string JoinQuoted(IEnumerable<string> values) =>
        string.Join(" ", values.Select(Quote));

    static void Require(bool ok)
    {
        if (!ok) throw new InvalidDataException("filter_invalid");
    }

    static string Quote(string value)
    {
        Require(!string.IsNullOrWhiteSpace(value) && value.Length <= 300 && !value.Any(char.IsControl));
        return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }

    static string Condition(FilterCondition c)
    {
        Require(Fields.Split().Contains(c.Field));
        if (c.Field is "Class" or "BaseType")
        {
            Require(c.Op is "==" or "!=");
            var values = ParseValues(c.Value);
            Require(values.Length > 0);
            return c.Field + " " + c.Op + " " + JoinQuoted(values);
        }
        if (BoolFields.Contains(c.Field))
        {
            Require(c.Value is "True" or "False" && c.Op == "==");
            return c.Field + " " + c.Value;
        }
        if (c.Field == "HasInfluence")
        {
            Require(c.Op is "==" or "!=");
            if (c.Value == "True")
                return "HasInfluence Shaper Elder Crusader Redeemer Hunter Warlord";
            if (c.Value is "False" or "None")
                return "HasInfluence None";
            var tokens = c.Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            Require(tokens.Length > 0 && tokens.All(InfluenceNames.Contains));
            return (c.Op == "!=" ? "HasInfluence != " : "HasInfluence ") + string.Join(" ", tokens);
        }
        if (c.Field == "SocketGroup")
        {
            Require(c.Op is "==" or ">=" or "<=" or ">" or "<" or "=" or "!=");
            Require(SocketGroupRegex.IsMatch(c.Value));
            return $"SocketGroup {c.Op} {c.Value.ToUpperInvariant()}";
        }
        Require(c.Op is "==" or ">=" or "<=");
        Require(c.Field == "Rarity" ? Rarities.Contains(c.Value) :
            int.TryParse(c.Value, out int n) && n.ToString() == c.Value && n >= 0 &&
            n <= (c.Field is "Sockets" or "LinkedSockets" or "Width" or "Height" ? 6 : 1000000));
        return $"{c.Field} {c.Op} {c.Value}";
    }

    static bool MatchSocketGroup(string op, string pattern, FilterDrop d)
    {
        var m = SocketGroupRegex.Match(pattern);
        if (!m.Success) return false;
        int minSize = m.Groups[1].Success ? m.Groups[1].Value[0] - '0' : m.Groups[2].Value.Length;
        string req = m.Groups[2].Value.ToUpperInvariant();
        string actual = (d.SocketGroup ?? "").ToUpperInvariant();
        if (actual.Length == 0) return op == "!=";

        Span<int> need = stackalloc int[6];
        Span<int> have = stackalloc int[6];
        static int Slot(char ch) => ch switch { 'R' => 0, 'G' => 1, 'B' => 2, 'W' => 3, 'A' => 4, 'D' => 5, _ => -1 };
        foreach (char ch in req) { int s = Slot(ch); if (s >= 0) need[s]++; }
        foreach (char ch in actual) { int s = Slot(ch); if (s >= 0) have[s]++; }

        bool contains = Math.Max(d.LinkedSockets, actual.Length) >= minSize;
        if (contains)
        {
            for (int i = 0; i < 6; i++)
                if (have[i] < need[i]) { contains = false; break; }
        }
        bool exact = actual.Length == req.Length;
        if (exact)
        {
            for (int i = 0; i < 6; i++)
                if (have[i] != need[i]) { exact = false; break; }
        }
        return op switch
        {
            "==" or "=" => exact,
            "!=" => !exact,
            ">=" => contains,
            ">" => contains && Math.Max(d.LinkedSockets, actual.Length) > minSize,
            "<=" => Math.Max(d.LinkedSockets, actual.Length) <= minSize,
            "<" => Math.Max(d.LinkedSockets, actual.Length) < minSize,
            _ => false,
        };
    }

    static bool Match(FilterCondition c, FilterDrop d)
    {
        if (c.Field == "Class")
        {
            var vals = ParseValues(c.Value);
            bool hit = Array.IndexOf(vals, d.Class) >= 0;
            return c.Op == "!=" ? !hit : hit;
        }
        if (c.Field == "BaseType")
        {
            var vals = ParseValues(c.Value);
            bool hit = Array.IndexOf(vals, d.BaseType) >= 0;
            return c.Op == "!=" ? !hit : hit;
        }
        if (c.Field == "Rarity")
        {
            if (c.Op == "==") return d.Rarity == c.Value;
            int diff = Array.IndexOf(Rarities, d.Rarity) - Array.IndexOf(Rarities, c.Value);
            return c.Op == ">=" ? diff >= 0 : diff <= 0;
        }
        if (BoolFields.Contains(c.Field))
        {
            bool flag = c.Field switch
            {
                "Corrupted" => d.Corrupted,
                "FracturedItem" => d.FracturedItem,
                "SynthesisedItem" => d.SynthesisedItem,
                "Mirrored" => d.Mirrored,
                "Foulborn" => d.Foulborn,
                "Replica" => d.Replica,
                "BlightedMap" => d.BlightedMap,
                "UberBlightedMap" => d.UberBlightedMap,
                _ => d.TransfiguredGem,
            };
            return (flag ? "True" : "False") == c.Value;
        }
        if (c.Field == "HasInfluence")
        {
            bool wantAny = c.Value is not ("False" or "None");
            bool hit = wantAny ? d.HasInfluence : !d.HasInfluence;
            return c.Op == "!=" ? !hit : hit;
        }
        if (c.Field == "SocketGroup")
            return MatchSocketGroup(c.Op, c.Value, d);

        int num = c.Field switch
        {
            "ItemLevel" => d.ItemLevel,
            "AreaLevel" => d.AreaLevel,
            "DropLevel" => d.DropLevel,
            "Sockets" => d.Sockets,
            "LinkedSockets" => d.LinkedSockets,
            "Quality" => d.Quality,
            "StackSize" => d.StackSize,
            "MapTier" => d.MapTier,
            "GemLevel" => d.GemLevel,
            "MemoryStrands" => d.MemoryStrands,
            "Width" => d.Width,
            "Height" => d.Height,
            _ => throw new InvalidDataException("filter_invalid"),
        };
        int target = int.Parse(c.Value);
        return c.Op switch { "==" => num == target, ">=" => num >= target, "<=" => num <= target, _ => false };
    }

    static string Paint(FilterStyle s)
    {
        static string Color(int[] rgba)
        {
            Require(rgba.Length == 4 && rgba.All(n => n is >= 0 and <= 255));
            return string.Join(" ", rgba);
        }
        Require(s.Font is >= 18 and <= 45 && s.Size is >= 0 and <= 2 && s.Sound is >= 0 and <= 16 && s.Volume is >= 0 and <= 300
            && (s.Beam == "" || FilterStyle.Colors.Contains(s.Beam)) && (s.Icon == "" || FilterStyle.Colors.Contains(s.Icon))
            && FilterStyle.Shapes.Contains(s.Shape));
        string text = $"    SetTextColor {Color(s.Text)}\n    SetBorderColor {Color(s.Border)}\n    SetBackgroundColor {Color(s.Background)}\n    SetFontSize {s.Font}\n";
        if (s.Beam != "") text += $"    PlayEffect {s.Beam}{(s.Temp ? " Temp" : "")}\n";
        if (s.Icon != "") text += $"    MinimapIcon {s.Size} {s.Icon} {s.Shape}\n";
        if (s.Custom != "")
        {
            Require(Regex.IsMatch(s.Custom, @"\A[\w -]{1,100}\.(wav|mp3|ogg)\z", RegexOptions.IgnoreCase));
            if (s.Sound > 0) text += $"    PlayAlertSound {s.Sound} {s.Volume}\n";
            text += $"    CustomAlertSoundOptional {Quote(s.Custom)} {s.Volume}\n";
        }
        else if (s.Sound > 0) text += $"    PlayAlertSound {s.Sound} {s.Volume}\n";
        if (s.DisableDropSound) text += "    DisableDropSound\n";
        return text;
    }

    FilterStyle StyleFor(string group, int tier, bool show, string key)
    {
        FilterStyle raw;
        if (config.Looks.TryGetValue(key, out var customLook))
            raw = customLook;
        else if (!show)
            raw = LootFilterStyles.ResolveStyle(config.Theme, "hidden", 11);
        else if (config.Styles.TryGetValue(tier, out var overrideStyle))
            raw = overrideStyle;
        else
            raw = LootFilterStyles.ResolveStyle(config.Theme, LootFilterStyles.FamilyForGroup(group), tier);

        if (config.Temporary) raw = raw with { Temp = true };
        Paint(raw);
        return raw;
    }

    FilterStyle FamilyStyle(string family, int tier, bool show = true)
    {
        var s = show
            ? LootFilterStyles.ResolveStyle(config.Theme, family, tier)
            : LootFilterStyles.ResolveStyle(config.Theme, "hidden", 11);
        if (config.Temporary) s = s with { Temp = true };
        Paint(s);
        return s;
    }

    internal LootFilterEngine(LootFilterConfig cfg, IEnumerable<FilterRow> catalog, string[]? patch = null, IReadOnlySet<string>? validBaseTypes = null)
    {
        config = cfg;
        validBases = validBaseTypes ?? LootFilterCatalog.ValidBaseTypes();
        Require(cfg.Theme is >= 0 and < LootFilterStyles.ThemeCount && cfg.Strictness is >= 0 and <= 6 && cfg.Rules.Length <= 200 &&
            cfg.Overrides.Values.All(t => t is >= 0 and <= 11));
        styles = FilterStyle.Palette(cfg.Theme);
        foreach (var (tier, style) in cfg.Styles)
        {
            Require(tier is >= 0 and <= 11);
            Paint(style);
            styles[tier] = style;
        }
        FilterStyle Look(FilterStyle style) => cfg.Temporary ? style with { Temp = true } : style;

        // 1. Custom Rules (always first so user rules win)
        foreach (var rule in cfg.Rules)
        {
            Require(rule.Tier is >= 0 and <= 11 && rule.Conditions.Length is > 0 and <= 32);
            Quote(rule.Name);
            foreach (var c in rule.Conditions) Condition(c);
            var style = Look(rule.Style ?? styles[rule.Tier]);
            Paint(style);
            if (rule.Enabled && patch == null)
            {
                // Skip custom rules targeting unknown BaseTypes so the client accepts the filter.
                if (rule.Conditions.Any(c => c.Field == "BaseType" && ParseValues(c.Value).Any(v => !LootFilterCatalog.IsValidBaseType(v, validBases))))
                    continue;
                // An invalid Class must never turn a restricted Hide into an unconditional one.
                if (rule.Conditions.Any(c => c.Field == "Class" && ParseValues(c.Value).Any(v => !LootFilterCatalog.ClassMap().Values.Contains(v))))
                    throw new InvalidDataException("filter_invalid");
                blocks.Add(new(rule.Name, rule.Show, rule.Tier, style, rule.Conditions, [], "custom"));
            }
        }

        int Tier(FilterRow r) => r.Auto == FilterRow.Off ? FilterRow.Off :
            cfg.Overrides.GetValueOrDefault(r.Id, cfg.Overrides.GetValueOrDefault("@" + r.Group, r.Auto));
        bool Selected(FilterRow r) => patch == null || r.Priority != "" && patch.Contains(r.Priority)
            || r.Unique && r.TierShifted && patch.Contains("unique");
        var included = catalog.ToList();
        // Cosmetics are direct account grants. Their names are not valid client BaseTypes.
        unlocks = included.Where(r => r.Group == "mtx" && Selected(r)).Select(r => "# MTX / account unlock / " + r.Name + " / T" + Tier(r)).ToArray();

        // Select patch bases before choosing a winner, so an unchanged sibling can still outrank a disabled one.
        var rows = new List<FilterRow>();
        foreach (var pool in included.Where(r => r.Group != "mtx" && LootFilterCatalog.IsValidBaseType(r.Base, validBases))
            .GroupBy(r => (r.Base, r.Unique, r.Quality, Scope: r.Group is "campaign" or "chance" or "vendor" ? r.Group : "")))
        {
            if (!pool.Any(Selected)) continue;
            var winner = pool.MinBy(Tier)!;
            rows.Add(winner);
            if (winner.Unique || pool.Any(r => r.TierShifted))
                dropTiers[(winner.Base, winner.Group + ":" + Tier(winner))] = (pool.Min(r => r.BaseTier), pool.Min(r => r.EffectiveTier));
        }
        changes = rows.Count(r => r.Changed);

        // Build grouped catalog blocks keyed by group so we can emit them in exact 15-section NeverSink order.
        var catalogBlocks = new List<Block>();
        foreach (var g in rows.OrderByDescending(r => r.Unique).ThenByDescending(r => r.Quality)
            .ThenByDescending(r => r.Group switch { "vendor" => 3, "campaign" => 2, "chance" => 1, _ => 0 })
            .ThenBy(Tier)
            .GroupBy(r => (r.Group, r.Unique, r.Quality, t: Tier(r), disabled: r.Auto == FilterRow.Off,
                reason: cfg.Overrides.ContainsKey(r.Id) || cfg.Overrides.ContainsKey("@" + r.Group) ? "manual" : r.Changed ? "balance" : "auto")))
        {
            var k = g.Key;
            List<FilterCondition> conditions = [];
            if (k.Unique) conditions.Add(new("Rarity", "==", "Unique"));
            else if (k.Group == "vendor") conditions.Add(new("Sockets", "==", "6"));
            else if (k.Group == "campaign") conditions.Add(new("AreaLevel", "<=", "67"));
            else if (k.Group == "chance") conditions.Add(new("Rarity", "==", "Normal"));
            else if (k.Group == "base") conditions.Add(new("Rarity", "==", "Rare"));
            else if (k.Group is "cluster" or "map") conditions.Add(new("Rarity", "<=", "Rare"));
            if (k.Group == "base") conditions.Add(new("AreaLevel", ">=", "68"));
            if (k.Quality > 0) conditions.Add(new("Quality", ">=", k.Quality.ToString()));

            string key = k.Group + ":" + k.t;
            bool show = !k.disabled && cfg.Visibility.GetValueOrDefault(key,
                k.t < FilterRow.Off && (patch != null || k.t <= MaxTierFor(k.Group, cfg.Strictness)));
            var look = StyleFor(k.Group, k.t, show, key);
            foreach (var chunk in g.Select(r => r.Base).Chunk(12))
                catalogBlocks.Add(new(key, show, k.t, look, [.. conditions], chunk, k.reason));
        }

        if (patch != null)
        {
            blocks.AddRange(catalogBlocks);
            return;
        }

        bool GroupOf(Block b, string grp) => b.Name.StartsWith(grp + ":", StringComparison.Ordinal);
        bool hasGold = rows.Any(r => r.Group == "gold");
        bool hasCurrency = rows.Any(r => r.Group == "currency");
        bool hasMaps = rows.Any(r => r.Group == "map");
        bool hasScarabs = rows.Any(r => r.Group == "scarab" || r.Group == "fragment");

        // 2. Quest & Safety (always Show, including 3.29 Cursed Ducat)
        blocks.Add(new("quest:0", true, 0, FamilyStyle("quest", 0),
            [new("Class", "==", JoinQuoted(QuestClasses))], [], "safety"));

        // 3. Multi-tier Gold (descending StackSize thresholds)
        if (hasGold && LootFilterCatalog.IsValidBaseType("Gold", validBases))
        {
            var gold = rows.First(r => r.Group == "gold");
            string goldKey = "gold:" + Tier(gold);
            bool goldOverride = cfg.Visibility.ContainsKey(goldKey);
            bool manual = goldOverride || cfg.Overrides.ContainsKey(gold.Id) || cfg.Overrides.ContainsKey("@gold") || cfg.Looks.ContainsKey(goldKey);
            if (manual)
                blocks.AddRange(catalogBlocks.Where(b => GroupOf(b, "gold")));
            else
            {
                // Gold is frequent. Reserve the largest plate for piles above 3000.
                foreach (var (min, tier, maxStrictness) in new[] { (3001, 1, 6), (500, 2, 6), (150, 3, 5), (50, 4, 4), (1, 5, 3) })
                {
                    bool show = cfg.Strictness <= maxStrictness;
                    blocks.Add(new("gold:" + tier, show, tier, StyleFor("gold", tier, show, "gold:" + tier),
                        [new("StackSize", ">=", min.ToString())], ["Gold"], "auto"));
                }
            }
        }

        // 4. High-Value Exotics & Special Gear (6L, Mirrored, Foulborn, Replica, Enshrouded, Synth, Fractured, MemoryStrands, Q24+)
        blocks.Add(new("exotic:6link", true, 0, FamilyStyle("unique", 0), [new("LinkedSockets", "==", "6")], [], "safety"));
        // Pin explicit tier/visibility choices before generic stack, map and equipment rules.
        // Safety guards above still protect quests and six-links.
        bool Pinned(Block b) => b.Reason == "manual" || b.Tier == FilterRow.Off || cfg.Visibility.ContainsKey(b.Name);
        blocks.AddRange(catalogBlocks.Where(b => !GroupOf(b, "gold") && Pinned(b)));
        catalogBlocks.RemoveAll(Pinned);
        blocks.Add(new("exotic:mirrored", true, 0, FamilyStyle("currency", 0), [new("Mirrored", "==", "True")], [], "safety"));
        blocks.Add(new("exotic:foulborn", true, 0, FamilyStyle("league329", 0), [new("Foulborn", "==", "True")], [], "safety"));
        blocks.Add(new("exotic:replica", true, 1, FamilyStyle("unique", 1), [new("Replica", "==", "True")], [], "safety"));
        blocks.Add(new("exotic:enshrouded", true, 1, FamilyStyle("league329", 1), [new("Class", "==", "Enshrouded Items")], [], "auto"));
        blocks.Add(new("exotic:synthesised", true, 1, FamilyStyle("craft", 1), [new("SynthesisedItem", "==", "True")], [], "safety"));
        blocks.Add(new("exotic:fractured", true, 2, FamilyStyle("craft", 2), [new("FracturedItem", "==", "True")], [], "safety"));
        blocks.Add(new("exotic:memorystrands", true, 2, FamilyStyle("craft", 2), [new("MemoryStrands", ">=", "1")], [], "safety"));
        blocks.Add(new("exotic:quality24", true, 2, FamilyStyle("craft", 2), [new("Rarity", "<=", "Rare"), new("Quality", ">=", "24")], [], "auto"));

        // 5. Currency (visible T0..T2+ + explicitly disabled T11) -> Stacked Currency Rescue -> Leveling Exceptions -> hidden low tiers
        // Zero StackSize>=2 restriction on currency:0: Mirror, Divine, and Chaos always remain Show through S6 at StackSize == 1.
        blocks.AddRange(catalogBlocks.Where(b => GroupOf(b, "currency") && b.Show));
        if (hasCurrency)
        {
            if (cfg.Strictness >= 4)
            {
                var scraps = SanitizeBases(["Scroll of Wisdom", "Portal Scroll", "Scroll Fragment",
                    "Transmutation Shard", "Alteration Shard", "Alchemy Shard", "Binding Shard"], validBases);
                if (scraps.Length > 0)
                    blocks.Add(new("currency:scraps", false, 10, FamilyStyle("currency", 10, false),
                        [new("AreaLevel", ">=", "68")], scraps, "auto"));
            }
            if (cfg.Strictness >= 2)
                blocks.Add(new("currency:stack10", true, 2, FamilyStyle("currency", 2),
                    [new("Class", "==", "Stackable Currency"), new("StackSize", ">=", "10")], [], "auto"));
            if (cfg.Strictness is >= 3 and <= 5)
                blocks.Add(new("currency:stack5", true, 3, FamilyStyle("currency", 3),
                    [new("Class", "==", "Stackable Currency"), new("StackSize", ">=", "5")], [], "auto"));
            if (cfg.Strictness is >= 3 and <= 4)
                blocks.Add(new("currency:stack3", true, 4, FamilyStyle("currency", 4),
                    [new("Class", "==", "Stackable Currency"), new("StackSize", ">=", "3")], [], "auto"));
            var campCurr = SanitizeBases(CampaignCurrencyBases, validBases);
            if (campCurr.Length > 0)
                blocks.Add(new("currency:campaign", true, 4, FamilyStyle("leveling", 4),
                    [new("Class", "==", "Stackable Currency"), new("AreaLevel", "<=", "67")], campCurr, "auto"));
        }
        blocks.AddRange(catalogBlocks.Where(b => GroupOf(b, "currency") && !b.Show));

        // 6. Maps Progression + Special Maps (Blighted, Ravaged, Valdo, Nightmare, Guardian, Vaal Temple, Logbooks, Contracts, Blueprints, Charts)
        blocks.Add(new("map:uberblighted", true, 0, LootFilterStyles.ResolveEndgameMapStyle(config.Theme) with { Temp = config.Temporary }, [new("UberBlightedMap", "==", "True")], [], "auto"));
        blocks.Add(new("map:blighted", true, 1, FamilyStyle("map", 1), [new("BlightedMap", "==", "True")], [], "auto"));
        if (hasMaps)
        {
            var spMaps = SanitizeBases(SpecialMapBases, validBases);
            if (spMaps.Length > 0)
            {
                var spStyle = LootFilterStyles.ResolveEndgameMapStyle(config.Theme);
                if (config.Temporary) spStyle = spStyle with { Temp = true };
                blocks.Add(new("map:special", true, 0, spStyle, [new("Class", "==", "Maps")], spMaps, "auto"));
            }
        }
        blocks.Add(new("map:sidecontent", true, 1, FamilyStyle("map", 1),
            [new("Class", "==", JoinQuoted(MapExtraClasses))], [], "auto"));
        blocks.Add(new("map:tier17", true, 0, LootFilterStyles.ResolveEndgameMapStyle(config.Theme) with { Temp = config.Temporary },
            [new("Class", "==", "Maps"), new("MapTier", ">=", "17")], [], "auto"));
        blocks.Add(new("map:tier16", true, 0, FamilyStyle("map", 0), [new("Class", "==", "Maps"), new("MapTier", ">=", "16")], [], "auto"));
        blocks.Add(new("map:tier11", cfg.Strictness <= 5, 1, FamilyStyle("map", 1, cfg.Strictness <= 5),
            [new("Class", "==", "Maps"), new("MapTier", ">=", "11")], [], "auto"));
        blocks.Add(new("map:tier6", cfg.Strictness <= 4, 2, FamilyStyle("map", 2, cfg.Strictness <= 4),
            [new("Class", "==", "Maps"), new("MapTier", ">=", "6")], [], "auto"));
        blocks.Add(new("map:tier1", cfg.Strictness <= 4, 3, FamilyStyle("map", 3, cfg.Strictness <= 4),
            [new("Class", "==", "Maps"), new("MapTier", ">=", "1")], [], "auto"));

        blocks.AddRange(catalogBlocks.Where(b => GroupOf(b, "map")));

        // 7. Scarabs, Allflame Embers & Fragments (+ stacked boost)

        blocks.AddRange(catalogBlocks.Where(b => (GroupOf(b, "scarab") || GroupOf(b, "fragment")) && b.Show));
        if (hasScarabs && cfg.Strictness >= 3)
        {
            blocks.Add(new("scarab:stack5", true, 2, FamilyStyle("scarab", 2),
                [new("Class", "==", "Map Fragments"), new("StackSize", ">=", "5")], [], "auto"));
            blocks.Add(new("scarab:stack3", true, 3, FamilyStyle("scarab", 3),
                [new("Class", "==", "Map Fragments"), new("StackSize", ">=", "3")], [], "auto"));
        }
        blocks.Add(new("league:allflame", true, 2, FamilyStyle("league329", 2),
            [new("Class", "==", "Embers of the Allflame")], [], "auto"));
        blocks.AddRange(catalogBlocks.Where(b => (GroupOf(b, "scarab") || GroupOf(b, "fragment")) && !b.Show));

        // 8. Divination Cards
        blocks.AddRange(catalogBlocks.Where(b => GroupOf(b, "card")));

        // 9. Uniques (with TierShifted intact) + Affliction
        blocks.AddRange(catalogBlocks.Where(b => GroupOf(b, "unique") || GroupOf(b, "affliction")));

        // 10. Gems (Awakened / Exceptional / Transfigured / 20–21 / Quality)
        blocks.AddRange(catalogBlocks.Where(b => GroupOf(b, "awakened")));
        blocks.Add(new("gem:transfigured", true, 1, FamilyStyle("gem", 1), [new("TransfiguredGem", "==", "True")], [], "auto"));
        blocks.Add(new("gem:lvl21", true, 0, FamilyStyle("gem", 0), [new("GemLevel", ">=", "21")], [], "auto"));
        blocks.Add(new("gem:lvl20", true, 1, FamilyStyle("gem", 1), [new("GemLevel", ">=", "20")], [], "auto"));
        blocks.Add(new("gem:q20", true, 1, FamilyStyle("gem", 1), [new("Rarity", "<=", "Rare"), new("Quality", ">=", "20"), new("Class", "==", JoinQuoted(["Skill Gems", "Support Gems"]))], [], "auto"));
        bool showQ14 = cfg.Strictness <= 4;
        blocks.Add(new("gem:q14", showQ14, 2, FamilyStyle("gem", 2, showQ14), [new("Rarity", "<=", "Rare"), new("Quality", ">=", "14"), new("Class", "==", JoinQuoted(["Skill Gems", "Support Gems"]))], [], "auto"));
        blocks.AddRange(catalogBlocks.Where(b => GroupOf(b, "gem") || GroupOf(b, "quality")));

        // 11. 3.29 League Items (Idols, Wombgifts, Charts, Charms)
        blocks.AddRange(catalogBlocks.Where(b => GroupOf(b, "league")));
        blocks.Add(new("league:329", true, 2, FamilyStyle("league329", 2),
            [new("Class", "==", JoinQuoted(League329FallbackClasses))], [], "auto"));

        // 12. Cluster Jewels, Jewels, Flasks, Tinctures
        blocks.AddRange(catalogBlocks.Where(b => GroupOf(b, "cluster") || GroupOf(b, "jewel")));

        // 13. 5L / 6S / RGB Vendor / Influenced / ilvl 84–86 Craft Bases & Rare Equipment
        blocks.AddRange(catalogBlocks.Where(b => GroupOf(b, "vendor") || GroupOf(b, "chance")));
        bool show5L = cfg.Strictness <= 3;
        blocks.Add(new("vendor:5link", show5L, 2, FamilyStyle("vendor", 2, show5L), [new("LinkedSockets", "==", "5")], [], "auto"));
        bool showRgb = cfg.Strictness <= 2;
        blocks.Add(new("vendor:rgb", showRgb, 4, FamilyStyle("vendor", 4, showRgb),
            [new("SocketGroup", ">=", "3RGB"), new("Width", "<=", "2"), new("Height", "<=", "2")], [], "auto"));
        blocks.Add(new("craft:influenced", true, 2, FamilyStyle("craft", 2),
            [new("HasInfluence", "==", "True")], [], "auto"));
        bool show86 = cfg.Strictness <= 4;
        blocks.Add(new("craft:ilvl86", show86, 3, FamilyStyle("craft", 3, show86),
            [new("Rarity", "<=", "Rare"), new("ItemLevel", ">=", "86")], [], "auto"));
        blocks.AddRange(catalogBlocks.Where(b => GroupOf(b, "craft") || GroupOf(b, "base")));

        // 14. Campaign Leveling (AreaLevel <= 67)
        blocks.AddRange(catalogBlocks.Where(b => GroupOf(b, "campaign")));

        // 15. Clean Hide (Font 18 + DisableDropSound) / Unknown Safety Net (S0)
        bool showDefault = cfg.Visibility.GetValueOrDefault("default:4", cfg.Strictness == 0);
        var defaultLook = StyleFor(showDefault ? "default" : "hidden", showDefault ? 4 : 11, showDefault, "default:4");
        blocks.Add(new("Default", showDefault, 4, defaultLook, [], [], "default"));
    }

    Block FindBlock(FilterDrop drop)
    {
        for (int i = 0; i < blocks.Count; i++)
        {
            var x = blocks[i];
            if (x.Bases.Length > 0 && Array.IndexOf(x.Bases, drop.BaseType) < 0) continue;
            bool ok = true;
            for (int j = 0; j < x.Conditions.Length; j++)
            {
                if (!Match(x.Conditions[j], drop)) { ok = false; break; }
            }
            if (ok) return x;
        }
        return blocks[^1];
    }

    internal (bool Show, string Rule, string Reason) Explain(FilterDrop drop)
    {
        var b = FindBlock(drop);
        return (b.Show, b.Name, !b.Show && b.Reason == "auto" && b.Tier < FilterRow.Off ? "strictness" : b.Reason);
    }

    internal bool EvaluateShow(FilterDrop drop) => FindBlock(drop).Show;

    internal object Evaluate(FilterDrop drop)
    {
        var b = FindBlock(drop);
        var (baseTier, effectiveTier) = b.Reason != "custom" && dropTiers.TryGetValue((drop.BaseType, b.Name), out var shift)
            ? shift : (b.Tier, b.Tier);
        var trace = new List<object>(b.Conditions.Length + 1);
        for (int i = 0; i < b.Conditions.Length; i++)
        {
            var c = b.Conditions[i];
            trace.Add(new { Expr = Condition(c), Passed = Match(c, drop) });
        }
        if (b.Bases.Length > 0)
            trace.Add(new { Expr = $"BaseType == \"{drop.BaseType}\"", Passed = Array.IndexOf(b.Bases, drop.BaseType) >= 0 });
        string effectiveReason = !b.Show && b.Reason == "auto" && b.Tier < FilterRow.Off ? "strictness" : b.Reason;
        return new
        {
            Drop = drop,
            b.Show,
            b.Name,
            b.Tier,
            b.Style,
            b.Reason,
            effectiveReason,
            baseTier,
            effectiveTier,
            tierShifted = baseTier != effectiveTier,
            trace,
        };
    }

    internal string Generate(bool priority = false)
    {
        var text = new StringBuilder(priority ? Start + "\n" :
            $"# LocalExile Filter Studio v1 | {DateTime.UtcNow:yyyy-MM-dd} UTC | Strictness {config.Strictness} | {FilterStyle.Themes[config.Theme]} | Balance changes {changes}\n");
        foreach (var line in unlocks) text.AppendLine(line);
        int emitted = 0;
        foreach (var b in blocks)
        {
            string[] bases = b.Bases;
            if (bases.Length > 0)
            {
                bases = SanitizeBases(bases, validBases);
                if (bases.Length == 0) continue;
            }
            text.Append($"\n# {b.Name} ({b.Reason})\n{(b.Show ? "Show" : "Hide")}\n");
            foreach (var c in b.Conditions) text.Append("    " + Condition(c) + "\n");
            if (bases.Length > 0) text.Append("    BaseType == " + JoinQuoted(bases) + "\n");
            text.Append(Paint(b.Style));
            emitted++;
        }
        if (priority) text.Append(End + "\n");
        var result = text.ToString();
        if (emitted > 0) Validate(result);
        return result;
    }

    // Preserve third-party directives verbatim. Check structure and common action syntax.
    internal static void Validate(string text)
    {
        bool active = false, content = false;
        foreach (var raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line == "" || line.StartsWith('#')) continue;
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                if (quoted && line[i] == '\\') { i++; continue; }
                if (line[i] == '"') quoted = !quoted;
                if (!quoted && line[i] == '#') { line = line[..i].TrimEnd(); break; }
            }
            Require(!quoted);
            if (line is "Show" or "Hide" or "Minimal")
            {
                Require(!active || content);
                active = true; content = false; continue;
            }
            var p = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            Require(active && (p.Length >= 2 || line is "Continue" or "DisableDropSound" or "EnableDropSound" or "DisableDropSoundIfAlertSound" or "EnableDropSoundIfAlertSound"));
            static IEnumerable<string> Values(string[] tokens)
            {
                int start = tokens[1] is "==" or ">=" or "<=" or ">" or "<" or "=" or "!=" or "!" ? 2 : 1;
                Require(tokens.Length > start);
                return tokens.Skip(start);
            }
            bool Number(int i, int min, int max) => i < p.Length && int.TryParse(p[i], out int n) && n >= min && n <= max;
            Require(p[0] switch
            {
                "BaseType" or "Class" => p[1] is not (">" or "<" or ">=" or "<=") && (p[1] is not ("==" or "=" or "!=") || p.Length > 2),
                "Corrupted" or "FracturedItem" or "SynthesisedItem" or "Mirrored" or "Foulborn" or "Replica" or "BlightedMap" or "UberBlightedMap" or "TransfiguredGem" =>
                    p.Length == 2 && p[1] is "True" or "False",
                "HasInfluence" => p.Skip(p[1] is "==" or "=" or "!=" ? 2 : 1) is var inf && inf.Any() && inf.All(InfluenceNames.Contains),
                "SocketGroup" => (p.Length == 2 && SocketGroupRegex.IsMatch(p[1]))
                    || (p.Length == 3 && p[1] is "==" or ">=" or "<=" or ">" or "<" or "=" or "!=" && SocketGroupRegex.IsMatch(p[2])),
                "ItemLevel" or "AreaLevel" or "DropLevel" or "LinkedSockets" or "Quality" or "StackSize" or "MapTier" or "GemLevel" or "MemoryStrands" or "Width" or "Height" =>
                    p.Length == 2 && Number(1, 0, 1000000) || p.Length == 3 && p[1] is "==" or ">=" or "<=" or ">" or "<" or "=" or "!=" && Number(2, 0, 1000000),
                "Rarity" => Values(p).All(v => Rarities.Contains(v.Trim('"'))),
                "Sockets" => Values(p).All(v => v is "0" or "1" or "2" or "3" or "4" or "5" or "6" || SocketGroupRegex.IsMatch(v)),
                "SetFontSize" => p.Length == 2 && Number(1, 18, 45),
                "SetTextColor" or "SetBackgroundColor" or "SetBorderColor" => p.Length is 4 or 5 && p.Skip(1).All(x => byte.TryParse(x, out _)),
                "PlayEffect" => p.Length == 2 && p[1] == "None" || FilterStyle.Colors.Contains(p[1]) && (p.Length == 2 || p.Length == 3 && p[2] == "Temp"),
                "MinimapIcon" => p.Length == 2 && p[1] == "-1" || p.Length == 4 && Number(1, 0, 2) && FilterStyle.Colors.Contains(p[2]) && FilterStyle.Shapes.Contains(p[3]),
                "PlayAlertSound" or "PlayAlertSoundPositional" => (Number(1, 1, 16) || p[1] == "None" || p[1].StartsWith("Sh")) && (p.Length == 2 || p.Length == 3 && Number(2, 0, 300)),
                _ => Fields.Split().Contains(p[0]) || Extra.Contains(p[0])
            });
            content = true;
        }
        Require(active && content);
    }

    static readonly string[] Extra = ("Continue DisableDropSound EnableDropSound DisableDropSoundIfAlertSound EnableDropSoundIfAlertSound CustomAlertSound CustomAlertSoundOptional " +
        "HasInfluence HasExplicitMod HasEnchantment HasImplicitMod EnchantmentPassiveNode EnchantmentPassiveNum SocketGroup GemLevel Identified Mirrored ElderItem ShaperItem " +
        "AnyEnchantment ElderMap ShapedMap BlightedMap UberBlightedMap Replica AlternateQuality Scourged ArchnemesisMod BaseDefencePercentile BaseArmour BaseEvasion BaseEnergyShield BaseWard " +
        "CorruptedMods HasSearingExarchImplicit HasEaterOfWorldsImplicit HasCruciblePassiveTree GemQualityType TransfiguredGem HasVaalUniqueMod MemoryStrands UnidentifiedItemTier WaystoneTier").Split();

    internal static string Patch(string input, string block)
    {
        string bom = input.StartsWith('\ufeff') ? "\ufeff" : "";
        string body = input[bom.Length..];
        if (body.StartsWith(Start, StringComparison.Ordinal))
        {
            int end = body.IndexOf(End, StringComparison.Ordinal);
            Require(end >= 0);
            body = body[(end + End.Length)..];
            Require(body.StartsWith('\n') || body.StartsWith("\r\n"));
            body = body[(body[0] == '\r' ? 2 : 1)..];
        }
        Require(!body.Contains(Start) && !body.Contains(End));
        Validate(body);
        return bom + block + body;
    }
}
