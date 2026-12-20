using System;
using Bunit;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ImportResultStripTests : ComponentTestBase
{
    private static readonly DateTimeOffset Started = new(2026, 8, 8, 2, 39, 0, TimeSpan.Zero);

    private static ImportAttemptRecord Attempt(ImportOutcome? outcome, TimeSpan? took = null,
        int? scoreCount = null)
    {
        return new ImportAttemptRecord(Guid.NewGuid(), MixEnum.Phoenix2, ImportKind.Standard, Started,
            took is null ? null : Started + took.Value, outcome, Guid.NewGuid(), scoreCount);
    }

    private IRenderedComponent<ImportResultStrip> Render(ImportAttemptRecord? attempt, bool canRetry = true)
    {
        return RenderComponent<ImportResultStrip>(p => p
            .Add(c => c.Attempt, attempt)
            .Add(c => c.CanRetry, canRetry));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-004")]
    public void ShowsNothingBeforeAPlayersFirstImport()
    {
        Assert.Empty(Render(null).FindAll("[data-testid=import-result-strip]"));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-004")]
    public void ASuccessfulImportPrintsItsScoreCount()
    {
        var strip = Render(Attempt(ImportOutcome.Completed, TimeSpan.FromMinutes(2), 37));

        Assert.Contains("37", strip.Find("[data-testid=import-result-summary]").TextContent);
    }

    [Fact]
    public void ASuccessfulImportWithNoCountDoesNotClaimZero()
    {
        var strip = Render(Attempt(ImportOutcome.Completed, TimeSpan.FromMinutes(2)));

        Assert.DoesNotContain("scores", strip.Find("[data-testid=import-result-summary]").TextContent,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-004")]
    public void APiuGameFailureNamesPiuGameAndOffersARetry()
    {
        var strip = Render(Attempt(ImportOutcome.PiuGameError, TimeSpan.FromMinutes(2)));

        Assert.Contains("PIUGame.com", strip.Find("[data-testid=import-result-summary]").TextContent);
        Assert.Single(strip.FindAll("[data-testid=import-result-retry]"));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-004")]
    public void ARejectedSignInSaysSoRatherThanBlamingAnOutage()
    {
        var refused = Render(Attempt(ImportOutcome.CredentialRejected, TimeSpan.FromSeconds(20)))
            .Find("[data-testid=import-result-summary]").TextContent;
        var outage = Render(Attempt(ImportOutcome.PiuGameError, TimeSpan.FromMinutes(2)))
            .Find("[data-testid=import-result-summary]").TextContent;

        Assert.NotEqual(outage, refused);
        Assert.Contains("sign-in", refused, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-004")]
    public void OurOwnFailureOwnsItRatherThanNamingPiuGame()
    {
        var strip = Render(Attempt(ImportOutcome.PiuScoresError, TimeSpan.FromSeconds(41)));

        var text = strip.Find("[data-testid=import-result-summary]").TextContent;
        Assert.Contains("PIU Scores", text);
        Assert.DoesNotContain("PIUGame.com", text);
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-004")]
    public void ARunThatNeverReportedBackIsItsOwnState()
    {
        var strip = Render(Attempt(null));

        var text = strip.Find("[data-testid=import-result-summary]").TextContent;
        Assert.Contains("never reported back", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("PIUGame.com", text);
        Assert.DoesNotContain("PIU Scores", text);
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-004")]
    public void TheRetryIsHiddenWhenThePageCannotImport()
    {
        var strip = Render(Attempt(ImportOutcome.PiuGameError, TimeSpan.FromMinutes(2)), canRetry: false);

        Assert.Empty(strip.FindAll("[data-testid=import-result-retry]"));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-004")]
    public void ASuccessDoesNotShout()
    {
        var strip = Render(Attempt(ImportOutcome.Completed, TimeSpan.FromMinutes(2), 5));

        Assert.Empty(strip.FindAll("[data-testid=import-result-retry]"));
    }
}
