using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Leaderboards.Application;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.Leaderboards.Infrastructure;

namespace ScoreTracker.Leaderboards.Wiring;

public static class LeaderboardsRegistrationExtensions
{
    public static IServiceCollection AddLeaderboards(this IServiceCollection services)
    {
        services.AddTransient<IPlayerNumberRepository, EFPlayerNumberRepository>();
        services.AddTransient<ILeaderboardMondayRepository, EFLeaderboardMondayRepository>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddTransient<MixStandingsReader>();
        services.AddTransient<MondayKeeper>();
        services.AddSingleton<BusyPlayers>();
        services.AddSingleton<IDbModelContribution, LeaderboardsModelContribution>();
        return services;
    }

    public static void AddLeaderboardsConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<PlayerNumberSaga>();
        configurator.AddConsumer<AccountPurgeConsumer>();
    }
}
