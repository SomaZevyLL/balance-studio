namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildAilmentsMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        AilmentsEngine engine)
    {
        _ = ctx;
        return engine.BuildMeta(snapshot);
    }
}
