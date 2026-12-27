using System;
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

    [Fact]
    [Trait("Verifies", "PLACE-001")]
    public void EveryCountryTheSiteOffersIsAPlaceInOneBigRegionButThree()
    {
        var countries = Places.All.Where(place => place.IsCountry).ToArray();
        var regions = Places.All.Where(place => place.Kind == PlaceKind.BigRegion).Select(place => place.Name).ToArray();

        Assert.Equal(SiteCountries.All.Order(StringComparer.Ordinal), countries.Select(c => c.Name).Order(StringComparer.Ordinal));
        Assert.Equal(new[] { "Latin America", "Europe", "Middle East and Africa", "Asia", "Oceania" }, regions);
        Assert.Equal(new[] { "Canada", "United Nations", "United States of America" },
            countries.Where(c => c.BigRegion == null).Select(c => c.Name).Order(StringComparer.Ordinal));
        Assert.All(countries.Where(c => c.BigRegion != null), c => Assert.Contains(c.BigRegion, regions));
        Assert.Equal(Places.States.Select(state => state.Name),
            Places.All.Where(place => place.Kind == PlaceKind.State).Select(place => place.Name));
    }

    [Fact]
    public void EveryPlaceLiesOnTheMapAndTheEastIsRightOfTheWest()
    {
        Assert.All(Places.All, place => Assert.True(place is { X: >= 0 and <= 1, Y: >= 0 and <= 1 }, place.ToString()));
        Assert.True(Places.Named("Samoa")!.X > Places.Named("New Zealand")!.X);
        Assert.True(Places.Named("Finland")!.Y < Places.Named("Spain")!.Y);
        Assert.True(Places.Named("Maine")!.X > Places.Named("Hawaii")!.X);
    }

    [Theory]
    [InlineData("Europe", true, "Europe")]
    [InlineData("Europe (Region)", true, "Europe")]
    [InlineData("oregon", true, "Oregon")]
    [InlineData("Peru", true, "Peru")]
    [InlineData("World", true, null)]
    [InlineData("Republic of South Africa", true, null)]
    [InlineData("Europe", false, null)]
    [InlineData("Peru", false, null)]
    [Trait("Verifies", "PLACE-001")]
    public void OnlyWhatTheSiteKeepsIsAPlaceWhateverItsName(string community, bool isRegional, string? place)
    {
        Assert.Equal(place, Places.Of(community, isRegional)?.Name);
    }

    [Theory]
    [InlineData("United States of America", "OR", new[] { "United States of America", "Oregon" })]
    [InlineData("United States of America", null, new[] { "United States of America" })]
    [InlineData("Peru", null, new[] { "Peru", "Latin America" })]
    [InlineData("Canada", null, new[] { "Canada" })]
    [InlineData(null, null, new string[0])]
    [Trait("Verifies", "PLACE-002")]
    public void APlayerLivesInTheirCountryItsBigRegionAndTheirState(string? country, string? state, string[] places)
    {
        var player = new UserBuilder().Build().LivingIn(country, state == null ? null : UsState.From(state));

        Assert.Equal(places, Places.LivedIn(country, player.State));
        Assert.Equal(places.Order(), Places.All.Where(player.LivesIn).Select(place => place.Name).Order());
        Assert.Null(Places.Named("Not set"));
    }

    [Fact]
    [Trait("Verifies", "PLACE-006")]
    public void AGuestIsCountedAsAGuestAndNotAmongThePlayersOfThePlace()
    {
        var members = new[]
        {
            new UserBuilder().WithCountry("Spain").Build(), new UserBuilder().WithCountry("Spain").Build(),
            new UserBuilder().WithCountry("France").Build(), new UserBuilder().Build()
        };

        Assert.Equal(2, members.Count(member => member.LivesIn(Places.Named("Spain")!)));
        Assert.Equal(3, members.Count(member => member.LivesIn(Places.Named("Europe")!)));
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
