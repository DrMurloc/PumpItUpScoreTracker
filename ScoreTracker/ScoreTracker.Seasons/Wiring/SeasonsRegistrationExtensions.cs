using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Seasons.Application;
using ScoreTracker.Seasons.Contracts;
using ScoreTracker.Seasons.Domain;
using ScoreTracker.Seasons.Infrastructure;

namespace ScoreTracker.Seasons.Wiring;

public static class SeasonsRegistrationExtensions
{
    public static IServiceCollection AddSeasons(this IServiceCollection services)
    {
        services.AddSingleton<IDbModelContribution, SeasonsModelContribution>();
        services.AddTransient<ISeasonRepository, EFSeasonRepository>();
        services.AddTransient<ISeasonReader, EFSeasonRepository>();
        services.AddScoped<ISeasonsUiGate, SeasonsUiGate>();
        return services;
    }

    public static void AddSeasonsConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<SeasonRollSaga>();
    }
}
