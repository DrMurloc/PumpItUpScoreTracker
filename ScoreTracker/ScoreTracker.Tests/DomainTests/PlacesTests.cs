using System.Linq;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PlacesTests
{
    [Fact]
    [Trait("Verifies", "ACCOUNT-026")]
    public void TheListHoldsTheFiftyStatesAndTheDistrictOfColumbiaByName()
    {
        Assert.Equal(51, Places.States.Select(state => state.Code).Distinct().Count());
        Assert.All(Places.States, state => Assert.Equal(2, state.Code.Length));
        Assert.Equal(Places.States.Select(state => state.Name).Distinct().Order(System.StringComparer.Ordinal),
            Places.States.Select(state => state.Name));
        Assert.Equal("District of Columbia", UsState.From("DC").Name);
        Assert.Equal("Oregon", UsState.From("OR").Name);
    }

    [Theory]
    [InlineData("PR")]
    [InlineData("or")]
    [InlineData("")]
    public void ACodeThatIsNoStateIsRefused(string code)
    {
        Assert.Throws<InvalidStateException>(() => UsState.From(code));
    }

    [Theory]
    [InlineData("United States of America", "OR")]
    [InlineData("Canada", null)]
    [InlineData(null, null)]
    [Trait("Verifies", "ACCOUNT-026")]
    public void OnlyAPlayerFromTheUnitedStatesHasAState(string? country, string? state)
    {
        var moved = new UserBuilder().WithCountry("Brazil").Build().LivingIn(country, UsState.From("OR"));

        Assert.Equal((country, state), (moved.Country?.ToString(), moved.State?.Code));
    }
}
