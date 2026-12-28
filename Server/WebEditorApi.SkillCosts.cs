namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildSkillCostsMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        SkillCostsEngine engine)
    {
        _ = ctx;
        return engine.BuildMeta(snapshot);
    }
}
