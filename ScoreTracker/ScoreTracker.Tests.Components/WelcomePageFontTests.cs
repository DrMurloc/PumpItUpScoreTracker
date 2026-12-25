using ScoreTracker.Tests.ArchitectureTests;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class WelcomePageFontTests
{
    private const string Web = "ScoreTracker/ScoreTracker";

    [Fact]
    [Trait("Verifies", "THEME-001")]
    public void TheWelcomePageLoadsTheHeadingFaceTheWayEveryOtherPageDoes()
    {
        var faces = Faces("front-door.css");

        Assert.Equal(new[] { "500", "600", "700" }, faces.Select(face => face["font-weight"]));
        Assert.Equal(Faces("site.css"), faces);
        Assert.All(faces, face =>
        {
            Assert.Equal("swap", face["font-display"]);
            Assert.True(File.Exists(SourceTree.FullPath($"{Web}/wwwroot{Address(face)}")), Address(face));
        });
    }

    [Fact]
    public void TheFaceTheWelcomePageAsksForEarlyIsTheOneItsHeadingsUse()
    {
        var early = Assert.Single(SourceTree.ReadAllText($"{Web}/Pages/FrontDoor.cshtml").Split('\n'),
            line => line.Contains("rel=\"preload\"", StringComparison.Ordinal));
        var bold = Assert.Single(Faces("front-door.css"), face => face["font-weight"] == "700");

        Assert.Contains($"href=\"{Address(bold)}\"", early);
        Assert.Contains("crossorigin", early);
    }

    private static string Address(Dictionary<string, string> face)
    {
        return face["src"].Split('"')[1];
    }

    private static Dictionary<string, string>[] Faces(string stylesheet)
    {
        return SourceTree.ReadAllText($"{Web}/wwwroot/css/{stylesheet}").Replace('\'', '"').Split("@font-face").Skip(1)
            .Select(face => face[(face.IndexOf('{') + 1)..face.IndexOf('}')]
                .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split(':', 2, StringSplitOptions.TrimEntries))
                .ToDictionary(line => line[0], line => line[1])).ToArray();
    }
}
