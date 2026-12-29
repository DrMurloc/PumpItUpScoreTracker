using System.Globalization;
using Microsoft.AspNetCore.HttpOverrides;

namespace ScoreTracker.Web.Configuration;

public static class AnyServer
{
    public static void SpeaksEnglishByDefault()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");
    }

    public static IServiceCollection AddWhatIisDoesOnWindows(this IServiceCollection services)
    {
        return services
            .Configure<ForwardedHeadersOptions>(options => options.ForwardedHeaders = ForwardedHeaders.XForwardedProto)
            .AddResponseCompression(options => options.EnableForHttps = true);
    }
}
