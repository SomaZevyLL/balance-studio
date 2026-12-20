using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    LabEnchantCatalogBridge EffectiveLabEnchantCatalog =>
        _labEnchantCatalog ??= new LabEnchantCatalogBridge(StatDescriptionFormatter.Load());

    object BuildLabEnchantOrbConfigPayload()
    {
        var cfg = _state.Current.EffectiveLabEnchantOrb;
        var stats = EffectiveLabEnchantCatalog.BuildStats();
        return new
        {
            Ok = true,
            Config = cfg,
            Catalog = stats,
        };
    }

    object BuildLabEnchantOrbPoolPayload(HttpListenerContext ctx)
    {
        string slot = ctx.Request.QueryString["slot"] ?? "helmet";
        string tier = ctx.Request.QueryString["tier"] ?? "eternal";
        string q = ctx.Request.QueryString["q"] ?? "";
        int page = int.TryParse(ctx.Request.QueryString["page"], out int p) ? p : 1;
        int pageSize = int.TryParse(ctx.Request.QueryString["pageSize"], out int ps) ? ps : 50;

        var (items, total) = EffectiveLabEnchantCatalog.SearchPool(slot, tier, q, page, pageSize);
        return new
        {
            Ok = true,
            Slot = LabEnchantCatalogBridge.TryParseSlotKey(slot, out var parsedSlot)
                ? LabEnchantCatalogBridge.SlotToKey(parsedSlot)
                : "all",
            Tier = string.IsNullOrWhiteSpace(tier) ? LabEnchantOrbConfig.TierAll : LabEnchantOrbConfig.NormalizeTierMode(tier),
            Query = q,
            Page = Math.Max(1, page),
            PageSize = Math.Clamp(pageSize, 1, 200),
            Total = total,
            Items = items.Select(e => new
            {
                e.ModId,
                e.Hash,
                e.Name,
                e.Description,
                e.SlotKey,
                e.Tier,
                e.Level,
                e.Weight,
                e.SkillDisplayName,
                HasSkillLink = e.SkillKeys.Count > 0,
            }),
        };
    }

    async Task<bool> TryHandleLabEnchantOrbApiAsync(HttpListenerContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/crafting/lab-orb/config")
        {
            await WriteJsonAsync(ctx, 200, BuildLabEnchantOrbConfigPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/crafting/lab-orb/pool")
        {
            await WriteJsonAsync(ctx, 200, BuildLabEnchantOrbPoolPayload(ctx)).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/crafting/lab-orb/config")
        {
            LabEnchantOrbConfig? req;
            try
            {
                req = await ReadJsonAsync<LabEnchantOrbConfig>(ctx).ConfigureAwait(false);
            }
            catch
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Invalid JSON payload" }).ConfigureAwait(false);
                return true;
            }
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            _state.SetLabEnchantOrbConfig(req);
            _labEnchantOrb?.SyncFromState();
            await WriteJsonAsync(ctx, 200, BuildLabEnchantOrbConfigPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/crafting/lab-orb/reset")
        {
            _state.ResetLabEnchantOrbConfig();
            _labEnchantOrb?.SyncFromState();
            await WriteJsonAsync(ctx, 200, BuildLabEnchantOrbConfigPayload()).ConfigureAwait(false);
            return true;
        }

        return false;
    }
}
