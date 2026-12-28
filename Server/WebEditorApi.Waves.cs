namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildWavesMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        WavesEngine engine) =>
        engine.BuildMeta(snapshot);
}
