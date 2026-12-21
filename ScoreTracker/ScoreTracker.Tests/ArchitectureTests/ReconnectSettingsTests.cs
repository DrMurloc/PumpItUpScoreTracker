using System;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     A dropped connection is retried by the site's own settings (PAGE-005). The framework's script starts every
///     page with settings of its own unless its tag says <c>autostart="false"</c>; then <c>js/reconnect.js</c>,
///     loaded after it, starts the page with ours. Take the attribute away and every page still works, so nothing
///     but a player on a bad connection would notice.
/// </summary>
public sealed class ReconnectSettingsTests
{
    private const string Page = "ScoreTracker/ScoreTracker/App.razor";
    private const string Script = "ScoreTracker/ScoreTracker/wwwroot/js/reconnect.js";

    [Fact]
    [Trait("Verifies", "PAGE-005")]
    public void TheSitesOwnScriptStartsEveryPage()
    {
        var page = SourceTree.ReadAllText(Page);
        var framework = page.IndexOf("<script src=\"_framework/blazor.web.js\" autostart=\"false\"></script>",
            StringComparison.Ordinal);
        var ours = page.IndexOf("js/reconnect.js", StringComparison.Ordinal);

        Assert.True(framework >= 0,
            $"{Page} must load _framework/blazor.web.js with autostart=\"false\", or the framework's own retry settings win.");
        Assert.True(ours > framework, $"{Page} must load js/reconnect.js after _framework/blazor.web.js, which it starts.");
    }

    [Fact]
    [Trait("Verifies", "PAGE-005")]
    public void ADroppedConnectionIsTriedTwelveTimesFourAtOnceThenEveryThreeSeconds()
    {
        var script = SourceTree.ReadAllText(Script);

        Assert.Contains("Blazor.start(", script);
        Assert.Contains("maxRetries: 12", script);
        Assert.Contains("attempt < 4 ? 0 : 3000", script);
    }
}
