using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    sealed record TreeBatch(bool Preview, string? PreviewToken, string? Tree, string? Kind, int? AscendancyKey,
        int? DescendancyKey, int? AtlasGroup, int? BreachBranch, int? GroupId, string? Query, string? StatId, string? Operation,
        decimal? Value, string? Rounding, string? AddStatId, string? Mode, PassiveTreesConfig? Config);

    sealed class TreeValidation(string ru, string en) : Exception(en)
    {
        internal string Russian => ru;
    }

    readonly byte[] _treePreviewKey = RandomNumberGenerator.GetBytes(32);
    static readonly JsonSerializerOptions TreePatchOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    static void CheckTreeStats(List<PassiveStatEntry> stats)
    {
        var catalog = PassiveTreesCatalogBridge.Shared;
        foreach (var s in stats)
        {
            if (!catalog.ValidStat(s))
                throw new TreeValidation($"Неизвестный statId {s?.StatId}", $"Unknown statId {s?.StatId}");
            if (!PassiveTreesConfig.IsSafeStatValue(s.StatId, s.Value))
            {
                var (min, max) = PassiveTreesConfig.StatValueBounds(s.StatId);
                throw new TreeValidation(
                    $"Значение характеристики {s.StatId} должно быть от {min} до {max}",
                    $"Stat value for {s.StatId} must be between {min} and {max}");
            }
        }
    }

    static PassiveTreesConfig ImportTrees(TreeBatch request, PassiveTreesConfig current)
    {
        if (request.Mode is not ("replace" or "merge") || request.Config is not
            { CharacterNodes: not null, MasteryEffects: not null, AtlasNodes: not null } patch)
            throw new TreeValidation("Проверьте режим и разделы патча", "Check patch sections and import mode");

        Dictionary<T, PassiveNodeOverride> Combine<T>(Dictionary<T, PassiveNodeOverride> existing,
            Dictionary<T, PassiveNodeOverride> entries, Func<T, bool> known) where T : notnull
        {
            var result = request.Mode == "merge" ? new Dictionary<T, PassiveNodeOverride>(existing) : [];
            foreach (var (id, entry) in entries)
            {
                if (!known(id) || entry?.Stats == null || entry.Zeroed != (entry.Stats.Count == 0))
                    throw new TreeValidation($"Неверный узел или эффект #{id}", $"Invalid node or effect #{id}");
                CheckTreeStats(entry.Stats);
                result[id] = entry;
            }
            return result;
        }
        var catalog = PassiveTreesCatalogBridge.Shared;
        var breach = patch.Breach ?? new();
        var caps = new Dictionary<int, int>(breach.BranchPointCaps ?? []);
        if (request.Mode == "merge")
        {
            foreach (var (key, cap) in current.Breach.BranchPointCaps) caps.TryAdd(key, cap);
            breach = breach with
            {
                GlobalNodePowerMultiplier = breach.GlobalNodePowerMultiplier == 1
                    ? current.Breach.GlobalNodePowerMultiplier : breach.GlobalNodePowerMultiplier,
                RewardTuning = breach.RewardTuning is { Enabled: true } ? breach.RewardTuning : current.Breach.RewardTuning
            };
        }
        return new()
        {
            Breach = (breach with { BranchPointCaps = caps }).Normalize(
                Combine(current.Breach.NodeOverrides, breach.NodeOverrides ?? [], catalog.Breach.ById.ContainsKey)),
            CharacterNodes = Combine(current.CharacterNodes, patch.CharacterNodes, catalog.Character.ById.ContainsKey),
            AtlasNodes = Combine(current.AtlasNodes, patch.AtlasNodes, catalog.Atlas.ById.ContainsKey),
            MasteryEffects = Combine(current.MasteryEffects, patch.MasteryEffects, catalog.Character.ByHash.ContainsKey)
        };
    }

    static PassiveTreesConfig BulkTrees(TreeBatch r, PassiveTreesConfig current)
    {
        var catalog = PassiveTreesCatalogBridge.Shared;
        bool atlas = r.Tree == "atlas";
        bool breach = r.Tree == "breach";
        if (r.Tree is not ("atlas" or "character" or "breach") ||
            r.Kind is not (null or "all" or "normal" or "notable" or "keystone" or "ascendancy" or "descendancy") ||
            r.Operation is not ("multiply" or "add" or "addStat" or "zero" or "reset") ||
            r.Rounding is not (null or "nearest" or "floor" or "ceil") ||
            r.Operation is "multiply" or "add" or "addStat" && r.Value == null ||
            r.Operation is "add" or "addStat" && r.Value != decimal.Truncate(r.Value!.Value))
            throw new TreeValidation("Проверьте фильтры, операцию и число", "Check filters, operation and value");
        if (r.StatId != null) CheckTreeStats([new(r.StatId, 0)]);
        if (r.Operation == "addStat") CheckTreeStats([new(r.AddStatId ?? "", 0)]);
        var graph = catalog.For(r.Tree);
        var edits = new Dictionary<int, PassiveNodeOverride>(breach ? current.Breach.NodeOverrides : atlas ? current.AtlasNodes : current.CharacterNodes);
        string q = r.Query?.Trim() ?? "";
        bool Match(string text) => text.Contains(q, StringComparison.OrdinalIgnoreCase);
        int Adjust(string statId, int value)
        {
            decimal next = r.Operation == "multiply" ? value * r.Value!.Value : value + r.Value!.Value;
            decimal rounded = r.Rounding switch
            {
                "floor" => decimal.Floor(next), "ceil" => decimal.Ceiling(next),
                _ => decimal.Round(next, MidpointRounding.AwayFromZero)
            };
            var (min, max) = PassiveTreesConfig.StatValueBounds(statId);
            if (rounded < min || rounded > max)
                throw new TreeValidation(
                    $"Значение характеристики {statId} выходит за безопасный диапазон ({min}..{max})",
                    $"Computed value for {statId} is outside the safe range ({min}..{max})");
            return (int)rounded;
        }
        foreach (var n in graph.ById.Values)
        {
            if (n.IsJustIcon || n.IsExpansion || n.IsProxy || n.MasteryGroup.HasValue || n.Kind.EndsWith("Start", StringComparison.Ordinal))
                continue;
            bool kind = r.Kind switch
            {
                null or "all" => true,
                "ascendancy" => n.AscendancyKey.HasValue,
                "descendancy" => n.DescendancyKey.HasValue,
                _ => n.Kind == r.Kind
            };
            if (!kind || r.BreachBranch != null && n.BreachBranch != r.BreachBranch || r.AscendancyKey != null && n.AscendancyKey != r.AscendancyKey ||
                r.DescendancyKey != null && n.DescendancyKey != r.DescendancyKey ||
                r.AtlasGroup != null && n.AtlasGroup != r.AtlasGroup || r.GroupId != null && n.GroupId != r.GroupId) continue;

            int id = n.GraphId;
            var old = edits.GetValueOrDefault(id);
            var stats = old?.Stats ?? n.VanillaStats.Select(s => new PassiveStatEntry(s.StatId, s.Value)).ToList();
            bool Target(PassiveStatEntry s) => r.StatId == null || s.StatId == r.StatId;
            if (r.StatId != null && !stats.Any(Target) &&
                !(r.Operation == "reset" && n.VanillaStats.Any(s => s.StatId == r.StatId))) continue;
            if (q.StartsWith('#') ? q != "#" + id : q != "" && !Match(n.Name) && !Match(n.Id) && !Match(id.ToString())
                && !n.VanillaStats.Any(s => Match(s.StatId) || Match(s.Text))
                && !(old != null && catalog.FormatStats(stats).Any(s => Match(s.StatId) || Match(s.Text)))) continue;
            if (r.Operation == "reset") edits.Remove(id);
            else if (r.Operation == "zero")
            {
                var keep = breach ? stats.Where(catalog.Protected).ToList() : [];
                if (keep.Count < stats.Count) edits[id] = new() { Zeroed = keep.Count == 0, Stats = keep };
            }
            else
            {
                if (r.Operation == "addStat")
                {
                    var (min, max) = PassiveTreesConfig.StatValueBounds(r.AddStatId);
                    if (r.Value!.Value < min || r.Value!.Value > max)
                        throw new TreeValidation(
                            $"Значение характеристики {r.AddStatId} должно быть от {min} до {max}",
                            $"Stat value for {r.AddStatId} must be between {min} and {max}");
                }
                if (breach && r.Operation == "addStat" && (catalog.Protected(new(r.AddStatId!, checked((int)r.Value!.Value))) ||
                    stats.Any(s => s.StatId == r.AddStatId && catalog.Protected(s)))) continue;
                List<PassiveStatEntry> next = r.Operation == "addStat"
                    ? [.. stats, new(r.AddStatId!, checked((int)r.Value!.Value))]
                    : stats.Select(s => Target(s) && !(breach && catalog.Protected(s)) ? s with { Value = Adjust(s.StatId, s.Value) } : s).ToList();
                if (!next.SequenceEqual(stats)) edits[id] = new() { Stats = next };
            }
        }
        if (breach) return current with { Breach = current.Breach with { NodeOverrides = edits } };
        return atlas ? current with { AtlasNodes = edits } : current with { CharacterNodes = edits };
    }

    async Task TreeBatchAsync(StudioHttpContext ctx, string path)
    {
        try
        {
            using var reader = new StreamReader(ctx.Request.InputStream);
            string body = await reader.ReadToEndAsync();
            if (path == "/api/trees/format")
            {
                var stats = JsonSerializer.Deserialize<List<PassiveStatEntry>>(body, JsonOptions) ?? throw new JsonException();
                CheckTreeStats(stats);
                await WriteJsonAsync(ctx, 200, new { ok = true, stats = PassiveTreesCatalogBridge.Shared.FormatStats(stats) });
                return;
            }
            var r = JsonSerializer.Deserialize<TreeBatch>(body, TreePatchOptions) ?? throw new JsonException();
            if (r.Preview) BeforeSendResponse.Value = null;
            bool import = path == "/api/trees/import";
            if (import)
            {
                using var doc = JsonDocument.Parse(body);
                if (!doc.RootElement.TryGetProperty("config", out var obj) || obj.ValueKind != JsonValueKind.Object ||
                    !obj.EnumerateObject().Any())
                    throw new TreeValidation("Нет разделов патча", "Missing patch sections");
            }
            var current = _state.Current.EffectiveTrees;
            var next = import ? ImportTrees(r, current) : BulkTrees(r, current);
            var catalog = PassiveTreesCatalogBridge.Shared;
            var examples = new List<object>();
            int affectedCount = 0;
            void Count<T>(Dictionary<T, PassiveNodeOverride> before, Dictionary<T, PassiveNodeOverride> after,
                Func<T, PassiveTreesCatalogBridge.Stat[]> vanilla, string section) where T : notnull
            {
                foreach (T id in before.Keys.Union(after.Keys))
                {
                    var a = before.GetValueOrDefault(id);
                    var b = after.GetValueOrDefault(id);
                    if (a != null && b != null && a.Zeroed == b.Zeroed && a.Stats.SequenceEqual(b.Stats)) continue;
                    affectedCount++;
                    if (examples.Count >= 5) continue;
                    examples.Add(new
                    {
                        section, id,
                        before = a == null ? vanilla(id) : catalog.FormatStats(a.Stats),
                        after = b == null ? vanilla(id) : catalog.FormatStats(b.Stats)
                    });
                }
            }
            Count(current.Breach.NodeOverrides, next.Breach.NodeOverrides, k => catalog.Breach.ById[k].VanillaStats, "breach");
            if (current.Breach.GlobalNodePowerMultiplier != next.Breach.GlobalNodePowerMultiplier ||
                current.Breach.RewardTuning != next.Breach.RewardTuning ||
                !current.Breach.BranchPointCaps.OrderBy(p => p.Key).SequenceEqual(next.Breach.BranchPointCaps.OrderBy(p => p.Key)))
                affectedCount++;
            Count(current.CharacterNodes, next.CharacterNodes, k => catalog.Character.ById[k].VanillaStats, "character");
            Count(current.MasteryEffects, next.MasteryEffects, k => catalog.Character.ByHash[k].VanillaStats, "mastery");
            Count(current.AtlasNodes, next.AtlasNodes, k => catalog.Atlas.ById[k].VanillaStats, "atlas");

            // Bind confirmation to the exact request and tree state that produced the examples.
            var payload = JsonSerializer.SerializeToUtf8Bytes(new { path, current, request = r with { Preview = true, PreviewToken = null } });
            string previewToken = Convert.ToHexString(HMACSHA256.HashData(_treePreviewKey, payload));
            if (!r.Preview)
            {
                if (previewToken != r.PreviewToken || affectedCount == 0) throw new StaleTreePreview();
                _state.UpdateTrees(existing => ReferenceEquals(existing, current) ? next : throw new StaleTreePreview());
            }
            var counts = import ? r.Config! : next;
            await WriteJsonAsync(ctx, 200, new
            {
                ok = true, affectedCount, examples, previewToken, config = next, vanilla = TreeVanilla(next),
                counts = new { characterNodes = counts.CharacterNodes.Count, masteryEffects = counts.MasteryEffects.Count,
                    breachNodes = counts.Breach?.NodeOverrides?.Count ?? 0, atlasNodes = counts.AtlasNodes.Count }
            });
        }
        catch (StaleTreePreview)
        {
            await TreeError(ctx, 409, "preview_required", "Повторите предпросмотр", "Run preview again");
        }
        catch (TreeValidation ex) { await TreeError(ctx, 400, "invalid_patch", ex.Russian, ex.Message); }
        catch (Exception ex) when (ex is JsonException or OverflowException)
        {
            await TreeError(ctx, 400, "invalid_request", "Проверьте JSON и диапазон чисел", "Check JSON and numeric ranges");
        }
    }

    sealed class StaleTreePreview : Exception;
}
