namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    const int MaxProgressionPlayerQueryLength = 64;

    internal static string? ExtractProgressionPlayerQuery(StudioHttpContext? ctx)
    {
        if (ctx is null) return null;
        string? raw = ctx.Request.QueryString["player"];
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string trimmed = raw.Trim();
        return trimmed.Length > MaxProgressionPlayerQueryLength
            ? trimmed[..MaxProgressionPlayerQueryLength]
            : trimmed;
    }

    internal static object BuildProgressionMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        ProgressionEngine engine) =>
        engine.BuildMeta(snapshot, ExtractProgressionPlayerQuery(ctx));
}
