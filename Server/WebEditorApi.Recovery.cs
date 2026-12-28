namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildRecoveryMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        RecoveryEngine engine)
    {
        _ = ctx;
        return engine.BuildMeta(snapshot);
    }
}
