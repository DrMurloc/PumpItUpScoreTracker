using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Translations.Application;
using ScoreTracker.Translations.Domain;
using ScoreTracker.Translations.Infrastructure;

namespace ScoreTracker.Translations.Wiring;

public static class TranslationsRegistrationExtensions
{
    public static IServiceCollection AddTranslations(this IServiceCollection services)
    {
        services.AddTransient<ITranslationRequestRepository, EFTranslationRequestRepository>();
        services.AddTransient<ITranslationBatchRepository, EFTranslationBatchRepository>();
        services.AddSingleton<IDbModelContribution, TranslationsModelContribution>();
        return services;
    }

    public static void AddTranslationsConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<TranslationPipelineSaga>();
    }
}
