using System.Net;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class OldAddressTests(E2EAppFixture fixture)
{
    private const string Id = "7f3d9a52-6c1e-4b08-9d24-5a1c8e60b7f3";

    [Theory]
    [Trait("Verifies", "CHARTS-003")]
    [Trait("Verifies", "INSIGHT-010")]
    [Trait("Verifies", "MOM-025")]
    [Trait("Verifies", "PMBCALC-005")]
    [Trait("Verifies", "QUAL-023")]
    [Trait("Verifies", "TIERS-002")]
    [InlineData("/Chart", "/Charts")]
    [InlineData("/Record", "/Charts")]
    [InlineData("/RatingCalculator", "/PumbilityCalculator")]
    [InlineData("/TierLists?Difficulty=20&ChartType=Double", "/TierLists/Double/20")]
    [InlineData("/ChartSkills", "/TierLists/Double/18")]
    [InlineData("/TierLists/Old", "/TierLists/Double/18")]
    [InlineData($"/Tournament/{Id}/Qualifiers/Submit", $"/Tournament/{Id}/Qualifiers")]
    [InlineData($"/Tournament/{Id}/Admin", $"/Tournament/{Id}/Qualifiers/Admin")]
    [InlineData($"/Developers/{Id}/Console", $"/Developers/{Id}/insights")]
    [InlineData("/Tournaments/MarchOfMurlocs", "/MarchOfMurlocs")]
    [InlineData($"/Tournament/Stamina/{Id}", $"/Tournament/{Id}/Qualifiers")]
    public async Task ItLeadsToTheNewOneForGood(string old, string now)
    {
        using var visitor = fixture.NewVisitor();

        using var answer = await visitor.GetAsync(old);

        Assert.Equal((HttpStatusCode.MovedPermanently, now), (answer.StatusCode, answer.Headers.Location?.OriginalString));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-003")]
    public async Task TheStepArtistsPageLeadsToTheChartListForNow()
    {
        using var visitor = fixture.NewVisitor();

        using var answer = await visitor.GetAsync("/stepartists?Page=2");

        Assert.Equal((HttpStatusCode.Redirect, "/Charts"), (answer.StatusCode, answer.Headers.Location?.OriginalString));
    }
}
