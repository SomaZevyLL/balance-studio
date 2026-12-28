namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildShrineMixMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        ShrineMixEngine engine)
    {
        bool ru = ctx is null || !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);
        return engine.BuildMeta(snapshot, ru);
    }
}
