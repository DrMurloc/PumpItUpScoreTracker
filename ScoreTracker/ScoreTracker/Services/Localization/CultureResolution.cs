using Microsoft.AspNetCore.Localization;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Web.Services.Localization;

public static class CultureResolution
{
    public static RequestLocalizationOptions BuildOptions()
    {
        var localization = new RequestLocalizationOptions()
            .AddSupportedCultures(SupportedCultures.Codes())
            .AddSupportedUICultures(SupportedCultures.Codes())
            .SetDefaultCulture(SupportedCultures.Default);

        localization.RequestCultureProviders.Insert(1, new UserSettingRequestCultureProvider());

        localization.RequestCultureProviders.Add(new CustomRequestCultureProvider(context =>
        {
            foreach (var language in context.Request.GetTypedHeaders().AcceptLanguage
                         .OrderByDescending(l => l.Quality ?? 1d))
            {
                var resolved = SupportedCultures.ResolveClosest(language.Value.Value);
                if (resolved != null)
                    return Task.FromResult<ProviderCultureResult?>(new ProviderCultureResult(resolved));
            }

            return Task.FromResult<ProviderCultureResult?>(null);
        }));

        return localization;
    }
}
