using System.Net;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    sealed record TreeRequest(string? Tree, int? GraphId, uint? Hash, List<PassiveStatEntry>? Stats, bool Zeroed);

    static Task TreeFailure(StudioHttpContext ctx, Exception ex) =>
        ex is BalanceSaveException
            ? TreeError(ctx, 500, "save_failed", "Не удалось сохранить настройки деревьев", "Could not save passive tree settings")
            : TreeError(ctx, 500, "trees_failed", "Ошибка обработки деревьев", "Could not process passive trees");

    static Task TreeError(StudioHttpContext ctx, int status, string code, string ru, string en) =>
        WriteJsonAsync(ctx, status, new
        {
            ok = false, code,
            error = string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase) ? en : ru
        });

    Task TreeForbidden(StudioHttpContext ctx) => TreeError(ctx, 403, "trees_forbidden",
        $"Доступно только администратору на порту {_port}", $"Only available to administrators on port {_port}");

    async Task<bool> TryHandlePublicTreesAsync(StudioHttpContext ctx, string method, string path, bool portalOnly = false)
    {
        if (method != "GET") return false;
        if (path is "/api/trees/characters" or "/api/trees/character-overlay")
        {
            await TreeCharactersAsync(ctx, path == "/api/trees/characters", portalOnly);
            return true;
        }
        if (path is not ("/api/trees/config" or "/api/trees/graph")) return false;
        if (path == "/api/trees/graph")
        {
            var tree = ctx.Request.QueryString["tree"];
            if (tree is not ("character" or "atlas" or "breach"))
            {
                await TreeError(ctx, 400, "invalid_tree", "Укажите дерево персонажа, Атласа или Брича", "Specify character, atlas or breach");
                return true;
            }
            var catalog = PassiveTreesCatalogBridge.Shared;
            var graph = catalog.For(tree);
            await WriteResponseAsync(ctx, 200, "application/json; charset=utf-8", graph.Json);
        }
        else
        {
            var config = _state.Current.EffectiveTrees;
            var breach = config.Breach;
            var graph = PassiveTreesCatalogBridge.Shared.Breach;
            var vanilla = TreeVanilla(config);
            await WriteJsonAsync(ctx, 200, new
            {
                ok = true, config, vanilla, formatted = TreeFormatted(config),
                breach = new
                {
                    breachConfig = breach, breachNodes = breach.NodeOverrides,
                    breachVanilla = breach.NodeOverrides.Keys.ToDictionary(id => id, id => graph.ById[id].VanillaStats),
                    enablers = PassiveTreesCatalogBridge.Shared.Enablers, breachBranches = graph.Branches, activeEdits = breach.Count,
                    serverClamps = new { luckyRolls = 5, divineRolls = 10, mutationChance = .95,
                        mutatedCurrency = .65, luckySockets = 80, itemLevel = 86 }
                }
            });
        }
        return true;
    }

    static object TreeVanilla(PassiveTreesConfig config)
    {
        var catalog = PassiveTreesCatalogBridge.Shared;
        return new
        {
            breachNodes = config.Breach.NodeOverrides.Keys.ToDictionary(id => id, id => catalog.Breach.ById[id].VanillaStats),
            characterNodes = config.CharacterNodes.Keys.ToDictionary(id => id, id => catalog.Character.ById[id].VanillaStats),
            masteryEffects = config.MasteryEffects.Keys.ToDictionary(id => id, id => catalog.Character.ByHash[id].VanillaStats),
            atlasNodes = config.AtlasNodes.Keys.ToDictionary(id => id, id => catalog.Atlas.ById[id].VanillaStats)
        };
    }

    static object TreeFormatted(PassiveTreesConfig config)
    {
        var catalog = PassiveTreesCatalogBridge.Shared;
        return new
        {
            breachNodes = catalog.Breach.ById.Values
                .Where(n => config.Breach.GlobalNodePowerMultiplier != 1 || config.Breach.NodeOverrides.ContainsKey(n.GraphId))
                .ToDictionary(n => n.GraphId, n => catalog.FormatStats(config.Breach.NodeOverrides.TryGetValue(n.GraphId, out var edit)
                    ? edit.Stats : n.VanillaStats.Select(s => new PassiveStatEntry(s.StatId,
                        BreachTreeConfig.Scale(s.Key, s.Value, config.Breach.GlobalNodePowerMultiplier))).ToList())),
            characterNodes = config.CharacterNodes.ToDictionary(p => p.Key, p => catalog.FormatStats(p.Value.Stats)),
            masteryEffects = config.MasteryEffects.ToDictionary(p => p.Key, p => catalog.FormatStats(p.Value.Stats)),
            atlasNodes = config.AtlasNodes.ToDictionary(p => p.Key, p => catalog.FormatStats(p.Value.Stats))
        };
    }

    async Task TreeCharactersAsync(StudioHttpContext ctx, bool list, bool portalOnly = false)
    {
        bool publicView = portalOnly || ctx.Request.LocalEndPoint?.Port != _port || !CheckAuthorization(ctx).Authorized;
        if (publicView && !IsPlayerPublicationEnabled())
        {
            if (list)
            {
                await WriteJsonAsync(ctx, 200, new { ok = true, enabled = false, characters = Array.Empty<object>() });
                return;
            }
            await TreeError(ctx, 404, "unknown_character", "Персонаж не найден", "Character not found");
            return;
        }

        var rows = publicView
            ? _ladderService.BuildAllRows(includeHidden: false, includeShadowBanned: false)
                .Where(r => IsAccountPubliclyVisible(r.Account))
                .ToList()
            : _ladderService.BuildAllRows(includeHidden: true, includeShadowBanned: true);
        if (list)
        {
            await WriteJsonAsync(ctx, 200, new
            {
                ok = true,
                characters = rows.Select(r => new { r.Account, r.Name, r.League, r.Level, r.ClassName, r.AscendancyName })
            });
            return;
        }
        var query = ctx.Request.QueryString;
        var row = rows.FirstOrDefault(r => r.Name.Equals(query["name"], StringComparison.OrdinalIgnoreCase) &&
            r.Account.Equals(query["account"], StringComparison.OrdinalIgnoreCase));
        if (row == null || CharacterSaves.Load(row.Name) is not { } save)
        {
            await TreeError(ctx, 404, "unknown_character", "Персонаж не найден", "Character not found");
            return;
        }

        var catalog = PassiveTreesCatalogBridge.Shared;
        var characterNodes = (save.Passives ?? []).Concat(save.MainAscendancy?.Allocated ?? [])
            .Concat(save.DescendancyNodes ?? []).Select(id => (int)id).Where(catalog.Character.ById.ContainsKey).ToHashSet();
        var masteryByNode = (save.MasteryEffects ?? []).Where(p => characterNodes.Contains(p.Key) &&
            catalog.Character.ByHash.TryGetValue(p.Value, out var effect) &&
            catalog.Character.ById[p.Key].MasteryGroup is int group && effect.GroupIds.Contains(group))
            .ToDictionary(p => p.Key, p => p.Value);

        // The shared league stash supersedes legacy character presets. Never combine different presets.
        var data = Saves.LoadStash(AccountStash.Key(row.Account, row.League))?.ModuleData;
        Game.SavedAccountAtlasPassives? shared = null;
        if (data?.GetValueOrDefault(Game.AtlasPassivesKey) is { } json)
        {
            try { shared = JsonSerializer.Deserialize<Game.SavedAccountAtlasPassives>(json); }
            catch (JsonException) { /* Fall back to the character save. */ }
        }
        var presets = shared?.Presets is { Count: > 0 } ? shared.Presets : save.AtlasPassivePresets ?? [];
        string? active = (shared?.Presets is { Count: > 0 } ? data : save.ModuleData)?.GetValueOrDefault(Game.AtlasActiveKey);
        if (!int.TryParse(active, out int index) || index < 0 || index >= presets.Count)
            index = presets.FindIndex(p => p is { Count: > 0 });
        var atlasNodes = (index < 0 ? [] : presets[index] ?? []).Select(id => (int)id)
            .Where(catalog.Atlas.ById.ContainsKey).ToHashSet();
        var config = _state.Current.EffectiveTrees;
        int modifiedOverlapCount = characterNodes.Count(id => config.CharacterNodes.ContainsKey(id) ||
            masteryByNode.TryGetValue((ushort)id, out ushort hash) && config.MasteryEffects.ContainsKey(hash))
            + atlasNodes.Count(config.AtlasNodes.ContainsKey);
        await WriteJsonAsync(ctx, 200, new
        {
            ok = true, characterNodes, masteryEffects = masteryByNode.Values.Distinct(), masteryByNode, atlasNodes, modifiedOverlapCount
        });
    }

    async Task HandleTreesAdminAsync(StudioHttpContext ctx, string method, string path)
    {
        if (ctx.Request.LocalEndPoint?.Port != _port)
        {
            await TreeForbidden(ctx);
            return;
        }
        var catalog = PassiveTreesCatalogBridge.Shared;
        if (method == "POST" && path is "/api/trees/bulk" or "/api/trees/import" or "/api/trees/format")
        {
            await TreeBatchAsync(ctx, path);
            return;
        }
        if (method == "GET" && path == "/api/trees/stats/search")
        {
            var query = ctx.Request.QueryString;
            int limit = int.TryParse(query["limit"], out int n) ? n : 50;
            await WriteJsonAsync(ctx, 200, new { ok = true, stats = catalog.SearchStats(query["q"], limit) });
            return;
        }
        if (method == "POST" && path == "/api/trees/breach/save")
        {
            BreachTreeConfig? settings;
            try { settings = await ReadJsonAsync<BreachTreeConfig>(ctx); }
            catch (JsonException) { settings = null; }
            if (settings == null || settings.BranchPointCaps?.Keys.Any(k => k is < 0 or > 3) == true)
            {
                await TreeError(ctx, 400, "invalid_breach", "Проверьте настройки Брича", "Check Breach settings");
                return;
            }
            _state.UpdateTrees(c => c with { Breach = settings with { NodeOverrides = c.Breach.NodeOverrides } });
            await WriteJsonAsync(ctx, 200, new { ok = true, version = _state.Version, config = _state.Current.EffectiveTrees });
            return;
        }
        if (method != "POST" || path is not ("/api/trees/node/save" or "/api/trees/node/reset" or
            "/api/trees/mastery/save" or "/api/trees/mastery/reset" or "/api/trees/reset"))
        {
            await TreeError(ctx, 404, "unknown_route", "Неизвестный маршрут", "Unknown route");
            return;
        }

        TreeRequest? request;
        try { request = await ReadJsonAsync<TreeRequest>(ctx); }
        catch (JsonException) { request = null; }
        bool mastery = path.StartsWith("/api/trees/mastery/", StringComparison.Ordinal);
        bool clear = path == "/api/trees/reset";
        if (request is null || !mastery && request.Tree is not ("character" or "atlas" or "breach") && !(clear && request.Tree == "all"))
        {
            await TreeError(ctx, 400, "invalid_request", "Проверьте JSON и тип дерева", "Check JSON and tree type");
            return;
        }
        bool atlas = request.Tree == "atlas";
        int id = request.GraphId ?? -1;
        uint hash = request.Hash ?? uint.MaxValue;
        if (!clear && (mastery ? !catalog.Character.ByHash.ContainsKey(hash) :
            !catalog.For(request.Tree!).ById.ContainsKey(id)))
        {
            await TreeError(ctx, 400, "unknown_target", "Неизвестный узел или эффект", "Unknown node or effect");
            return;
        }

        PassiveNodeOverride? edit = null;
        if (path.EndsWith("/save", StringComparison.Ordinal))
        {
            if (!request.Zeroed && request.Stats is not { Count: > 0 })
            {
                await TreeError(ctx, 400, "empty_stats", "Укажите характеристики или zeroed=true", "Supply stats or set zeroed=true");
                return;
            }
            if (request.Stats?.Any(s => !catalog.ValidStat(s)) == true)
            {
                await TreeError(ctx, 400, "unknown_stat", "Неизвестный statId", "Unknown statId");
                return;
            }
            if (request.Stats?.FirstOrDefault(s => !PassiveTreesConfig.IsSafeStatValue(s.StatId, s.Value)) is { } badVal)
            {
                var (min, max) = PassiveTreesConfig.StatValueBounds(badVal.StatId);
                await TreeError(ctx, 400, "stat_value_out_of_range",
                    $"Значение характеристики {badVal.StatId} должно быть от {min} до {max}",
                    $"Stat value for {badVal.StatId} must be between {min} and {max}");
                return;
            }
            edit = new() { Stats = request.Stats ?? [], Zeroed = request.Zeroed };
        }

        Dictionary<T, PassiveNodeOverride> Change<T>(Dictionary<T, PassiveNodeOverride> entries, T key) where T : notnull
        {
            var next = new Dictionary<T, PassiveNodeOverride>(entries);
            if (edit is null) next.Remove(key);
            else next[key] = edit;
            return next;
        }

        _state.UpdateTrees(config =>
        {
            if (clear) return request.Tree switch
            {
                "all" => new(),
                "breach" => config with { Breach = new() },
                "character" => config with { CharacterNodes = [], MasteryEffects = [] },
                _ => config with { AtlasNodes = [] }
            };
            if (mastery) return config with { MasteryEffects = Change(config.MasteryEffects, hash) };
            if (request.Tree == "breach")
                return config with { Breach = config.Breach with { NodeOverrides = Change(config.Breach.NodeOverrides, id) } };
            return atlas ? config with { AtlasNodes = Change(config.AtlasNodes, id) }
                : config with { CharacterNodes = Change(config.CharacterNodes, id) };
        });
        await WriteJsonAsync(ctx, 200, new { ok = true, version = _state.Version, config = _state.Current.EffectiveTrees });
    }
}
