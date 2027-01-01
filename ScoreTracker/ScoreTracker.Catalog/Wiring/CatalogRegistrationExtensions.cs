using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Catalog.Wiring;

public static class CatalogRegistrationExtensions
{
    public static IServiceCollection AddCatalog(this IServiceCollection services)
    {
        services.AddSingleton(provider =>
        {
            var reader = new ChartCatalogReader(provider.GetRequiredService<IDbContextFactory<ChartAttemptDbContext>>());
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
        services.AddTransient<StepChartIngest>();
        services.AddTransient<ChartFactReader>();
        services.AddTransient<PqlFactReader>();
        services.AddSingleton<IDbModelContribution, CatalogModelContribution>();
        return services;
    }

    public static void AddCatalogConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<PiuCenterCrawlSaga>();
        configurator.AddConsumer<StepChartReprocessConsumer>();
    }
}
