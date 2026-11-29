using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.ChartComments.Application;
using ScoreTracker.ChartComments.Domain;
using ScoreTracker.ChartComments.Infrastructure;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.ChartComments.Wiring;

public static class ChartCommentsRegistrationExtensions
{
    public static IServiceCollection AddChartComments(this IServiceCollection services)
    {
        services.AddTransient<ICommentRepository, EFCommentRepository>();
        services.AddTransient<ICommentConsentRepository, EFCommentConsentRepository>();
        services.AddTransient<ICommentReportRepository, EFCommentReportRepository>();
        services.AddTransient<ICommentRestrictionRepository, EFCommentRestrictionRepository>();
        services.AddTransient<ICommentArchiveRepository, EFCommentArchiveRepository>();
        services.AddTransient<ICommentRenderingRepository, EFCommentRenderingRepository>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddSingleton<IDbModelContribution, ChartCommentsModelContribution>();
        return services;
    }

    public static void AddChartCommentsConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<AccountPurgeConsumer>();
        configurator.AddConsumer<CommunityDeletionConsumer>();
        configurator.AddConsumer<CommentTranslationSaga>();
    }
}
