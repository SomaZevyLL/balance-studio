namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildFlasksMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        FlasksEngine engine)
    {
        _ = ctx;
        return engine.BuildMeta(snapshot);
    }
}
