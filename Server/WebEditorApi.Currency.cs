namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildCurrencyMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        CurrencyEngine engine)
    {
        bool ru = !string.Equals(ctx?.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);
        return engine.BuildMeta(snapshot, ru);
    }
}
