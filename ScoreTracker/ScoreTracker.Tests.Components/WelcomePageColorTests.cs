using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.ArchitectureTests;
using ScoreTracker.Web.Services.Theming;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class WelcomePageColorTests
{
    private const string Web = "ScoreTracker/ScoreTracker";

    private static readonly Regex Asked = new(@"var\(\s*(--[\w-]+)\s*[,)]", RegexOptions.None, TimeSpan.FromSeconds(5));
    private static readonly Regex Written = new(@"(--[\w-]+)\s*:", RegexOptions.None, TimeSpan.FromSeconds(5));

    [Fact]
    public void EveryVariableTheWelcomePageAsksForIsWritten()
    {
        var stylesheet = SourceTree.ReadAllText($"{Web}/wwwroot/css/front-door.css");
        var asked = Names(Asked, SourceTree.ReadAllText($"{Web}/Pages/FrontDoor.cshtml") + stylesheet);
        var written = Names(Written, MixThemes.CssVariablesFor(MixEnum.Phoenix2) + stylesheet);

        Assert.Contains("--diff-easy", asked);
        Assert.Empty(asked.Except(written));
    }

    private static string[] Names(Regex pattern, string text)
    {
        return pattern.Matches(text).Select(match => match.Groups[1].Value).Distinct().ToArray();
    }
}
