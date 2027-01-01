namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    static object ReadTrade(V14Engine v14, InspectEngine.Target target, int page, string q, bool en) =>
        (v14.Trade ?? throw new StudioOperationError(503)).Read(target, page, q, en, v14.Rates);
}
