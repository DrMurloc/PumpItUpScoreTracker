using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Operations.Application;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Domain;
using ScoreTracker.Operations.Infrastructure;

namespace ScoreTracker.Operations.Wiring;

public static class OperationsRegistrationExtensions
{
    public static IServiceCollection AddOperations(this IServiceCollection services)
    {
        services.AddSingleton<IDbModelContribution, OperationsModelContribution>();
        services.AddTransient<IRunRepository, EFRunRepository>();
        services.AddSingleton<CurrentStep>();
        services.AddSingleton<ILoggerProvider, LoggedErrors>();
        services.AddSingleton<RunLog>();
        services.AddSingleton<IRunLog>(provider => provider.GetRequiredService<RunLog>());
        return services;
    }

    public static void UseRunLog(this IBusFactoryConfigurator bus, IServiceProvider services)
    {
        var steps = new StepsOnTheBus(services.GetRequiredService<RunLog>());
        bus.ConnectConsumerConfigurationObserver(steps);
        bus.ConfigurePublish(publish => publish.UseExecute(steps.Join));
    }
}
