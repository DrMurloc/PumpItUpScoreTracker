using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.CommunityTools;
using ScoreTracker.Web.Components.CommunityTools.Wires.Making;
using Xunit;

namespace ScoreTracker.Tests.Components.ToolPages;

public sealed class ToolRulesTests : ComponentTestBase
{
    private readonly CultureInfo _language = CultureInfo.CurrentUICulture;
    private readonly IStringLocalizer<App> _texts = new StringLocalizer<App>(new ResourceManagerStringLocalizerFactory(
        Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance));

    public ToolRulesTests()
    {
        Services.AddSingleton(_texts);
        CultureInfo.CurrentUICulture = new CultureInfo("en-US");
    }

    protected override void Dispose(bool disposing)
    {
        CultureInfo.CurrentUICulture = _language;
        base.Dispose(disposing);
    }

    private static string[] Texts(IRenderedFragment page, string part) =>
        page.FindAll(part).Select(found => string.Join(" ", found.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))).ToArray();

    [Fact]
    [Trait("Verifies", "CONSOLE-007")]
    public void TheRulesReadAsTodayLetterForLetter()
    {
        var today = RenderComponent<ToolRulesCard>();

        var rules = RenderComponent<ToolRules>();

        Assert.Equal(Texts(today, ".mud-typography-subtitle1"), Texts(rules, "h2"));
        Assert.Equal(Texts(today, ".ct-rules-preamble"), Texts(rules, ".note"));
        Assert.Equal(4, rules.FindAll(".mk-rules > li").Count);
        Assert.Equal(Texts(today, "li b"), Texts(rules, ".mk-rules b"));
        Assert.Equal(Texts(today, "li"), Texts(rules, ".mk-rules > li"));
        Assert.Equal(_texts["I have read these, and my tool follows them."].Value, _texts["Community Tools: I have read these, and my tool follows them."].Value);
        Assert.StartsWith("DrMurloc's Rules", Texts(rules, "h2")[0]);
    }
}
