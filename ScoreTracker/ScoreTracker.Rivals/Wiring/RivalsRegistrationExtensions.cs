using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Rivals.Application;
using ScoreTracker.Rivals.Domain;
using ScoreTracker.Rivals.Infrastructure;

namespace ScoreTracker.Rivals.Wiring;

public static class RivalsRegistrationExtensions
{
    public static IServiceCollection AddRivals(this IServiceCollection services)
    {
        services.AddTransient<IRivalRepository, EFRivalRepository>();
        services.AddTransient<IRivalInviteCodeRepository, EFRivalInviteCodeRepository>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddTransient<RivalSubjectResolver>();
        services.AddTransient<IPlayerVisibilityReader, PlayerVisibilityReader>();
        services.AddTransient<IPeerStandingReader, PeerStandingReader>();
        services.AddTransient<RivalAdder>();
        services.AddTransient<RivalScoreReader>();
        services.AddSingleton<IDbModelContribution, RivalsModelContribution>();
        return services;
    }

    public static void AddRivalsConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<AccountPurgeConsumer>();
        configurator.AddConsumer<OfficialPlayerLinkSaga>();
        configurator.AddConsumer<OfficialPlayerRenameSaga>();
    }
}
