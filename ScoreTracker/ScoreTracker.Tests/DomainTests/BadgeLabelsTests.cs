using System.Linq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class BadgeLabelsTests
{
    [Theory]
    [InlineData("staggered_bracket", "Staggered Brackets")]
    [InlineData("twist_over90", "Over-90 Twists")]
    [InlineData("anchor_run", "Anchor Runs")]
    [InlineData("5-stair", "5-Stairs")]
    [InlineData("yog_walk", "Yog Walks")]
    [InlineData("mid6_doubles", "Mid-6 Doubles")]
    [InlineData("co-op_pad_transition", "Co-op Pad Transitions")]
    [Trait("Verifies", "SKILLS-022")]
    public void KnownBadgesRenderTheirCuratedDisplayNames(string key, string expected)
    {
        Assert.Equal(expected, BadgeLabels.DisplayName(key));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-022")]
    public void UnknownBadgesFallBackToTitleCaseSoNewVocabularyStaysReadable()
    {
        Assert.Equal("Quad Anchor Stomp", BadgeLabels.DisplayName("quad_anchor_stomp"));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-022")]
    public void AnUnknownBadgesHyphenSurvivesTheHumanizing()
    {
        Assert.Equal("Cross-pad Shuffle", BadgeLabels.DisplayName("cross-pad_shuffle"));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-023")]
    public void EveryNamedBadgeBelongsToExactlyOneFamily()
    {
        var orphans = BadgeLabels.KnownBadges
            .Where(b => BadgeLabels.CategoryFor(b) == null)
            .ToArray();

        Assert.Empty(orphans);
    }

    [Theory]
    [InlineData("jack", BadgeCategory.Tech)]
    [InlineData("jump", BadgeCategory.Tech)]
    [InlineData("side3_singles", BadgeCategory.Twists)]
    [InlineData("10-stair", BadgeCategory.DoublesTech)]
    [InlineData("5-stair", BadgeCategory.Tech)]
    [InlineData("drill", BadgeCategory.StaminaAndRuns)]
    [InlineData("bracket_twist", BadgeCategory.Brackets)]
    [Trait("Verifies", "SKILLS-023")]
    public void TheOwnerSpecifiedFamiliesAreWhatTheySaidTheyAre(string badge, BadgeCategory expected)
    {
        Assert.Equal(expected, BadgeLabels.CategoryFor(badge));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-022")]
    public void TheBadgesTheRollupThrewAwayHaveNamesToo()
    {
        Assert.Equal("Doublesteps", BadgeLabels.DisplayName("doublestep"));
        Assert.Equal("Side-3 Singles", BadgeLabels.DisplayName("side3_singles"));
    }
}
