using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.ChartIntelligence.Application;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.ChartIntelligence.Infrastructure;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.ChartIntelligence.Wiring;

public static class ChartIntelligenceRegistrationExtensions
{
    public static IServiceCollection AddChartIntelligence(this IServiceCollection services)
    {
        services.AddTransient<ITierListRepository, EFTierListRepository>();
        services.AddTransient<IChartDifficultyRatingRepository, EFChartDifficultyRatingRepository>();
        services.AddTransient<IChartScoringLevelRepository, EFChartScoringLevelRepository>();
        services.AddTransient<IChartPreferenceRepository, EFPreferenceRatingRepository>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddTransient<IContributionDeletionRepository, EFContributionDeletionRepository>();
        services.AddTransient<IChartScoreStatsRepository, EFChartScoreStatsRepository>();
        services.AddTransient<IFolderCohortStatsRepository, EFFolderCohortStatsRepository>();
        services.AddTransient<IChartSimilarityRepository, EFChartSimilarityRepository>();
        services.AddTransient<IPumbilityPoolCompositionRepository, EFPumbilityPoolCompositionRepository>();
        services.AddTransient<IHardmodeChartRepository, EFHardmodeChartRepository>();
        services.AddTransient<IChartPresenceRepository, EFChartPresenceRepository>();
        services.AddTransient<IHardmodeChartReader, HardmodeChartReader>();
        services.AddSingleton<IDbModelContribution, ChartIntelligenceModelContribution>();
        return services;
    }

    public static void AddChartIntelligenceConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<ContributionsDeletionConsumer>();
        configurator.AddConsumer<TierListSaga>();
        configurator.AddConsumer<ScoringDifficultySaga>();
        configurator.AddConsumer<AccountPurgeConsumer>();
        configurator.AddConsumer<ChartSimilaritySaga>();
        configurator.AddConsumer<SpeedTierListTrigger>();
        configurator.AddConsumer<HardmodeCensusSaga>();
        configurator.AddConsumer<ChartPresenceSaga>();
    }
}
