using System;
using System.Linq;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class FeatureStateRuleTests
{
    private static readonly User Owner =
        new UserBuilder().WithId(Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713")).Build();

    private static readonly User Player = new UserBuilder().Build();

    [Theory]
    [InlineData(FeatureState.Dark, false, false, false)]
    [InlineData(FeatureState.SemiDark, true, false, false)]
    [InlineData(FeatureState.Live, true, true, true)]
    [Trait("Verifies", "TOGGLE-001")]
    public void EachStateIsOnForTheRightPeople(FeatureState state, bool owner, bool player, bool nobody)
    {
        Assert.Equal(owner, state.IsOnFor(Owner));
        Assert.Equal(player, state.IsOnFor(Player));
        Assert.Equal(nobody, state.IsOnFor(null));
    }

    [Fact]
    public void EveryToggleHasAName()
    {
        Assert.All(Enum.GetValues<FeatureToggle>(), t => Assert.False(string.IsNullOrWhiteSpace(t.Info().Title)));
    }
}
