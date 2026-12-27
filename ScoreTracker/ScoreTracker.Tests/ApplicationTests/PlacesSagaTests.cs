using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Moq;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PlacesSagaTests
{
    private readonly Mock<ICommunityRepository> _communities = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Guid _player = Guid.NewGuid();

    private Task Saved(FeatureState map, bool isPublic = true, string? country = null, string? state = null,
        string? countryBefore = null, string? stateBefore = null)
    {
        return Consume(map, new UserUpdatedEvent(_player, country, isPublic, state, countryBefore, stateBefore));
    }

    private Task Consume<T>(FeatureState map, T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.SetupGet(c => c.Message).Returns(message);
        var finder = ACommunityMap.FinderOver(_communities, new Mock<ICurrentUserAccessor>(), map);
        return ((IConsumer<T>)(object)new PlacesSaga(_communities.Object, finder, _mediator.Object)).Consume(context.Object);
    }

    private void Exists(string name, bool isRegional = true)
    {
        _communities.Setup(c => c.GetCommunityByName(name, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Community(name, Guid.Empty, CommunityPrivacyType.Public, isRegional));
        _communities.Setup(c => c.GetCommunityId(name, It.IsAny<CancellationToken>())).ReturnsAsync(Guid.NewGuid());
        if (Places.Of(name, isRegional) is { } place)
            _communities.Setup(c => c.FindPlace(place.Name, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Name.From(name));
    }

    private string[] Joined()
    {
        return Sent().OfType<JoinCommunityCommand>().Where(j => j.UserId == _player && j.InviteCode == null)
            .Select(j => j.CommunityName.ToString()).ToArray();
    }

    private string[] Left()
    {
        return Sent().OfType<LeaveCommunityCommand>().Where(l => l.UserId == _player)
            .Select(l => l.CommunityName.ToString()).ToArray();
    }

    private object[] Sent()
    {
        return _mediator.Invocations.Select(i => i.Arguments[0]).ToArray();
    }

    private string[] Made()
    {
        return _communities.Invocations.Where(i => i.Method.Name == nameof(ICommunityRepository.SaveCommunity))
            .Select(i => (Community)i.Arguments[0])
            .Where(c => c.IsRegional && c.OwnerId == Guid.Empty && c.PrivacyType == CommunityPrivacyType.Public)
            .Select(c => c.Name.ToString()).ToArray();
    }

    [Fact]
    [Trait("Verifies", "CMTY-012")]
    [Trait("Verifies", "CMTY-013")]
    public async Task APublicPlayerIsInWorldAndInTheirCountry()
    {
        await Saved(FeatureState.SemiDark, country: "USA");

        Assert.Equal(new[] { "World", "USA" }, Joined());
        Assert.Empty(Left());
    }

    [Fact]
    [Trait("Verifies", "CMTY-012")]
    public async Task GoingPrivateLeavesWorld()
    {
        Exists("World", false);

        await Saved(FeatureState.SemiDark, false);

        Assert.Equal(new[] { "World" }, Left());
        Assert.Empty(Joined());
    }

    [Fact]
    [Trait("Verifies", "CMTY-012")]
    public async Task WithNoWorldThereIsNothingToLeave()
    {
        await Saved(FeatureState.SemiDark, false);

        Assert.Empty(Left());
    }

    [Fact]
    [Trait("Verifies", "CMTY-014")]
    public async Task WorldAndACountryMakeThemselvesWithTheFirstPlayer()
    {
        await Saved(FeatureState.SemiDark, country: "Canada");

        Assert.Equal(new[] { "World", "Canada" }, Made());
        Assert.Equal(new[] { "World", "Canada" }, Joined());
    }

    [Fact]
    [Trait("Verifies", "CMTY-014")]
    public async Task WhatExistsIsNotMadeAgain()
    {
        Exists("World", false);
        Exists("Peru");
        Exists("Latin America (Region)");

        await Saved(FeatureState.SemiDark, country: "Peru");

        Assert.Empty(Made());
        Assert.Equal(new[] { "World", "Peru", "Latin America (Region)" }, Joined());
    }

    [Theory]
    [InlineData("Peru", null, new[] { "Peru", "Latin America (Region)" })]
    [InlineData("United States of America", "OR", new[] { "United States of America", "Oregon (Region)" })]
    [InlineData("United States of America", null, new[] { "United States of America" })]
    [InlineData("Canada", null, new[] { "Canada" })]
    [InlineData("United Nations", null, new[] { "United Nations" })]
    [Trait("Verifies", "PLACE-003")]
    [Trait("Verifies", "CMTY-013")]
    public async Task APrivatePlayerIsPutIntoEveryPlaceTheyLiveInAndNotIntoWorld(string country, string? state,
        string[] places)
    {
        await Saved(FeatureState.SemiDark, false, country, state);

        Assert.Equal(places, Joined());
    }

    [Fact]
    public async Task OnceItIsLiveAStateIsMadeUnderItsOwnName()
    {
        await Saved(FeatureState.Live, false, Places.UnitedStates, "OH");

        Assert.Equal(new[] { Places.UnitedStates, "Ohio" }, Made());
        Assert.Equal(new[] { Places.UnitedStates, "Ohio" }, Joined());
    }

    [Fact]
    public async Task APlayersCommunityWithAPlacesNameIsNeverFilledByTheSite()
    {
        Exists("Europe", false);
        Exists("Europe (Region)", false);

        await Saved(FeatureState.Live, false, "Spain");

        Assert.Equal(new[] { "Spain" }, Joined());
    }

    [Theory]
    [InlineData("Peru", null, "Chile", null, new[] { "Peru" })]
    [InlineData("Peru", null, "Spain", null, new[] { "Peru", "Latin America" })]
    [InlineData("Peru", null, null, null, new[] { "Peru", "Latin America" })]
    [InlineData("Canada", null, "Spain", null, new[] { "Canada" })]
    [InlineData("United States of America", "OR", "United States of America", "WA", new[] { "Oregon" })]
    [InlineData("United States of America", "OR", "United States of America", null, new[] { "Oregon" })]
    [InlineData("United States of America", "OR", "Canada", null, new[] { "United States of America", "Oregon" })]
    [InlineData("Peru", null, "Peru", null, new string[0])]
    [InlineData(null, null, "Peru", null, new string[0])]
    [Trait("Verifies", "PLACE-004")]
    public async Task MovingTakesAPlayerOutOfWhereTheyLivedAndOutOfNothingElse(string? countryBefore,
        string? stateBefore, string? country, string? state, string[] left)
    {
        foreach (var place in Places.All) Exists(place.Name);

        await Saved(FeatureState.Live, true, country, state, countryBefore, stateBefore);

        Assert.Equal(left, Left());
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public async Task UntilItIsLiveNobodyIsTakenOutOfAnything(FeatureState map)
    {
        foreach (var place in Places.All) Exists(place.Name);

        await Saved(map, true, "Spain", null, "Peru");

        Assert.Empty(Left());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "PLACE-004")]
    public async Task AnEventThatNamesNoEarlierPlaceTakesNobodyOutOfAPlace(bool isPublic)
    {
        foreach (var place in Places.All) Exists(place.Name);

        await Saved(FeatureState.Live, isPublic, "Peru");

        Assert.Empty(Left());
    }

    [Fact]
    [Trait("Verifies", "PLACE-004")]
    public async Task APlayersCommunityNamedLikeAnOldCountryIsNotLeft()
    {
        Exists("South Africa", false);

        await Saved(FeatureState.Live, true, "Peru", null, "South Africa");

        Assert.Empty(Left());
    }

    [Theory]
    [InlineData(FeatureToggle.CommunityMap, FeatureState.Live, new[] { "FillBigRegions", "GivePlacesTheirNames" })]
    [InlineData(FeatureToggle.CommunityMap, FeatureState.SemiDark, new[] { "FillBigRegions" })]
    [InlineData(FeatureToggle.CommunityMap, FeatureState.Dark, new[] { "FillBigRegions" })]
    [InlineData(FeatureToggle.Seasons, FeatureState.Live, new string[0])]
    public async Task EverySettingOfTheMapFillsTheBigRegionsAndLiveThenGivesThePlacesTheirNames(FeatureToggle toggle,
        FeatureState map, string[] done)
    {
        await Consume(map, new FeatureStateSetEvent(toggle));

        Assert.Equal(done, _communities.Invocations.Select(i => i.Method.Name));
    }
}
