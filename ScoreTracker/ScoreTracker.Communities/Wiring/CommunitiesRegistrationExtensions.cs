using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Communities.Infrastructure;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Communities.Wiring;

public static class CommunitiesRegistrationExtensions
{
    public static IServiceCollection AddCommunities(this IServiceCollection services)
    {
        services.AddTransient<ICommunityRepository, EFCommunitiesRepository>();
        services.AddTransient<ICommunityReader, EFCommunitiesRepository>();
        services.AddTransient<CommunityFinder>();
        services.AddTransient<ActivityPictures>();
        services.AddTransient<IDiscordFeedSubscriptionRepository, EFDiscordFeedSubscriptionRepository>();
        services.AddTransient<IDiscordFeedReader, EFDiscordFeedSubscriptionRepository>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddTransient<IContributionDeletionRepository, EFContributionDeletionRepository>();
        services.AddTransient<ICommunityHighlightRepository, EFCommunityHighlightRepository>();
        services.AddTransient<IDiscordRoleRepository, EFDiscordRoleRepository>();
        services.AddTransient<IDiscordRoleService, DiscordRoleSaga>();
        services.AddSingleton<IDbModelContribution, CommunitiesModelContribution>();
        return services;
    }

    public static void AddCommunitiesConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<ContributionsDeletionConsumer>();
        configurator.AddConsumer<CommunitySaga>();
        configurator.AddConsumer<PlacesSaga>(places => places.ConcurrentMessageLimit = 1);
        configurator.AddConsumer<DiscordFeedSaga>();
        configurator.AddConsumer<AccountPurgeConsumer>();
        configurator.AddConsumer<DiscordRoleConsumer>();
        configurator.AddConsumer<CommunityHighlightIndexSaga>();
        configurator.AddConsumer<CommunityHighlightPurgeConsumer>();
        configurator.AddConsumer<PlayerHighlightBackfillConsumer>();
        configurator.AddConsumer<DiscordGatewayWatchdogSaga>();
    }
}
