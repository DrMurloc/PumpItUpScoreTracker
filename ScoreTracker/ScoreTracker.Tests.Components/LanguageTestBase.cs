using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ScoreTracker.Web;

namespace ScoreTracker.Tests.Components;

public abstract class LanguageTestBase : ComponentTestBase
{
    private readonly CultureInfo _language = CultureInfo.CurrentUICulture;
    private readonly CultureInfo _numbers = CultureInfo.CurrentCulture;

    protected LanguageTestBase()
    {
        Services.AddSingleton<IStringLocalizer<App>>(new StringLocalizer<App>(new ResourceManagerStringLocalizerFactory(
            Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance)));
        In("en-US");
    }

    protected static void In(string language)
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(language);
    }

    protected override void Dispose(bool disposing)
    {
        CultureInfo.CurrentUICulture = _language;
        CultureInfo.CurrentCulture = _numbers;
        base.Dispose(disposing);
    }
}
