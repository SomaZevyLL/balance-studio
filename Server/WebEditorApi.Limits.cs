namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildLimitsMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        LimitsEngine engine) =>
        engine.BuildMeta(snapshot);
}
