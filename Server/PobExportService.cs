using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace BalanceStudio;

/// <summary>
/// Exports any BuildSnapshot (Live or historical Time Machine snapshot) into a standard
/// Path of Building Community Fork import code (RFC 1950 ZLibStream -> Base64Url).
/// </summary>
public static class PobExportService
{
    static readonly Dictionary<string, (int ClassId, int AscendClassId, string DisplayName)> AscendancyMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Ascendant"] = (0, 1, "Ascendant"),
            ["Juggernaut"] = (1, 1, "Juggernaut"),
            ["Berserker"] = (1, 2, "Berserker"),
            ["Chieftain"] = (1, 3, "Chieftain"),
            ["Warden"] = (2, 1, "Warden"),
            ["Raider"] = (2, 1, "Raider"),
            ["Deadeye"] = (2, 2, "Deadeye"),
            ["Pathfinder"] = (2, 3, "Pathfinder"),
            ["Occultist"] = (3, 1, "Occultist"),
            ["Elementalist"] = (3, 2, "Elementalist"),
            ["Necromancer"] = (3, 3, "Necromancer"),
            ["Slayer"] = (4, 1, "Slayer"),
            ["Gladiator"] = (4, 2, "Gladiator"),
            ["Champion"] = (4, 3, "Champion"),
            ["Inquisitor"] = (5, 1, "Inquisitor"),
            ["Hierophant"] = (5, 2, "Hierophant"),
            ["Guardian"] = (5, 3, "Guardian"),
            ["Assassin"] = (6, 1, "Assassin"),
            ["Trickster"] = (6, 2, "Trickster"),
            ["Saboteur"] = (6, 3, "Saboteur"),
        };

    public static (string Code, int XmlByteLength) GenerateCode(BuildSnapshot build)
    {
        string xml = BuildXml(build);
        byte[] utf8 = Encoding.UTF8.GetBytes(xml);

        using var ms = new MemoryStream();
        using (var zlib = new ZLibStream(ms, CompressionLevel.Optimal, leaveOpen: true))
        {
            zlib.Write(utf8, 0, utf8.Length);
        }

        string b64 = Convert.ToBase64String(ms.ToArray())
            .Replace('+', '-')
            .Replace('/', '_');

        return (b64, utf8.Length);
    }

    public static string BuildXml(BuildSnapshot build)
    {
        int pobLevel = Math.Clamp(build.Level, 1, 100);
        int classId = Math.Clamp(build.ClassId, 0, 6);
        int ascendClassId = 0;
        string ascendName = "None";

        if (!string.IsNullOrWhiteSpace(build.AscendancyName))
        {
            if (AscendancyMap.TryGetValue(build.AscendancyName.Trim(), out var mapped))
            {
                classId = mapped.ClassId;
                ascendClassId = mapped.AscendClassId;
                ascendName = mapped.DisplayName;
            }
            else
            {
                ascendName = build.AscendancyName.Trim();
            }
        }

        // Determine main socket group index (1-based for PoB)
        int mainSocketGroup = 1;
        if (build.SkillGroups.Count > 0 && !string.IsNullOrWhiteSpace(build.MainSkill))
        {
            for (int i = 0; i < build.SkillGroups.Count; i++)
            {
                if (build.SkillGroups[i].Gems.Any(g => g.Name.Equals(build.MainSkill, StringComparison.OrdinalIgnoreCase)))
                {
                    mainSocketGroup = i + 1;
                    break;
                }
            }
        }

        // ---- <Build> ----
        string? resolvedBandit = BuildSnapshotService.NormalizeBandit(build.Bandit);
        string pobBandit = resolvedBandit ?? "None";
        string safeName = SanitizeXmlText(build.Name);
        string safeLeague = SanitizeXmlText(build.League);
        string safeSnapshotLabel = SanitizeXmlText(build.SnapshotLabel);
        string safeClassName = SanitizeXmlText(build.ClassName);
        string safeAscendName = SanitizeXmlText(ascendName);
        string safeMainSkill = SanitizeXmlText(build.MainSkill);

        var buildEl = new XElement("Build",
            new XAttribute("level", pobLevel),
            new XAttribute("targetVersion", "3_0"),
            new XAttribute("className", safeClassName),
            new XAttribute("ascendClassName", safeAscendName),
            new XAttribute("pantheonMajorGod", FormatPantheon(build.Passives.PantheonMajor)),
            new XAttribute("pantheonMinorGod", FormatPantheon(build.Passives.PantheonMinor)),
            new XAttribute("mainSocketGroup", mainSocketGroup),
            new XAttribute("bandit", pobBandit));

        // ---- <Tree> ----
        var allNodes = new List<ushort>();
        var seenNodes = new HashSet<ushort>();
        void AddNodes(IEnumerable<ushort>? src)
        {
            if (src is null) return;
            foreach (ushort id in src)
                if (seenNodes.Add(id)) allNodes.Add(id);
        }
        AddNodes(build.Passives.Passives);
        AddNodes(build.Passives.AscendancyNodes);
        AddNodes(build.Passives.ClusterPassives);

        string nodesAttr = string.Join(",", allNodes);
        string masteryAttr = build.Passives.MasteryEffects is { Count: > 0 }
            ? string.Join(",", build.Passives.MasteryEffects.Select(kv => $"{{{kv.Key},{kv.Value}}}"))
            : "";

        var specEl = new XElement("Spec",
            new XAttribute("title", $"{safeName} ({safeSnapshotLabel})"),
            new XAttribute("treeVersion", "3_25"),
            new XAttribute("classId", classId),
            new XAttribute("ascendClassId", ascendClassId),
            new XAttribute("nodes", nodesAttr),
            new XAttribute("masteryEffects", masteryAttr));

        var treeEl = new XElement("Tree",
            new XAttribute("activeSpec", "1"),
            specEl);

        // ---- <Items> ----
        var itemsEl = new XElement("Items",
            new XAttribute("activeItemSet", "1"),
            new XAttribute("useSecondWeaponSet", "false"));
        var itemSetEl = new XElement("ItemSet",
            new XAttribute("id", "1"),
            new XAttribute("useSecondWeaponSet", "false"));

        int nextItemId = 1;
        int flaskFallbackIdx = 1;
        int jewelFallbackIdx = 1;

        foreach (var item in build.Equipment)
        {
            string? pobSlot = MapPobSlotName(item, ref flaskFallbackIdx, ref jewelFallbackIdx);
            if (pobSlot is null) continue;

            int id = nextItemId++;
            string rawText = FormatPobItemText(item);
            itemsEl.Add(new XElement("Item", new XAttribute("id", id), "\n" + rawText + "\n"));
            itemSetEl.Add(new XElement("Slot",
                new XAttribute("name", pobSlot),
                new XAttribute("itemId", id)));
        }
        itemsEl.Add(itemSetEl);

        // ---- <Skills> ----
        var skillSetEl = new XElement("SkillSet", new XAttribute("id", "1"));
        foreach (var grp in build.SkillGroups)
        {
            string pobSkillSlot = MapPobSkillSlot(grp.SlotKey);
            var skillEl = new XElement("Skill",
                new XAttribute("slot", pobSkillSlot),
                new XAttribute("enabled", "true"),
                new XAttribute("includeInFullDPS", "false"),
                new XAttribute("mainActiveSkill", "1"));

            foreach (var gem in grp.Gems)
            {
                skillEl.Add(new XElement("Gem",
                    new XAttribute("nameSpec", gem.Name),
                    new XAttribute("level", Math.Clamp(gem.Level, 1, 40)),
                    new XAttribute("quality", Math.Clamp(gem.Quality, 0, 30)),
                    new XAttribute("qualityId", "Default"),
                    new XAttribute("enabled", "true")));
            }
            skillSetEl.Add(skillEl);
        }

        var skillsEl = new XElement("Skills",
            new XAttribute("activeSkillSet", "1"),
            skillSetEl);

        // ---- <Notes> ----
        // Never include private account names in exported PoB XML notes.
        var notesSb = new StringBuilder();
        notesSb.AppendLine($"LocalExile Ladder Export — {safeName}");
        notesSb.AppendLine($"League: {safeLeague} | Snapshot: {safeSnapshotLabel} ({SanitizeXmlText(build.CapturedUtc)})");
        int paragon = Math.Max(0, build.ParagonLevel);
        string lvlText = paragon > 0
            ? $"Level: {pobLevel} | Paragon: +{paragon} (total {pobLevel + paragon}; PoB XML level is clamped to 1..100)"
            : $"Level: {pobLevel}";
        notesSb.AppendLine($"{lvlText} | Class: {safeClassName}" + (string.IsNullOrEmpty(build.AscendancyName) ? "" : $" ({SanitizeXmlText(build.AscendancyName)})"));
        if (resolvedBandit is not null)
        {
            string banditDesc = resolvedBandit == "None" ? "None (Kill All / Eramir)" : resolvedBandit;
            notesSb.AppendLine($"Bandit: {banditDesc}");
        }
        else
        {
            notesSb.AppendLine("Bandit: not recorded in snapshot (exported as None — verify Act 2 choice in Path of Building)");
        }
        if (!string.IsNullOrEmpty(safeMainSkill))
            notesSb.AppendLine($"Main Skill: {safeMainSkill}");
        var tel = build.Telemetry;
        notesSb.AppendLine($"Telemetry: {tel.TotalKills:N0} kills ({tel.BossKills:N0} bosses, {tel.UberKills:N0} ubers) | {tel.Deaths:N0} deaths | {tel.MapsCompleted:N0} maps (max T{tel.MaxMapTier}) | Delve {tel.DelveDepth} | {tel.PlaytimeSeconds / 3600}h played | {tel.ChallengesCompleted} challenges ({tel.ChallengesPoints} pts)");

        var root = new XElement("PathOfBuilding",
            buildEl,
            treeEl,
            itemsEl,
            skillsEl,
            new XElement("Notes", SanitizeXmlText(notesSb.ToString().TrimEnd())));

        var doc = new XDocument(new XDeclaration("1.0", "UTF-8", null), root);
        return doc.ToString(SaveOptions.DisableFormatting);
    }

    static string SanitizeXmlText(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        StringBuilder? sb = null;
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            bool valid = c is '\t' or '\n' or '\r' or (>= '\x20' and <= '\uD7FF') or (>= '\uE000' and <= '\uFFFD');
            if (!valid)
            {
                sb ??= new StringBuilder(value, 0, i, value.Length);
                continue;
            }
            sb?.Append(c);
        }
        return sb is null ? value : sb.ToString();
    }

    static string FormatPantheon(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "None";
        return SanitizeXmlText(raw.Trim());
    }

    static string? MapPobSlotName(SnapshotItem item, ref int flaskIdx, ref int jewelIdx) => item.SlotKey switch
    {
        "Weapon1" => "Weapon 1",
        "Offhand1" => "Weapon 2",
        "Weapon2" => "Weapon 1 Swap",
        "Offhand2" => "Weapon 2 Swap",
        "Helmet" => "Helmet",
        "BodyArmour" => "Body Armour",
        "Gloves" => "Gloves",
        "Boots" => "Boots",
        "Amulet" => "Amulet",
        "Ring1" => "Ring 1",
        "Ring2" => "Ring 2",
        "Ring3" => "Ring 3",
        "Belt" => "Belt",
        "Flask" => $"Flask {Math.Clamp(item.X >= 0 && item.X < 5 ? item.X + 1 : flaskIdx++, 1, 5)}",
        "PassiveJewel" => Program.Passives?.JewelNodeForSlot(item.X) is ushort nodeId
            ? $"Jewel {nodeId}"
            : $"Jewel {jewelIdx++}",
        _ => null,
    };

    static string MapPobSkillSlot(string slotKey) => slotKey switch
    {
        "Weapon1" => "Weapon 1",
        "Offhand1" => "Weapon 2",
        "Weapon2" => "Weapon 1 Swap",
        "Offhand2" => "Weapon 2 Swap",
        "Helmet" => "Helmet",
        "BodyArmour" => "Body Armour",
        "Gloves" => "Gloves",
        "Boots" => "Boots",
        "Ring1" => "Ring 1",
        "Ring2" => "Ring 2",
        "Ring3" => "Ring 3",
        "Amulet" => "Amulet",
        "Belt" => "Belt",
        _ => "Body Armour",
    };

    static string FormatPobItemText(SnapshotItem item)
    {
        item = BuildSnapshotService.SafeItemName(item);
        var sb = new StringBuilder();
        sb.AppendLine($"Rarity: {item.Rarity.ToUpperInvariant()}");

        if ((item.Rarity.Equals("Unique", StringComparison.OrdinalIgnoreCase)
            || item.Rarity.Equals("Rare", StringComparison.OrdinalIgnoreCase))
            && !string.IsNullOrWhiteSpace(item.Name)
            && !item.Name.Equals(item.BaseName, StringComparison.OrdinalIgnoreCase))
        {
            sb.AppendLine(item.Name);
        }
        sb.AppendLine(item.BaseName);

        foreach (string inf in item.Influences)
            sb.AppendLine($"{inf} Item");

        if (item.Synthesised)
            sb.AppendLine("Synthesised Item");

        if (item.Quality > 0)
            sb.AppendLine($"Quality: {item.Quality}");

        if (item.Sockets.Count > 0)
            sb.AppendLine($"Sockets: {FormatPobSockets(item.Sockets, item.Links)}");

        sb.AppendLine($"Item Level: {Math.Clamp(item.ItemLevel, 1, 100)}");

        int implicitCount = item.Enchants.Count + item.Implicits.Count;
        sb.AppendLine($"Implicits: {implicitCount}");

        foreach (string enc in item.Enchants)
            sb.AppendLine($"{{crafted}}{enc}");

        foreach (string imp in item.Implicits)
            sb.AppendLine(imp);

        foreach (string sc in item.Scourge)
            sb.AppendLine($"{{scourge}}{sc}");

        foreach (var exp in item.Explicits)
        {
            string prefix = exp.Fractured ? "{fractured}" : exp.Crafted ? "{crafted}" : "";
            sb.AppendLine(prefix + exp.Text);
        }

        if (item.Mirrored)
            sb.AppendLine("Mirrored");
        if (item.Corrupted)
            sb.AppendLine("Corrupted");

        return sb.ToString().TrimEnd();
    }

    static string FormatPobSockets(List<string> sockets, List<int> links)
    {
        if (sockets.Count == 0) return "";
        if (links.Count == 0) return string.Join(" ", sockets);

        var groups = new List<string>();
        int idx = 0;
        foreach (int size in links)
        {
            if (idx >= sockets.Count) break;
            int take = Math.Min(Math.Max(1, size), sockets.Count - idx);
            groups.Add(string.Join("-", sockets.GetRange(idx, take)));
            idx += take;
        }
        while (idx < sockets.Count)
            groups.Add(sockets[idx++]);
        return string.Join(" ", groups);
    }
}
