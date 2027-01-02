using MassTransit;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Wiring;

public static class CatalogRegistrationExtensions
{
    public static IServiceCollection AddCatalog(this IServiceCollection services)
    {
        services.AddSingleton(provider =>
        {
            var reader = ActivatorUtilities.CreateInstance<ChartCatalogReader>(provider);
            return new ChartCatalogKeeper(() => Task.Run(reader.Read),
                provider.GetRequiredService<IDateTimeOffsetAccessor>(),
                provider.GetRequiredService<ILogger<ChartCatalogKeeper>>());
        });
        services.AddTransient<IChartRepository, EFChartRepository>();
        services.AddTransient<IExternalChartAliasRepository, EFExternalChartAliasRepository>();
        services.AddTransient<IChartSkillMetricRepository, EFChartSkillMetricRepository>();
        services.AddTransient<IChartSkillReader, EFChartSkillMetricRepository>();
        services.AddTransient<IChartFolderBaselineRepository, EFChartFolderBaselineRepository>();
        services.AddTransient<IArchivedSkillTagRepository, EFArchivedSkillTagRepository>();
        services.AddTransient<IChartStepChartRepository, EFChartStepChartRepository>();
        services.AddTransient<IAvatarRepository, EFAvatarRepository>();
        services.AddTransient<IMixVersionRepository, EFMixVersionRepository>();
        services.AddTransient<ISongMixRepository, EFSongMixRepository>();
        services.AddTransient<ISearchTallyRepository, EFSearchTallyRepository>();
        services.AddTransient<ICatalogSongRepository, EFCatalogSongRepository>();
        services.AddTransient<IPatchRepository, EFPatchRepository>();
        services.AddHttpClient<IOfficialChannelClient, YouTubeClient>().RemoveAllLoggers();
        services.AddTransient<IGitHubClient>(provider => new GitHubClient(provider.GetRequiredService<IOptions<StepFilesConfiguration>>()));
        services.AddTransient<IStepChartReleaseRepository, EFStepChartReleaseRepository>();
        services.AddSingleton<StepChartDesk>();
        services.AddTransient<StepChartReleases>();
        services.AddSingleton<PatchDesk>();
        services.AddTransient<PatchJudge>();
        services.AddTransient<PatchSongWriter>();
        services.AddTransient<StepChartIngest>();
        services.AddTransient<ChartFactReader>();
        services.AddTransient<PqlFactReader>();
        services.AddTransient<CatalogMemory>();
        services.AddTransient<ChartNameReader>();
        services.AddTransient<SongReader>();
        services.AddTransient<MixReader>();
        services.AddTransient<ListFinder>();
        services.AddTransient<ChartListSorter>();
        services.AddTransient<ArtistReader>();
        services.AddSingleton(provider => new PqlFactKeeper(catalog => Task.Run(async () =>
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<PqlFactReader>()
                    .LayOut(catalog, Enum.GetValues<MixEnum>(), CancellationToken.None);
            }), provider.GetRequiredService<IMemoryCache>(), provider.GetRequiredService<IDateTimeOffsetAccessor>(),
            provider.GetRequiredService<ILogger<PqlFactKeeper>>()));
        services.AddSingleton<IDbModelContribution, CatalogModelContribution>();
        return services;
    }

    public static void AddCatalogConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<PiuCenterSnapshotSaga>();
        configurator.AddConsumer<PatchSaga>();
        configurator.AddConsumer<StepChartSaga>();
    }
}
