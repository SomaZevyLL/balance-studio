namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildEncountersMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        EncountersEngine engine) =>
        engine.BuildMeta(snapshot);
}
