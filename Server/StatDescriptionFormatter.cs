using System.Globalization;
using System.Text.RegularExpressions;

namespace BalanceStudio;

public sealed class StatDescriptionFormatter
{
    static readonly Regex PlaceholderRx = new(@"\{(\d*)(?::([^}]*))?\}", RegexOptions.Compiled);

    readonly StatDescriptions _descriptions;

    public StatDescriptionFormatter(StatDescriptions descriptions)
    {
        _descriptions = descriptions;
    }

    public static StatDescriptionFormatter Load() => new(StatDescriptions.Load());

    public string FormatMod(ModCatalog.Mod mod, IReadOnlyList<(int Min, int Max)>? customRanges = null)
    {
        if (mod.Stats.Count == 0)
            return !string.IsNullOrWhiteSpace(mod.Name) ? mod.Name : mod.Id;

        var valuesByName = new Dictionary<string, (int Min, int Max)>(StringComparer.Ordinal);
        var statNames = new List<string>(mod.Stats.Count);
        for (int i = 0; i < mod.Stats.Count; i++)
        {
            string name = mod.Stats[i].Name;
            if (string.IsNullOrEmpty(name)) name = $"stat_{mod.Stats[i].Id}";
            var range = customRanges is not null && i < customRanges.Count
                ? customRanges[i]
                : mod.RangeAt(i);
            valuesByName[name] = (Math.Min(range.Min, range.Max), Math.Max(range.Min, range.Max));
            statNames.Add(name);
        }

        var lines = new List<string>(mod.Stats.Count);
        var usedDescriptions = new HashSet<StatDescriptions.Description>(ReferenceEqualityComparer.Instance);

        foreach (string statName in statNames)
        {
            var desc = _descriptions.For(statName);
            if (desc is not null)
            {
                if (!usedDescriptions.Add(desc)) continue;
                string? rendered = RenderDescription(desc, valuesByName);
                if (!string.IsNullOrWhiteSpace(rendered))
                    lines.Add(rendered);
            }
            else
            {
                var (min, max) = valuesByName[statName];
                string rangeStr = min == max ? min.ToString(CultureInfo.InvariantCulture) : $"({min}–{max})";
                lines.Add($"{HumanizeStatId(statName)}: {rangeStr}");
            }
        }

        if (lines.Count == 0)
            return !string.IsNullOrWhiteSpace(mod.Name) ? mod.Name : mod.Id;

        return string.Join(" | ", lines);
    }

    internal string? FormatSingleStat(string name, int value)
    {
        var desc = _descriptions.For(name);
        if (desc == null || desc.Stats.Count != 1) return null;
        return RenderDescription(desc, new() { [name] = (value, value) });
    }

    internal static string? RenderDescription(StatDescriptions.Description desc, Dictionary<string, (int Min, int Max)> valuesByName, bool strict = false)
    {
        int n = desc.Stats.Count;
        var mins = new int[n];
        var maxs = new int[n];
        for (int i = 0; i < n; i++)
        {
            if (valuesByName.TryGetValue(desc.Stats[i], out var r))
            {
                mins[i] = r.Min;
                maxs[i] = r.Max;
            }
        }

        var variant = strict ? desc.Variants.FirstOrDefault(v => MatchesAll(v.Conditions, mins))
            : PickVariant(desc.Variants, mins, maxs);
        if (variant is null) return null;

        var dMins = new double[n];
        var dMaxs = new double[n];
        var dps = new int[n];
        for (int i = 0; i < n; i++)
        {
            dMins[i] = mins[i];
            dMaxs[i] = maxs[i];
            dps[i] = 0;
        }

        foreach (var (handler, oneBasedIdx) in variant.Handlers)
        {
            int idx = oneBasedIdx - 1;
            if (idx < 0 || idx >= n) continue;
            ApplyHandler(handler, ref dMins[idx], ref dMaxs[idx], ref dps[idx]);
        }

        for (int i = 0; i < n; i++)
        {
            if (dMins[i] > dMaxs[i])
                (dMins[i], dMaxs[i]) = (dMaxs[i], dMins[i]);
        }

        int implicitIndex = 0;
        string text = PlaceholderRx.Replace(variant.Text, m =>
        {
            int idx = m.Groups[1].Length > 0 && int.TryParse(m.Groups[1].Value, out int parsed)
                ? parsed
                : implicitIndex++;
            if (idx < 0 || idx >= n) return m.Value;
            string fmt = m.Groups[2].Value;
            bool forcePlus = fmt.Contains('+');
            return FormatValueRange(dMins[idx], dMaxs[idx], dps[idx], forcePlus);
        });

        text = text.Replace("\\n", " / ").Replace("\n", " / ").Trim();
        return text;
    }

    static StatDescriptions.Variant? PickVariant(IReadOnlyList<StatDescriptions.Variant> variants, int[] mins, int[] maxs)
    {
        foreach (var v in variants)
            if (MatchesAll(v.Conditions, maxs)) return v;
        foreach (var v in variants)
            if (MatchesAll(v.Conditions, mins)) return v;
        return variants.Count > 0 ? variants[^1] : null;
    }

