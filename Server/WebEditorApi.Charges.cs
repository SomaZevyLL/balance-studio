namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildChargesMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        ChargesEngine engine)
    {
        _ = ctx;
        return engine.BuildMeta(snapshot);
    }
}
