using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.WeeklyChallenge.Application;
using ScoreTracker.WeeklyChallenge.Domain;
using ScoreTracker.WeeklyChallenge.Infrastructure;

namespace ScoreTracker.WeeklyChallenge.Wiring;

public static class WeeklyChallengeRegistrationExtensions
{
    public static IServiceCollection AddWeeklyChallenge(this IServiceCollection services)
    {
        services.AddTransient<IWeeklyTournamentRepository, EFWeeklyTourneyRepository>();
        services.AddTransient<IWeeklyPlacingReader, EFWeeklyTourneyRepository>();
        services.AddTransient<IWeeklyHistoryRepository, EFWeeklyHistoryRepository>();
        services.AddTransient<IDailyStepRepository, EFDailyStepRepository>();
        services.AddTransient<IDailyStepReader, EFDailyStepRepository>();
        services.AddTransient<IChallengeEntryReader, EFChallengeEntryReader>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddTransient<IContributionDeletionRepository, EFContributionDeletionRepository>();
        services.AddSingleton<FinishedWeeks>();
        services.AddSingleton<IDbModelContribution, WeeklyChallengeModelContribution>();
        return services;
    }

    public static void AddWeeklyChallengeConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<ContributionsDeletionConsumer>();
        configurator.AddConsumer<WeeklyTournamentSaga>();
        configurator.AddConsumer<DailyStepSaga>();
        configurator.AddConsumer<AccountPurgeConsumer>();
    }
}
