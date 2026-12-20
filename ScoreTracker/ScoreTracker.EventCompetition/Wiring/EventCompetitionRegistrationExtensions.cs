using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Application;
using ScoreTracker.EventCompetition.Domain;
using ScoreTracker.EventCompetition.Infrastructure;

namespace ScoreTracker.EventCompetition.Wiring;

public static class EventCompetitionRegistrationExtensions
{
    public static IServiceCollection AddEventCompetition(this IServiceCollection services)
    {
        services.AddTransient<ITournamentRepository, EFTournamentRepository>();
        services.AddTransient<IMoMRepository, EFMoMRepository>();
        services.AddTransient<IMoMReadRepository, EFMoMReadRepository>();
        services.AddTransient<IQualifiersRepository, EFQualifiersRepository>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddTransient<IContributionDeletionRepository, EFContributionDeletionRepository>();
        services.AddSingleton<IDbModelContribution, EventCompetitionModelContribution>();
        return services;
    }

    public static void AddEventCompetitionConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<ContributionsDeletionConsumer>();
        configurator.AddConsumer<QualifiersSaga>();
        configurator.AddConsumer<MarchOfMurlocsHandler>();
        configurator.AddConsumer<AccountPurgeConsumer>();
    }
}
