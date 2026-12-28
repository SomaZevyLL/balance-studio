namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildSanctumMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        SanctumEngine engine) =>
        engine.BuildMeta(snapshot);
}
