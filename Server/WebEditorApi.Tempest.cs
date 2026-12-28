namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildTempestMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        TempestEngine engine) =>
        engine.BuildMeta(snapshot);
}
