namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildMercenaryMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        MercenaryEngine engine)
    {
        if (ctx != null) ctx.Response.Headers["Cache-Control"] = "no-store";
        return engine.BuildMeta(snapshot);
    }
}
