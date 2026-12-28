namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildKiracMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        KiracEngine engine)
    {
        _ = ctx;
        return engine.BuildMeta(snapshot);
    }
}
