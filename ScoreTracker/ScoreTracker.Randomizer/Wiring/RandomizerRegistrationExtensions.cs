using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Randomizer.Application;
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.Randomizer.Infrastructure;

namespace ScoreTracker.Randomizer.Wiring;

public static class RandomizerRegistrationExtensions
{
    public static IServiceCollection AddRandomizer(this IServiceCollection services)
    {
        services.AddTransient<IRandomizerRepository, EFRandomizerRepository>();
        services.AddTransient<IDrawRepository, EFDrawRepository>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddSingleton<IDbModelContribution, RandomizerModelContribution>();
        return services;
    }

    public static void AddRandomizerConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<AccountPurgeConsumer>();
    }
}
