using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Application;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.OfficialMirror.Infrastructure.Apis;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Contracts;

namespace ScoreTracker.OfficialMirror.Wiring;

public static class OfficialMirrorRegistrationExtensions
{
    public static IServiceCollection AddOfficialMirror(this IServiceCollection services)
    {
        services.AddHttpClient<IPiuGameApi, PiuGameApi>((provider, c) =>
        {
            c.DefaultRequestHeaders.Add("Origin",
                provider.GetRequiredService<IOptions<PiuGameConfiguration>>().Value.BaseUrl);
        });
        services.AddTransient<IOfficialSiteClient, OfficialSiteClient>();
        services.AddSingleton<AccountLanguage>();
        services.AddTransient<IOfficialUpdateReader, OfficialUpdateReader>();
        services.AddTransient<IOfficialSnapshotRepository, EFOfficialSnapshotRepository>();
        services.AddSingleton<BoardScoreStore>();
        services.AddTransient<BoardPeerReader>();
        services.AddTransient<IOfficialPlacementReader, OfficialPlacementReader>();
        services.AddTransient<IOfficialRecordRepository, EFOfficialRecordRepository>();
        services.AddTransient<IOfficialPlayerIdentityRepository, EFOfficialPlayerIdentityRepository>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddTransient<IImportResultRepository, EFImportResultRepository>();
        services.AddSingleton<IImportConcurrencyGuard, ImportConcurrencyGuard>();
        services.AddTransient<OfficialPoolReader>();
        services.AddTransient<IOfficialPoolReader>(p => p.GetRequiredService<OfficialPoolReader>());
        services.AddTransient<IOfficialPoolSource>(p => p.GetRequiredService<OfficialPoolReader>());
        services.AddTransient<IOfficialHardmodeRatingRepository, EFOfficialHardmodeRatingRepository>();
        services.AddSingleton<IDbModelContribution, OfficialMirrorModelContribution>();
        return services;
    }

    public static void AddOfficialMirrorConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<LeaderboardSweepSaga>();
        configurator.AddConsumer<SupplementRollupSaga>();
        configurator.AddConsumer<OfficialDigestFeedSaga>();
        configurator.AddConsumer<PlayerIdentitySaga>();
        configurator.AddConsumer<RunOfficialImportConsumer>();
        configurator.AddConsumer<AccountPurgeConsumer>();
        configurator.AddConsumer<RecoverInterruptedImportsConsumer>();
        configurator.AddConsumer<OfficialHardmodeSaga>();
    }
}
