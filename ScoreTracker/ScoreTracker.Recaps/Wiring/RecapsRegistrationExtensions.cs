using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Infrastructure;

namespace ScoreTracker.Recaps.Wiring;

public static class RecapsRegistrationExtensions
{
    public static IServiceCollection AddRecaps(this IServiceCollection services)
    {
        services.AddTransient<IRecapRepository, EFRecapRepository>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddTransient<EverybodyReader>();
        services.AddTransient<RecapMaker>();
        services.AddTransient<EverybodysSummaries>();
        services.AddTransient<WhatToShowInstead>();
        services.AddSingleton<RecapGate>();
        services.AddSingleton<RecapRuns>();
        services.AddSingleton<KeptMornings>();
        services.AddSingleton<BusyPlayers>();
        services.AddSingleton<PurgedAccounts>();
        services.AddSingleton<IDbModelContribution, RecapsModelContribution>();
        return services;
    }

    public static void AddRecapsConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<RecapSaga>().Endpoint(line => line.Name = "YearRecaps");
        configurator.AddConsumer<ScoresChangedConsumer>();
        configurator.AddConsumer<AccountPurgeConsumer>();
    }
}
