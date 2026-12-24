using ScoreTracker.WeeklyChallenge.Contracts.Messages;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.CommunityTools.Contracts.Messages;
using ScoreTracker.Communities.Contracts.Messages;
using ScoreTracker.ChartIntelligence.Contracts.Messages;
using MassTransit;
using ScoreTracker.EventCompetition.Contracts.Messages;
using ScoreTracker.Identity.Contracts.Messages;
using ScoreTracker.Leaderboards.Contracts.Messages;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.PlayerProgress.Contracts.Messages;
using ScoreTracker.Recaps.Contracts.Messages;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.Seasons.Contracts.Messages;
using ScoreTracker.Translations.Contracts.Messages;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.HostedServices;

public sealed class RecurringJobRunner
{
    private readonly IBus _bus;

    public RecurringJobRunner(IBus bus)
    {
        _bus = bus;
    }

    public Task PublishRetryDueWebhookDeliveries() =>
        _bus.Publish(new RetryDueWebhookDeliveriesCommand());

    public Task PublishPruneWebhookDeliveries() =>
        _bus.Publish(new PruneWebhookDeliveriesCommand());

    public Task PublishResetDeepScans() =>
        _bus.Publish(new ResetDeepScansCommand());

    public Task PublishSubmitTranslationBatches() =>
        _bus.Publish(new SubmitTranslationBatchesCommand());

    public Task PublishCollectTranslationBatches() =>
        _bus.Publish(new CollectTranslationBatchesCommand());

    public Task PublishFlushOverdueScoreBatches() =>
        _bus.Publish(new FlushOverdueScoreBatchesCommand());

    public Task PublishProcessScoresTiersList() =>
        Task.WhenAll(
            _bus.Publish(new ProcessScoresTiersListCommand(MixEnum.Phoenix)),
            _bus.Publish(new ProcessScoresTiersListCommand(MixEnum.Phoenix2)),
            _bus.Publish(new ProcessScoresTiersListCommand(MixEnum.Rise)));

    public Task PublishCalculateScoringDifficulty() =>
        Task.WhenAll(
            _bus.Publish(new RecalculateScoringDifficultyCommand(MixEnum.Phoenix)),
            _bus.Publish(new RecalculateScoringDifficultyCommand(MixEnum.Phoenix2)));

    public Task PublishUpdateWeeklyCharts() =>
        Task.WhenAll(Enum.GetValues<MixEnum>().Where(m => m.HasWeeklyBoard())
            .Select(m => _bus.Publish(new RotateWeeklyChartsCommand(m))));

    public Task PublishRotateDailyStep() =>
        Task.WhenAll(Enum.GetValues<MixEnum>().Where(m => m.HasWeeklyBoard())
            .Select(m => _bus.Publish(new RotateDailyStepCommand(m))));

    public Task PublishCountScores() =>
        _bus.Publish(new CountScoresCommand());

    public Task PublishMeasureCalculatorScores() =>
        Task.WhenAll(
            _bus.Publish(new MeasureCalculatorScoresCommand(MixEnum.Phoenix2)),
            _bus.Publish(new MeasureCalculatorScoresCommand(MixEnum.Phoenix)));

    public Task PublishRebuildLeaderboards() =>
        _bus.Publish(new RebuildLeaderboardsCommand());

    public Task PublishProcessPassTierList() =>
        Task.WhenAll(
            _bus.Publish(new ProcessPassTierListCommand(MixEnum.Phoenix)),
            _bus.Publish(new ProcessPassTierListCommand(MixEnum.Phoenix2)),
            _bus.Publish(new ProcessPassTierListCommand(MixEnum.Rise)),
            _bus.Publish(new ProcessPassTierListCommand(MixEnum.RiseArcade)));

    public Task PublishProcessPumbilityTierList() =>
        Task.WhenAll(Enum.GetValues<MixEnum>().Where(m => m.HasPumbility())
            .Select(m => _bus.Publish(new ProcessPumbilityTierListCommand(m))));

    public Task PublishRebuildHardmodeCharts() =>
        _bus.Publish(new RebuildHardmodeChartsCommand(MixEnum.Phoenix2));

    public Task PublishRebuildChartPresence() =>
        _bus.Publish(new RebuildChartPresenceCommand(MixEnum.Phoenix2));

    public Task PublishCalculateChartLetterDifficulties() =>
        Task.WhenAll(
            _bus.Publish(new RecalculateChartLetterDifficultiesCommand(MixEnum.Phoenix)),
            _bus.Publish(new RecalculateChartLetterDifficultiesCommand(MixEnum.Phoenix2)));

    public Task PublishRecalculateChartSimilarity() =>
        Task.WhenAll(
            _bus.Publish(new RecalculateChartSimilarityCommand(MixEnum.Phoenix)),
            _bus.Publish(new RecalculateChartSimilarityCommand(MixEnum.Phoenix2)),
            _bus.Publish(new RecalculateChartSimilarityCommand(MixEnum.Rise)),
            _bus.Publish(new RecalculateChartSimilarityCommand(MixEnum.RiseArcade)));

    public Task PublishStartPhoenix2LeaderboardImport() =>
        _bus.Publish(new StartLeaderboardImportCommand(MixEnum.Phoenix2));

    public Task PublishFinishSupplementedRollUp() =>
        Task.WhenAll(
            _bus.Publish(new FinishSupplementedRollUpCommand(MixEnum.Phoenix)),
            _bus.Publish(new FinishSupplementedRollUpCommand(MixEnum.Phoenix2)));

    public Task PublishTryScheduleMoM() =>
        _bus.Publish(new TryScheduleMoMCommand());

    public Task PublishRollSeason() =>
        _bus.Publish(new RollSeasonCommand());

    public Task PublishRollupSeasonStats() =>
        _bus.Publish(new RollupSeasonStatsCommand());

    public Task PublishRebuildRecaps() =>
        _bus.Publish(new RebuildRecapsCommand());

    public Task PublishProcessAccountPurges() =>
        _bus.Publish(new ProcessAccountPurgesCommand());

    public Task PublishCrawlPiuCenter() =>
        _bus.Publish(new CrawlPiuCenterCommand());

    public Task PublishPurgePlayerHighlights() =>
        _bus.Publish(new PurgePlayerHighlightsCommand());

    public Task PublishCheckDiscordGateway() =>
        _bus.Publish(new CheckDiscordGatewayCommand());

    public Task PublishSweepDiscordRoles() =>
        _bus.Publish(new SweepDiscordRolesCommand());
}
