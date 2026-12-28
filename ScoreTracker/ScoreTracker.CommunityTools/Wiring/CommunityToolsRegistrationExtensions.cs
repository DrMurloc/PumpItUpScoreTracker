using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ScoreTracker.CommunityTools.Application;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.CommunityTools.Wiring;

public static class CommunityToolsRegistrationExtensions
{
    public static IServiceCollection AddCommunityTools(this IServiceCollection services)
    {
        services.AddTransient<IToolRepository, EFToolRepository>();
        services.AddTransient<IToolPageRepository, EFToolPageRepository>();
        services.AddTransient<ToolReach>();
        services.AddTransient<DiscordNames>();
        services.AddTransient<IToolKeyRepository, EFToolKeyRepository>();
        services.AddTransient<IWebhookDeliveryRepository, EFWebhookDeliveryRepository>();
        services.AddTransient<IToolSecretProtector, ToolSecretProtector>();
        services.AddTransient<IToolSecretReader, EFToolSecretReader>();
        services.AddTransient<IToolActivityRepository, EFToolActivityRepository>();
        services.AddTransient<IToolMakerBanRepository, EFToolMakerBanRepository>();
        services.AddTransient<IWebhookDeliveryDispatcher, WebhookDeliveryDispatcher>();
        services.AddSingleton<IWebhookDeliveryClient>(provider =>
        {
            var configuration = provider.GetRequiredService<IOptions<CommunityToolsConfiguration>>();
            return new WebhookDeliveryClient(WebhookConnections.Client(configuration), configuration);
        });
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddTransient<ISessionDeliveryClient, SessionDeliveryClient>();
        services.AddMemoryCache();
        services.AddSingleton<IDbModelContribution, CommunityToolsModelContribution>();
        services.AddOptions<CommunityToolsConfiguration>();
        return services;
    }

    public static void AddCommunityToolsConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<AccountMergeConsumer>();
        configurator.AddConsumer<AccountPurgeConsumer>();
        configurator.AddConsumer<WebhookDeliverySaga>();
        configurator.AddConsumer<WebhookMaintenanceSaga>();
    }
}
