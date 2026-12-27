using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Application;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.PlayerProgress.Infrastructure;

namespace ScoreTracker.PlayerProgress.Wiring;

public static class PlayerProgressRegistrationExtensions
{
    public static IServiceCollection AddPlayerProgress(this IServiceCollection services)
    {
        services.AddTransient<IPlayerStatsRepository, EFPlayerStatsRepository>();
        services.AddTransient<IPlayerStatsReader, EFPlayerStatsRepository>();
        services.AddTransient<IPlayerHistoryRepository, EFPlayerHistoryRepository>();
        services.AddTransient<ITitleRepository, EFTitleRepository>();
        services.AddTransient<IFeedbackRepository, EFFeedbackRepository>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddTransient<IPlayerScoreDataRepository, EFPlayerScoreDataRepository>();
        services.AddTransient<IScoreHighlightRepository, EFScoreHighlightRepository>();
        services.AddTransient<IPlayerMilestoneRepository, EFPlayerMilestoneRepository>();
        services.AddTransient<IPlayerSeasonRecapRepository, EFPlayerSeasonRecapRepository>();
        services.AddTransient<IPlayerFolderLevelRepository, EFPlayerFolderLevelRepository>();
        services.AddTransient<IPlayerHighlightRepository, EFPlayerHighlightRepository>();
        services.AddTransient<IPlayerHighlightCapturer, PlayerHighlightCapturer>();
        services.AddTransient<CohortScoreProvider>();
        services.AddSingleton<PumbilityProjectionCache>();
        services.AddTransient<IHardmodeRatingRepository, EFHardmodeRatingRepository>();
        services.AddTransient<IPumbilityPoolReader, PumbilityPoolReader>();
        services.AddSingleton<PumbilityCohortCache>();
        services.AddSingleton<IDbModelContribution, PlayerProgressModelContribution>();
        return services;
    }

    public static void AddPlayerProgressConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<PlayerRatingSaga>();
        configurator.AddConsumer<TitleSaga>();
        configurator.AddConsumer<PlayerHistorySaga>();
        configurator.AddConsumer<AccountPurgeConsumer>();
        configurator.AddConsumer<PlayerScoreDataDeletedConsumer>();
        configurator.AddConsumer<ScoreSessionUndoneConsumer>();
        configurator.AddConsumer<HighlightCaptureSaga>();
        configurator.AddConsumer<RecapSaga>();
        configurator.AddConsumer<PlayerHighlightSaga>();
        configurator.AddConsumer<PlayerHighlightPurgeConsumer>();
        configurator.AddConsumer<PumbilityProjectionCacheConsumer>();
        configurator.AddConsumer<HardmodeSaga>();
    }
}
