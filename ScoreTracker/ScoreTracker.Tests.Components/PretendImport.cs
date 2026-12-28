using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Tests.Components;

internal static class PretendImport
{
    public static void AddTheImport(this IServiceCollection services, IImportCredentialClientStore device)
    {
        services.AddSingleton(device);
        services.AddSingleton(Mock.Of<ILogger<ScoreImport>>());
        services.AddSingleton(Options.Create(new PiuGameConfiguration()));
        services.AddScoped<BrokenScorePreference>();
        services.AddTransient<ScoreImport>();
    }
}
