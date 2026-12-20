using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Identity.Application;
using ScoreTracker.Identity.Domain;
using ScoreTracker.Identity.Infrastructure;

namespace ScoreTracker.Identity.Wiring;

public static class IdentityRegistrationExtensions
{
    public static IServiceCollection AddIdentity(this IServiceCollection services)
    {
        services.AddTransient<IMergeRequestRepository, EFMergeRequestRepository>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddTransient<IAccountDeletionRepository, EFAccountDeletionRepository>();
        services.AddTransient<IImportCredentialKeyStore, EFImportCredentialKeyStore>();
        services.AddTransient<IImportCredentialProtector, ImportCredentialProtector>();
        services.AddSingleton<IDbModelContribution, IdentityModelContribution>();
        return services;
    }

    public static void AddIdentityConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<AccountPurgeSaga>();
        configurator.AddConsumer<DeepScanAllowanceHandlers>();
    }
}
