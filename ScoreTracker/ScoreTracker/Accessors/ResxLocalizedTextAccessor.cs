using System.Globalization;
using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Web.Accessors;

public sealed class ResxLocalizedTextAccessor : ILocalizedTextAccessor
{
    private readonly IStringLocalizer _localizer;

    public ResxLocalizedTextAccessor(IStringLocalizerFactory factory)
    {
        _localizer = factory.Create(typeof(App));
    }

    public string Get(string? culture, string key)
    {
        return WithCulture(culture, () => _localizer[key].Value);
    }

    public string Get(string? culture, string key, params object[] args)
    {
        return WithCulture(culture, () => _localizer[key, args].Value);
    }

    private static string WithCulture(string? culture, Func<string> read)
    {
        var target = CultureInfo.GetCultureInfo(SupportedCultures.Normalize(culture));
        var originalUi = CultureInfo.CurrentUICulture;
        var originalFormat = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentUICulture = target;
            CultureInfo.CurrentCulture = target;
            return read();
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalUi;
            CultureInfo.CurrentCulture = originalFormat;
        }
    }
}
