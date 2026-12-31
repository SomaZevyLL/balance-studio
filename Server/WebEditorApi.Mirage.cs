namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    object BuildMirageRestoredConfigPayload()
    {
        var cfg = _state.Current.EffectiveMirageRestored;
        var items = Program.Items;
        bool baryaAvailable = items?.ById(MirageRestoredEngine.BlackBaryaId) is { Supported: true };
        bool varashtaAvailable = Game.Npcs?.Find(MirageRestoredEngine.VarashtaNpcId) is { Supported: true };
        bool essenceSupported = items?.ById(MirageRestoredEngine.EssenceDesolationId) is { Supported: true };
        bool essenceRetired = ItemDrops.IsRetired(MirageRestoredEngine.EssenceDesolationId);

        var wishes = MirageRestoredEngine.WishCatalog.Select(w => new
        {
            w.Id,
            w.Family,
            w.NameRu,
            w.NameEn,
            w.EffectRu,
            w.EffectEn,
            w.BonusCacheKind,
            w.GuaranteedItemId,
            StatCount = w.ExtraStats.Count,
        }).ToArray();

        var pairs = MirageRestoredEngine.UniqueConversionPairs.Select(p => new
        {
            p.AfarudName,
            p.MarakethName,
            p.BaseTypeId,
        }).ToArray();

        return new
        {
            Ok = true,
            Config = cfg,
            Wishes = wishes,
            ConversionPairs = pairs,
            Catalog = new
            {
                WishPoolCount = wishes.Length,
                ConversionPairCount = pairs.Length,
                AstrolabeCount = MirageRestoredEngine.AstrolabeIds.Length,
                BlackBaryaAvailable = baryaAvailable,
                VarashtaAvailable = varashtaAvailable,
                EssenceDesolationSupported = essenceSupported,
                EssenceDesolationRetired = essenceRetired,
                MirageEnvironmentRow = MirageRestoredEngine.ResolveMirageEnvironmentRow(),
                AstralChainBeamRow = MirageRestoredEngine.ResolveAstralChainBeamRow(),
                ReturnSkillAvailable = MirageRestoredEngine.IsClientRegisteredGrantedEffect(MirageRestoredEngine.MirageReturnEffectId),
                EngineActive = _mirageRestored?.IsRegistered ?? false,
            },
        };
    }

    async Task<bool> TryHandleMirageRestoredApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/restored/mirage/config")
        {
            await WriteJsonAsync(ctx, 200, BuildMirageRestoredConfigPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/restored/mirage/config")
        {
            MirageRestoredConfig? req;
            try
            {
                req = await ReadJsonAsync<MirageRestoredConfig>(ctx).ConfigureAwait(false);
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
            _state.SetMirageRestoredConfig(req);
            await WriteJsonAsync(ctx, 200, BuildMirageRestoredConfigPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/restored/mirage/reset")
        {
            _state.ResetMirageRestoredConfig();
            await WriteJsonAsync(ctx, 200, BuildMirageRestoredConfigPayload()).ConfigureAwait(false);
            return true;
        }

        return false;
    }
}
