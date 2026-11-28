using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Data.Persistence;
using ScoreTracker.HomePage.Application;
using ScoreTracker.HomePage.Domain;
using ScoreTracker.HomePage.Infrastructure;

namespace ScoreTracker.HomePage.Wiring;

public static class HomePageRegistrationExtensions
{
    public static IServiceCollection AddHomePage(this IServiceCollection services)
    {
        services.AddTransient<IHomePageRepository, EFHomePageRepository>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddSingleton<IDbModelContribution, HomePageModelContribution>();
        return services;
    }

    public static void AddHomePageConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<AccountPurgeConsumer>();
    }
}
