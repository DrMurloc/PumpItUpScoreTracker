using System.Reflection;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

public sealed class PiuGameStubCoverageTests
{
    [Fact]
    public void TheFixtureStubsEveryPiuGameUrl()
    {
        var urls = typeof(PiuGameConfiguration).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.Name.EndsWith("Url", StringComparison.Ordinal))
            .Select(p => p.Name)
            .ToArray();

        var unstubbed = urls.Except(E2EAppFixture.StubbedPiuGameUrls, StringComparer.Ordinal).ToArray();

        Assert.NotEmpty(urls);
        Assert.True(unstubbed.Length == 0,
            "These PiuGame URLs keep their production default in the E2E suite, so a test can reach " +
            "the live site. Add each to E2EAppFixture.StubbedPiuGameUrls: " + string.Join(", ", unstubbed));
    }
}
