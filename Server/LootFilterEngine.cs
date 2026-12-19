using System.Text;
using System.Text.RegularExpressions;
namespace BalanceStudio;

internal sealed class LootFilterEngine
{
    internal const string Start = "# === LocalExile Balance Studio Priority Block ===";
    const string End = "# === End LocalExile Balance Studio Priority Block ===";
    internal const string Fields = "Class BaseType Rarity ItemLevel AreaLevel DropLevel Sockets LinkedSockets Quality Corrupted FracturedItem SynthesisedItem StackSize MapTier";
    static readonly string[] Rarities = ["Normal","Magic","Rare","Unique"];
    record Block(string Name,bool Show,int Tier,FilterStyle Style,FilterCondition[] Conditions,string[] Bases,string Reason);
    readonly List<Block> blocks = [];
    readonly LootFilterConfig config;
    readonly FilterStyle[] styles;
    readonly int changes;
    readonly Dictionary<(string Base, string Block), (int Original, int Effective)> dropTiers = new();
    readonly string[] unlocks;
    readonly IReadOnlySet<string>? validBases;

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

    static void Require(bool ok)
    {
        if (!ok) throw new InvalidDataException("filter_invalid");
    }
    static string Quote(string value)
    {
        Require(!string.IsNullOrWhiteSpace(value) && value.Length <= 300 && !value.Any(char.IsControl));
        return "\"" + value.Replace("\\","\\\\").Replace("\"","\\\"") + "\"";
    }
    static string Condition(FilterCondition c)
    {
        Require(Fields.Split().Contains(c.Field));
        if (c.Field is "Class" or "BaseType")
        {
            Require(c.Op == "==");
            return c.Field+" == "+Quote(c.Value);
        }
        if (c.Field is "Corrupted" or "FracturedItem" or "SynthesisedItem")
        {
            Require(c.Value is "True" or "False" && c.Op == "==");
            return c.Field+" "+c.Value;
        }
        Require(c.Op is "==" or ">=" or "<=");
        Require(c.Field == "Rarity" ? Rarities.Contains(c.Value) :
            int.TryParse(c.Value,out int n) && n.ToString()==c.Value && n>=0 && n <= (c.Field is "Sockets" or "LinkedSockets" ? 6 : 1000000));
        return $"{c.Field} {c.Op} {c.Value}";
    }
    static bool Match(FilterCondition c, FilterDrop d)
    {
        if (c.Field == "Class") return d.Class == c.Value;
        if (c.Field == "BaseType") return d.BaseType == c.Value;
        if (c.Field == "Rarity")
        {
            if (c.Op == "==") return d.Rarity == c.Value;
            int diff = Array.IndexOf(Rarities, d.Rarity) - Array.IndexOf(Rarities, c.Value);
            return c.Op == ">=" ? diff >= 0 : diff <= 0;
        }
        if (c.Field is "Corrupted" or "FracturedItem" or "SynthesisedItem")
        {
            bool flag = c.Field switch { "Corrupted" => d.Corrupted, "FracturedItem" => d.FracturedItem, _ => d.SynthesisedItem };
            return (flag ? "True" : "False") == c.Value;
        }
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
            _ => throw new InvalidDataException("filter_invalid"),
        };
        int target = int.Parse(c.Value);
        return c.Op switch { "==" => num == target, ">=" => num >= target, "<=" => num <= target, _ => false };
    }
    static string Paint(FilterStyle s)
    {
        static string Color(int[] rgba)
        {
            Require(rgba.Length==4 && rgba.All(n=>n is >=0 and <=255));
            return string.Join(" ",rgba);
        }
        Require(s.Font is >=18 and <=45 && s.Size is >=0 and <=2 && s.Sound is >=0 and <=16 && s.Volume is >=0 and <=300
            && (s.Beam=="" || FilterStyle.Colors.Contains(s.Beam)) && (s.Icon=="" || FilterStyle.Colors.Contains(s.Icon))
            && FilterStyle.Shapes.Contains(s.Shape));
        string text = $"    SetTextColor {Color(s.Text)}\n    SetBorderColor {Color(s.Border)}\n    SetBackgroundColor {Color(s.Background)}\n    SetFontSize {s.Font}\n";
        if (s.Beam!="") text += $"    PlayEffect {s.Beam}{(s.Temp ? " Temp" : "")}\n";
        if (s.Icon!="") text += $"    MinimapIcon {s.Size} {s.Icon} {s.Shape}\n";
        if (s.Custom!="")
        {
            Require(Regex.IsMatch(s.Custom,@"\A[\w -]{1,100}\.(wav|mp3|ogg)\z",RegexOptions.IgnoreCase));
            text += $"    CustomAlertSound {Quote(s.Custom)} {s.Volume}\n";
        }
        else if (s.Sound>0) text += $"    PlayAlertSound {s.Sound} {s.Volume}\n";
        return text;
    }

    internal LootFilterEngine(LootFilterConfig cfg, IEnumerable<FilterRow> catalog, string[]? patch = null, IReadOnlySet<string>? validBaseTypes = null)
    {
        config = cfg;
        validBases = validBaseTypes ?? LootFilterCatalog.ValidBaseTypes();
        Require(cfg.Theme is >=0 and <6 && cfg.Strictness is >=0 and <=6 && cfg.Rules.Length<=200 &&
            cfg.Overrides.Values.All(t=>t is >=0 and <=11));
        styles = FilterStyle.Palette(cfg.Theme);
        foreach (var (tier,style) in cfg.Styles)
        {
            Require(tier is >=0 and <=11);
            Paint(style);
            styles[tier]=style;
        }
        FilterStyle Look(FilterStyle style) => cfg.Temporary ? style with {Temp=true} : style;
        foreach (var rule in cfg.Rules)
        {
            Require(rule.Tier is >=0 and <=11 && rule.Conditions.Length is >0 and <=32);
            Quote(rule.Name);
            foreach (var c in rule.Conditions) Condition(c);
            var style = Look(rule.Style ?? styles[rule.Tier]);
            Paint(style);
            if (rule.Enabled && patch==null)
            {
                // Skip custom rules targeting unknown BaseTypes so the client accepts the filter.
                if (rule.Conditions.Any(c => c.Field == "BaseType" && !LootFilterCatalog.IsValidBaseType(c.Value, validBases)))
                    continue;
                blocks.Add(new(rule.Name,rule.Show,rule.Tier,style,rule.Conditions,[],"custom"));
            }
        }
        int Tier(FilterRow r) => r.Auto == FilterRow.Off ? FilterRow.Off :
            cfg.Overrides.GetValueOrDefault(r.Id, cfg.Overrides.GetValueOrDefault("@"+r.Group, r.Auto));
        bool Selected(FilterRow r) => patch == null || r.Priority != "" && patch.Contains(r.Priority)
            || r.Unique && r.TierShifted && patch.Contains("unique");
        var included = catalog.ToList();
        // Cosmetics are direct account grants. Their names are not valid client BaseTypes.
        unlocks = included.Where(r=>r.Group=="mtx" && Selected(r)).Select(r=>"# MTX / account unlock / "+r.Name+" / T"+Tier(r)).ToArray();
        // Select patch bases before choosing a winner, so an unchanged sibling can still outrank a disabled one.
        var rows = new List<FilterRow>();
        foreach (var pool in included.Where(r=>r.Group!="mtx" && LootFilterCatalog.IsValidBaseType(r.Base, validBases))
            .GroupBy(r=>(r.Base,r.Unique,r.Quality,Scope:r.Group is "campaign" or "chance" or "vendor" ? r.Group : "")))
        {
            if (!pool.Any(Selected)) continue;
            var winner = pool.MinBy(Tier)!;
            rows.Add(winner);
            if (winner.Unique || pool.Any(r => r.TierShifted))
                dropTiers[(winner.Base, winner.Group + ":" + Tier(winner))] = (pool.Min(r => r.BaseTier), pool.Min(r => r.EffectiveTier));
        }
        changes = rows.Count(r=>r.Changed);
        foreach (var g in rows.OrderByDescending(r=>r.Unique).ThenByDescending(r=>r.Quality).ThenByDescending(r=>r.Group switch {"vendor"=>3,"campaign"=>2,"chance"=>1,_=>0}).ThenBy(Tier)
            .GroupBy(r=>(r.Group,r.Unique,r.Quality,t:Tier(r),disabled:r.Auto==FilterRow.Off,reason:cfg.Overrides.ContainsKey(r.Id)||cfg.Overrides.ContainsKey("@"+r.Group) ? "manual" : r.Changed ? "balance" : "auto")))
        {
            var k = g.Key;
            List<FilterCondition> conditions = [];
            if (k.Unique) conditions.Add(new("Rarity","==","Unique"));
            else if (k.Group=="vendor") conditions.Add(new("Sockets","==","6"));
            else if (k.Group=="campaign") conditions.Add(new("AreaLevel","<=","67"));
            else if (k.Group=="chance") conditions.Add(new("Rarity","==","Normal"));
            else if (k.Group=="base") conditions.Add(new("Rarity","==","Rare"));
            else if (k.Group is "cluster" or "map") conditions.Add(new("Rarity","<=","Rare"));
            if (k.Group=="base") conditions.Add(new("AreaLevel",">=","68"));
            if (k.Quality>0) conditions.Add(new("Quality",">=",k.Quality.ToString()));
            string key=k.Group+":"+k.t;
            bool show = !k.disabled && cfg.Visibility.GetValueOrDefault(key, k.t < FilterRow.Off &&
                (patch != null || k.t <= new[]{10,9,6,4,2,1,0}[cfg.Strictness]));
            var look=Look(cfg.Looks.GetValueOrDefault(key,styles[k.t]));
            Paint(look);
            if (cfg.Strictness==6 && patch==null && k.t==0 && !cfg.Visibility.ContainsKey(key) && !k.Unique && k.reason=="auto" && k.Group=="currency")
                conditions.Add(new("StackSize",">=","2"));
            foreach (var chunk in g.Select(r=>r.Base).Chunk(12))
                blocks.Add(new(key,show,k.t,look,conditions.ToArray(),chunk,k.reason));
        }
        if (patch==null) blocks.Add(new("Default",cfg.Visibility.GetValueOrDefault("default:4",cfg.Strictness==0),4,Look(cfg.Looks.GetValueOrDefault("default:4",styles[4])),[],[],"default"));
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

    internal bool EvaluateShow(FilterDrop drop) => FindBlock(drop).Show;

    internal object Evaluate(FilterDrop drop)
    {
        var b = FindBlock(drop);
        var (baseTier, effectiveTier) = b.Reason != "custom" && dropTiers.TryGetValue((drop.BaseType, b.Name), out var shift)
            ? shift : (b.Tier, b.Tier);
        return new {Drop=drop,b.Show,b.Name,b.Tier,b.Style,b.Reason,baseTier,effectiveTier,tierShifted=baseTier!=effectiveTier};
    }
    internal string Generate(bool priority=false)
    {
        var text = new StringBuilder(priority ? Start+"\n" :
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
            text.Append($"\n# {b.Name} ({b.Reason})\n{(b.Show?"Show":"Hide")}\n");
            foreach (var c in b.Conditions) text.Append("    "+Condition(c)+"\n");
            if (bases.Length>0) text.Append("    BaseType == "+string.Join(" ",bases.Select(Quote))+"\n");
            text.Append(Paint(b.Style));
            emitted++;
        }
        if (priority) text.Append(End+"\n");
        var result=text.ToString();
        if (emitted>0) Validate(result);
        return result;
    }

    // Preserve third-party directives verbatim. Check structure and common action syntax.
    internal static void Validate(string text)
    {
        bool active=false,content=false;
        foreach (var raw in text.Split('\n'))
        {
            string line=raw.Trim();
            if (line=="" || line.StartsWith('#')) continue;
            bool quoted=false;
            for (int i=0;i<line.Length;i++)
            {
                if (quoted && line[i]=='\\') { i++; continue; }
                if (line[i]=='"') quoted=!quoted;
                if (!quoted && line[i]=='#') { line=line[..i].TrimEnd(); break; }
            }
            Require(!quoted);
            if (line is "Show" or "Hide" or "Minimal")
            {
                Require(!active || content);
                active=true; content=false; continue;
            }
            var p=line.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
            Require(active && (p.Length>=2 || line is "Continue" or "DisableDropSound" or "EnableDropSound" or "DisableDropSoundIfAlertSound" or "EnableDropSoundIfAlertSound"));
            bool Number(int i,int min,int max) => i<p.Length && int.TryParse(p[i],out int n) && n>=min && n<=max;
            Require(p[0] switch {
                "BaseType" or "Class"=>p[1] is not (">" or "<" or ">=" or "<=") && (p[1] is not ("==" or "=" or "!=") || p.Length>2),
                "Corrupted" or "FracturedItem" or "SynthesisedItem"=>p.Length==2 && p[1] is "True" or "False",
                "ItemLevel" or "AreaLevel" or "DropLevel" or "LinkedSockets" or "Quality" or "StackSize" or "MapTier" =>
                    p.Length==2 && Number(1,0,1000000) || p.Length==3 && p[1] is "==" or ">=" or "<=" or ">" or "<" or "=" or "!=" && Number(2,0,1000000),
                "SetFontSize"=>p.Length==2 && Number(1,18,45),
                "SetTextColor" or "SetBackgroundColor" or "SetBorderColor"=>p.Length is 4 or 5 && p.Skip(1).All(x=>byte.TryParse(x,out _)),
                "PlayEffect"=>p[1]=="None" || FilterStyle.Colors.Contains(p[1]) && (p.Length==2 || p.Length==3 && p[2]=="Temp"),
                "MinimapIcon"=>p[1]=="-1" || p.Length==4 && Number(1,0,2) && FilterStyle.Colors.Contains(p[2]) && FilterStyle.Shapes.Contains(p[3]),
                "PlayAlertSound" or "PlayAlertSoundPositional" => (Number(1,1,16) || p[1]=="None" || p[1].StartsWith("Sh")) && (p.Length==2 || p.Length==3 && Number(2,0,300)),
                _=>Fields.Split().Contains(p[0]) || Extra.Contains(p[0])
            });
            content=true;
        }
        Require(active && content);
    }
    static readonly string[] Extra = ("Continue DisableDropSound EnableDropSound DisableDropSoundIfAlertSound EnableDropSoundIfAlertSound CustomAlertSound CustomAlertSoundOptional "+
        "HasInfluence HasExplicitMod HasEnchantment HasImplicitMod EnchantmentPassiveNode EnchantmentPassiveNum SocketGroup GemLevel Identified Mirrored ElderItem ShaperItem "+
        "AnyEnchantment ElderMap ShapedMap BlightedMap UberBlightedMap Replica AlternateQuality Scourged ArchnemesisMod BaseDefencePercentile BaseArmour BaseEvasion BaseEnergyShield BaseWard "+
        "CorruptedMods HasSearingExarchImplicit HasEaterOfWorldsImplicit HasCruciblePassiveTree GemQualityType TransfiguredGem HasVaalUniqueMod MemoryStrands UnidentifiedItemTier WaystoneTier").Split();
    internal static string Patch(string input,string block)
    {
        string bom=input.StartsWith('\ufeff') ? "\ufeff" : "";
        string body=input[bom.Length..];
        if (body.StartsWith(Start,StringComparison.Ordinal))
        {
            int end=body.IndexOf(End,StringComparison.Ordinal);
            Require(end>=0);
            body=body[(end+End.Length)..];
            Require(body.StartsWith('\n') || body.StartsWith("\r\n"));
            body=body[(body[0]=='\r'?2:1)..];
        }
        Require(!body.Contains(Start) && !body.Contains(End));
        Validate(body);
        return bom+block+body;
    }
}
