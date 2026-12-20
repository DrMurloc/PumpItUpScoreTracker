using System;
using System.IO;
using System.Linq;
using ScoreTracker.CommunityTools.Infrastructure;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PiuTrackerSessionShapeTests
{
    [Fact]
    public void TheWellKnownIdMatchesTheOneTheMigrationSeeds()
    {
        var migration = File.ReadAllText(FindMigration());

        Assert.Contains(PiuTrackerSessionShape.ToolId.ToString().ToUpperInvariant(), migration,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("TUSA #1234", "https://piutracker.app:3002/api/sync/TUSA/1234")]
    [InlineData("TUSA#1234", "https://piutracker.app:3002/api/sync/TUSA/1234")]
    [InlineData("DR MURLOC #7", "https://piutracker.app:3002/api/sync/DR%20MURLOC/7")]
    [Trait("Verifies", "PGSESS-007")]
    public void TheEndpointIsTheGameTagSplitIntoPathSegments(string gameTag, string expected)
    {
        var url = PiuTrackerSessionShape.Endpoint(new Uri("https://piutracker.app:3002/api/sync"), gameTag);

        Assert.Equal(expected, url.AbsoluteUri);
    }

    [Fact]
    [Trait("Verifies", "PGSESS-007")]
    public void ATagWithoutADiscriminatorStillProducesAUrl()
    {
        var url = PiuTrackerSessionShape.Endpoint(new Uri("https://piutracker.app:3002/api/sync"), "TUSA");

        Assert.Equal("https://piutracker.app:3002/api/sync/TUSA/", url.AbsoluteUri);
    }

    [Fact]
    [Trait("Verifies", "PGSESS-007")]
    public void TheBodyIsTheSessionAndNothingElse()
    {
        Assert.Equal("{\"sid\":\"abc123\"}", PiuTrackerSessionShape.Body("abc123"));
    }

    [Fact]
    [Trait("Verifies", "PGSESS-007")]
    public void EveryOtherToolGetsTheGenericEnvelope()
    {
        Assert.False(PiuTrackerSessionShape.Applies(Guid.NewGuid()));
        Assert.True(PiuTrackerSessionShape.Applies(PiuTrackerSessionShape.ToolId));
    }

    private static string FindMigration()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "ScoreTracker.Data")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        var match = Directory
            .GetFiles(Path.Combine(directory!.FullName, "ScoreTracker.Data", "Migrations"),
                "*_SeedPiuTrackerTool.cs")
            .SingleOrDefault();

        Assert.True(match is not null, "The SeedPiuTrackerTool migration is gone — the tool is not seeded.");
        return match!;
    }
}
