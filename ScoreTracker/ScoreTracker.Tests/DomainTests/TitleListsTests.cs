using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class TitleListsTests
{
    [Fact]
    [Trait("Verifies", "TITLE-001")]
    public void PhoenixHasDifficultyTitlesToHunt()
    {
        Assert.True(TitleLists.HasDifficultyTitles(MixEnum.Phoenix));
    }

    [Fact]
    [Trait("Verifies", "TITLE-001")]
    public void Phoenix2HasNoneWhichIsWhatTriggersTheTitleHuntFallback()
    {
        Assert.False(TitleLists.HasDifficultyTitles(MixEnum.Phoenix2));
    }

    [Fact]
    public void LegacyMixesHaveNoTitleTaxonomyAtAll()
    {
        Assert.False(TitleLists.HasDifficultyTitles(MixEnum.XX));
    }
}
