using Bunit;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ShellBottomNavTests : ComponentTestBase
{
    private static ShellViewModel Visitor(MixEnum mix)
    {
        return new ShellViewModel(
            IsLoggedIn: false,
            UserId: null,
            DisplayName: null,
            AvatarUrl: "https://piu.test/avatar.png",
            CurrentMix: mix,
            ThemeMix: mix,
            HasRecap: false,
            HighlightedEvents: Array.Empty<TournamentRecord>(),
            ActivePath: "/",
            ReturnUrl: "/");
    }

    [Theory]
    [InlineData(MixEnum.Rise, new[] { "Tiers", "Weekly", "Login", "Search", "More" })]
    [InlineData(MixEnum.RiseArcade, new[] { "Tiers", "Weekly", "Login", "Search", "More" })]
    [InlineData(MixEnum.XX, new[] { "Tiers", "Login", "Search", "More" })]
    [Trait("Verifies", "NAV-011")]
    public void AVisitorsUprightBottomNavHoldsWeeklyOnlyOnAMixThatRunsABoard(MixEnum mix, string[] slots)
    {
        var nav = RenderComponent<ShellBottomNav>(p => p.Add(c => c.Model, Visitor(mix)));

        Assert.Equal(slots, nav.FindAll(".bn:not(.bn-wide) span").Select(s => s.TextContent.Trim()).ToArray());
    }
}
