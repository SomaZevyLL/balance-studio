using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandleSkipCampaignApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/skipcampaign/config")
        {
            var cfg = _state.Current.SkipCampaign;
            await WriteJsonAsync(ctx, 200, new
            {
                Version = _state.Version,
                Config = cfg,
                Limits = _skipCampaign.RewardLimits(cfg),
                Meta = new
                {
                    BaseQuestFlagsCount = SkipCampaignService.ResolveBaseCampaignQuestFlags().Count + SkipCampaignService.LabyrinthCompletions(cfg.AscendancyPoints).Length,
                    BanditQuestFlagsCount = SkipCampaignService.ResolveBanditQuestFlags(cfg.DefaultBandit).Length,
                    WaypointsCount = SkipCampaignService.ResolveAllCampaignWaypoints().Count,
                    PinnedAreasCount = SkipCampaignService.ResolveAllCampaignPinnedAreas().Count,
                    ConfigFilePath = BalanceStudioState.SkipCampaignFilePath,
                },
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/skipcampaign/save")
        {
            var req = await ReadJsonAsync<SkipCampaignConfig>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            if (!_skipCampaign.ValidateRewards(req, out var limits, out int row))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "skip_reward_invalid", Row = row }).ConfigureAwait(false);
                return true;
            }
            _state.SetSkipCampaignConfig(req);
            var saved = _state.Current.SkipCampaign;
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Config = saved,
                Limits = _skipCampaign.RewardLimits(saved),
                Meta = new
                {
                    BaseQuestFlagsCount = SkipCampaignService.ResolveBaseCampaignQuestFlags().Count + SkipCampaignService.LabyrinthCompletions(saved.AscendancyPoints).Length,
                    BanditQuestFlagsCount = SkipCampaignService.ResolveBanditQuestFlags(saved.DefaultBandit).Length,
                    WaypointsCount = SkipCampaignService.ResolveAllCampaignWaypoints().Count,
                    PinnedAreasCount = SkipCampaignService.ResolveAllCampaignPinnedAreas().Count,
                    ConfigFilePath = BalanceStudioState.SkipCampaignFilePath,
                },
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/skipcampaign/reset")
        {
            _state.ResetSkipCampaign();
            var saved = _state.Current.SkipCampaign;
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Config = saved,
                Limits = _skipCampaign.RewardLimits(saved),
                Meta = new
                {
                    BaseQuestFlagsCount = SkipCampaignService.ResolveBaseCampaignQuestFlags().Count + SkipCampaignService.LabyrinthCompletions(saved.AscendancyPoints).Length,
                    BanditQuestFlagsCount = SkipCampaignService.ResolveBanditQuestFlags(saved.DefaultBandit).Length,
                    WaypointsCount = SkipCampaignService.ResolveAllCampaignWaypoints().Count,
                    PinnedAreasCount = SkipCampaignService.ResolveAllCampaignPinnedAreas().Count,
                    ConfigFilePath = BalanceStudioState.SkipCampaignFilePath,
                },
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/skipcampaign/reward")
        {
            var entry = new SkipCampaignRewardEntry
            {
                Target = ctx.Request.QueryString["target"] ?? "",
                Kind = ctx.Request.QueryString["kind"] ?? "auto"
            };
            bool valid = _skipCampaign.ValidateRewards(new() { ExtraRewards = [entry] }, out var limits, out _);
            await WriteJsonAsync(ctx, 200, new { Ok = valid, Maximum = valid ? limits[0] : 0 }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/skipcampaign/search-items")
        {
            string q = ctx.Request.QueryString["q"] ?? "";
            bool ru = !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);
            var items = _skipCampaign.SearchRewardCandidates(q, 25, ru);
            await WriteJsonAsync(ctx, 200, new { Items = items }).ConfigureAwait(false);
            return true;
        }

        return false;
    }
}
