using System.Net;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    sealed record TreeRequest(string? Tree, int? GraphId, uint? Hash, List<PassiveStatEntry>? Stats, bool Zeroed);

    static Task TreeFailure(HttpListenerContext ctx, Exception ex) =>
        ex is BalanceSaveException
            ? TreeError(ctx, 500, "save_failed", "Не удалось сохранить настройки деревьев", "Could not save passive tree settings")
            : TreeError(ctx, 500, "trees_failed", "Ошибка обработки деревьев", "Could not process passive trees");

    static Task TreeError(HttpListenerContext ctx, int status, string code, string ru, string en) =>
        WriteJsonAsync(ctx, status, new
        {
            ok = false, code,
            error = string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase) ? en : ru
        });

    static Task TreeForbidden(HttpListenerContext ctx) => TreeError(ctx, 403, "trees_forbidden",
        "Доступно только администратору на порту 7075", "Only available to administrators on port 7075");

    async Task<bool> TryHandlePublicTreesAsync(HttpListenerContext ctx, string method, string path)
    {
        if (method != "GET" || path is not ("/api/trees/config" or "/api/trees/graph")) return false;
        if (path == "/api/trees/graph")
        {
            var tree = ctx.Request.QueryString["tree"];
            if (tree is not ("character" or "atlas"))
            {
                await TreeError(ctx, 400, "invalid_tree", "Укажите дерево персонажа или Атласа", "Specify character or atlas");
                return true;
            }
            var catalog = PassiveTreesCatalogBridge.Shared;
            var graph = tree == "character" ? catalog.Character : catalog.Atlas;
            await WriteResponseAsync(ctx, 200, "application/json; charset=utf-8", graph.Json);
        }
        else
        {
            var config = _state.Current.EffectiveTrees;
            var vanilla = new
            {
                characterNodes = config.CharacterNodes.Keys.ToDictionary(id => id,
                    id => PassiveTreesCatalogBridge.Shared.Character.ById[id].VanillaStats),
                masteryEffects = config.MasteryEffects.Keys.ToDictionary(hash => hash,
                    hash => PassiveTreesCatalogBridge.Shared.Character.ByHash[hash].VanillaStats),
                atlasNodes = config.AtlasNodes.Keys.ToDictionary(id => id,
                    id => PassiveTreesCatalogBridge.Shared.Atlas.ById[id].VanillaStats)
            };
            await WriteJsonAsync(ctx, 200, new { ok = true, config, vanilla });
        }
        return true;
    }

    async Task HandleTreesAdminAsync(HttpListenerContext ctx, string method, string path)
    {
        if (_port != 7075 || ctx.Request.LocalEndPoint?.Port != _port)
        {
            await TreeForbidden(ctx);
            return;
        }
        var catalog = PassiveTreesCatalogBridge.Shared;
        if (method == "GET" && path == "/api/trees/stats/search")
        {
            var query = ctx.Request.QueryString;
            int limit = int.TryParse(query["limit"], out int n) ? n : 50;
            await WriteJsonAsync(ctx, 200, new { ok = true, stats = catalog.SearchStats(query["q"], limit) });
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
        if (request is null || !mastery && request.Tree is not ("character" or "atlas") && !(clear && request.Tree == "all"))
        {
            await TreeError(ctx, 400, "invalid_request", "Проверьте JSON и тип дерева", "Check JSON and tree type");
            return;
        }
        bool atlas = request.Tree == "atlas";
        int id = request.GraphId ?? -1;
        uint hash = request.Hash ?? uint.MaxValue;
        if (!clear && (mastery ? !catalog.Character.ByHash.ContainsKey(hash) :
            !(atlas ? catalog.Atlas : catalog.Character).ById.ContainsKey(id)))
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
                "character" => config with { CharacterNodes = [], MasteryEffects = [] },
                _ => config with { AtlasNodes = [] }
            };
            if (mastery) return config with { MasteryEffects = Change(config.MasteryEffects, hash) };
            return atlas ? config with { AtlasNodes = Change(config.AtlasNodes, id) }
                : config with { CharacterNodes = Change(config.CharacterNodes, id) };
        });
        await WriteJsonAsync(ctx, 200, new { ok = true, version = _state.Version, config = _state.Current.EffectiveTrees });
    }
}
