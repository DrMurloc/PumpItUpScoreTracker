using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;

namespace ScoreTracker.Tests.Components;

internal static class HardmodeStub
{
    public static IServiceCollection AddHardmodeStub(this IServiceCollection services)
    {
        var reader = new Mock<IHardmodeChartReader>();
        reader.Setup(h => h.GetQualifyingCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<HardmodeChartEntry>());
        reader.Setup(h => h.GetMostHeldCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<HardmodeChartEntry>());
        services.AddSingleton(reader.Object);
        services.TryAddUiSettings();
        services.TryAddCurrentUser();
        services.AddScoped<DifficultyGlow>();
        return services;
    }

    private static void TryAddUiSettings(this IServiceCollection services)
    {
        if (services.Any(d => d.ServiceType == typeof(IUiSettingsAccessor))) return;
        services.AddSingleton(new Mock<IUiSettingsAccessor>().Object);
    }

    private static void TryAddCurrentUser(this IServiceCollection services)
    {
        if (services.Any(d => d.ServiceType == typeof(ICurrentUserAccessor))) return;
        services.AddSingleton(new Mock<ICurrentUserAccessor>().Object);
    }
}
