namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildDefenceMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        DefenceEngine engine)
    {
        _ = ctx;
        return engine.BuildMeta(snapshot);
    }
}
