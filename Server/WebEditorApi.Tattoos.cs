namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildTattoosMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        TattoosEngine engine)
    {
        bool ru = !string.Equals(ctx?.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);
        return engine.BuildMeta(snapshot, ru);
    }
}