    static bool MatchesAll(IReadOnlyList<string> conditions, int[] values)
    {
        for (int i = 0; i < conditions.Count && i < values.Length; i++)
            if (!MatchesCondition(conditions[i], values[i])) return false;
        return true;
    }

    static bool MatchesCondition(string cond, int val)
    {
        if (string.IsNullOrEmpty(cond) || cond == "#") return true;
        if (cond.StartsWith('!'))
            return int.TryParse(cond.AsSpan(1), out int excl) && val != excl;

        int bar = cond.IndexOf('|');
        if (bar >= 0)
        {
            string left = cond[..bar];
            string right = cond[(bar + 1)..];
            bool okLeft = left == "#" || (int.TryParse(left, out int lo) && val >= lo);
            bool okRight = right == "#" || (int.TryParse(right, out int hi) && val <= hi);
            return okLeft && okRight;
        }

        return int.TryParse(cond, out int exact) && val == exact;
    }

    static void ApplyHandler(string handler, ref double min, ref double max, ref int dp)
    {
        switch (handler)
        {
            case "negate":
                min = -min; max = -max; break;
            case "negate_and_double":
                min = -min * 2; max = -max * 2; break;
            case "double":
                min *= 2; max *= 2; break;
            case "divide_by_two_0dp":
                min = Math.Floor(min / 2.0); max = Math.Floor(max / 2.0); break;
            case "divide_by_three":
                min /= 3.0; max /= 3.0; dp = Math.Max(dp, 1); break;
            case "divide_by_four":
                min /= 4.0; max /= 4.0; dp = Math.Max(dp, 1); break;
            case "divide_by_five":
                min /= 5.0; max /= 5.0; dp = Math.Max(dp, 1); break;
            case "divide_by_six":
                min /= 6.0; max /= 6.0; dp = Math.Max(dp, 1); break;
            case "divide_by_ten_0dp":
                min = Math.Floor(min / 10.0); max = Math.Floor(max / 10.0); break;
            case "divide_by_ten_1dp":
            case "divide_by_ten_1dp_if_required":
            case "deciseconds_to_seconds":
            case "locations_to_metres":
                min /= 10.0; max /= 10.0; dp = Math.Max(dp, 1); break;
            case "divide_by_twelve":
                min /= 12.0; max /= 12.0; dp = Math.Max(dp, 1); break;
            case "divide_by_fifteen_0dp":
                min = Math.Floor(min / 15.0); max = Math.Floor(max / 15.0); break;
            case "divide_by_twenty":
                min /= 20.0; max /= 20.0; dp = Math.Max(dp, 1); break;
            case "divide_by_twenty_then_double_0dp":
                min = Math.Floor(min / 20.0) * 2.0; max = Math.Floor(max / 20.0) * 2.0; break;
            case "divide_by_100":
            case "divide_by_one_hundred":
            case "divide_by_one_hundred_2dp":
            case "divide_by_one_hundred_2dp_if_required":
                min /= 100.0; max /= 100.0; dp = Math.Max(dp, 2); break;
            case "divide_by_one_hundred_and_negate":
                min = -min / 100.0; max = -max / 100.0; dp = Math.Max(dp, 2); break;
            case "divide_by_one_thousand":
            case "milliseconds_to_seconds":
            case "milliseconds_to_seconds_1dp":
            case "milliseconds_to_seconds_2dp":
            case "milliseconds_to_seconds_2dp_if_required":
                min /= 1000.0; max /= 1000.0; dp = Math.Max(dp, 2); break;
            case "milliseconds_to_seconds_0dp":
                min = Math.Round(min / 1000.0); max = Math.Round(max / 1000.0); break;
            case "per_minute_to_per_second":
            case "per_minute_to_per_second_1dp":
            case "per_minute_to_per_second_2dp":
            case "per_minute_to_per_second_2dp_if_required":
                min /= 60.0; max /= 60.0; dp = Math.Max(dp, handler.EndsWith("_1dp", StringComparison.Ordinal) ? 1 : 2); break;
            case "per_minute_to_per_second_0dp":
                min = Math.Round(min / 60.0); max = Math.Round(max / 60.0); break;
            case "30%_of_value":
                min = Math.Round(min * 0.3); max = Math.Round(max * 0.3); break;
            case "60%_of_value":
                min = Math.Round(min * 0.6); max = Math.Round(max * 0.6); break;
        }
    }

    static string FormatValueRange(double min, double max, int dp, bool forcePlus)
    {
        string fmt = dp switch { 0 => "0", 1 => "0.#", _ => "0.##" };
        string sMin = min.ToString(fmt, CultureInfo.InvariantCulture);
        string sMax = max.ToString(fmt, CultureInfo.InvariantCulture);
        if (Math.Abs(min - max) < 1e-6)
            return forcePlus && min >= 0 ? "+" + sMin : sMin;
        string prefix = forcePlus && min >= 0 ? "+" : "";
        return $"{prefix}({sMin}–{sMax})";
    }

    static string HumanizeStatId(string id) =>
        id.Replace('_', ' ').Trim();
}
