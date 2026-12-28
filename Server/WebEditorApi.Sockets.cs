namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildSocketsMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        SocketsEngine engine)
    {
        _ = ctx;
        return engine.BuildMeta(snapshot);
    }
}
