namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildFavouredMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        FavouredEngine engine)
    {
        _ = ctx;
        return engine.BuildMeta(snapshot);
    }
}
