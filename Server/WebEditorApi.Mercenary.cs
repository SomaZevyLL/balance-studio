namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildMercenaryMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        MercenaryEngine engine)
    {
        _ = ctx;
        return engine.BuildMeta(snapshot);
    }
}
