using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ActivityEverywhereHandlerTests
{
    private readonly SomeActivity _some = new();

    private Task<ActivityEverywhereRecord> Asked(User? reader, MixEnum mix = MixEnum.Phoenix2)
    {
        _some.ReadBy(reader);
        return new ActivityEverywhereHandler(_some.Pictures(), _some.Communities.Object, _some.Finder(),
            _some.CurrentUser.Object, _some.Stats.Object).Handle(new GetActivityEverywhereQuery(mix), CancellationToken.None);
    }

    [Fact]
    public async Task WhatAReaderNeedsBesideThePictureIsReadWhileItsDrawn()
    {
        var sessions = new TaskCompletionSource<IReadOnlyList<PlayedSession>>();
        _some.Sessions.Setup(s => s.GetSessionsSince(It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>())).Returns(sessions.Task);

        var asked = Asked(_some.Player("PlayerOne"));

        _some.Stats.Verify(s => s.GetEveryonesStats(MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
        _some.Communities.Verify(c => c.GetEverybody(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        Assert.False(asked.IsCompleted);
        sessions.SetResult(Array.Empty<PlayedSession>());
        Assert.NotNull(await asked);
    }

    private async Task<CommunityActivityRecord> Told(string community, User? reader)
    {
        return (await Asked(reader)).Communities.Single(c => c.Name == community);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-005")]
    public async Task APrivatePlayerIsANumberAndNothingMoreToAVisitor()
    {
        var hidden = _some.Player("PlayerThree", "Peru", isPublic: false);
        _some.Place("Peru", hidden);
        _some.Played(hidden, _some.Now.AddDays(-1), passes: 7);

        var peru = await Told("Peru", null);

        Assert.Equal(1, peru.Counted.Players);
        Assert.Equal(1, peru.Counted.Activity.LastSevenDays[ActivityStat.Played].Sum);
        Assert.Equal(0, peru.Seen);
        Assert.Null(peru.LastPlayedAt);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-007")]
    public async Task WhenAPlaceLastPlayedIsSaidOfThoseTheReaderMaySee()
    {
        var (open, hidden) = (_some.Player("PlayerOne", "Peru"), _some.Player("PlayerThree", "Peru", isPublic: false));
        _some.Place("Peru", open, hidden);
        _some.Played(open, _some.Now.AddDays(-3));
        _some.Played(hidden, _some.Now.AddHours(-1));

        Assert.Equal(_some.Now.AddDays(-3), (await Told("Peru", null)).LastPlayedAt);
        Assert.Equal(_some.Now.AddHours(-1), (await Told("Peru", open)).LastPlayedAt);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-007")]
    public async Task WhereMembersLiveIsCountedOverThoseTheReaderMaySee()
    {
        var one = _some.Player("PlayerOne", "Peru");
        var hidden = _some.Player("PlayerTwo", "Chile", isPublic: false);
        var three = _some.Player("PlayerThree", state: "OR");
        _some.Community("Example Crew", one, hidden, three);

        var visitors = await Told("Example Crew", null);
        var members = await Told("Example Crew", one);

        Assert.Equal((3, 2), (visitors.Counted.Players, visitors.Seen));
        Assert.Equal(new Dictionary<string, int>
        {
            ["Peru"] = 1, [Places.LatinAmerica] = 1, [Places.UnitedStates] = 1, ["Oregon"] = 1
        }, visitors.SeenByPlace);
        Assert.Equal(3, members.Seen);
        Assert.Equal(1, members.SeenByPlace["Chile"]);
    }

    [Fact]
    public async Task APrivateCommunityIsThereForItsMembersOnly()
    {
        var (member, outsider) = (_some.Player("PlayerOne"), _some.Player("PlayerTwo"));
        _some.PrivateCommunity("Example Crew", member);

        Assert.Empty((await Asked(null)).Communities);
        Assert.Empty((await Asked(outsider)).Communities);
        Assert.Equal(CommunityRole.Member, Assert.Single((await Asked(member)).Communities).YourRole);
    }

    [Fact]
    public async Task UntilTheMapIsLiveNobodyHearsOfABigRegionOrAState()
    {
        _some.Map = FeatureState.SemiDark;
        var player = _some.Player("PlayerOne", state: "OR");
        _some.Place(SomeActivity.UnitedStates, player);
        _some.Place(Places.NameUntilLive("Oregon"), player);
        _some.Place(Places.NameUntilLive(Places.Europe));
        _some.Community("Example Crew", player);

        var answer = await Asked(player);

        Assert.Equal(new[] { SomeActivity.UnitedStates, "Example Crew" }, answer.Communities.Select(c => c.Name.ToString()));
        Assert.Equal(new[] { SomeActivity.UnitedStates }, answer.Communities[1].SeenByPlace.Keys);
        Assert.Null(answer.NotSet);
    }

    [Fact]
    public async Task ARegionTheSiteNoLongerOffersIsLeftOut()
    {
        _some.Place("Republic of South Africa", _some.Player("PlayerOne"));

        Assert.Empty((await Asked(null)).Communities);
    }

    [Fact]
    public async Task TheReaderHearsTheirOwnPlaceWhereTheyLiveAndWhereTheyAreAGuest()
    {
        var you = _some.Player("PlayerOne", "Peru");
        var (above, visiting) = (_some.Player("PlayerTwo", "Peru", isPublic: false), _some.Player("PlayerThree", "Chile"));
        _some.Place("Peru", you, above, visiting);
        _some.Place("Chile", visiting, you);
        _some.Rated(you, 16_000);
        _some.Rated(above, 17_000);
        _some.Rated(visiting, 18_000);

        var peru = await Told("Peru", you);
        var chile = await Told("Chile", you);

        Assert.Equal((new BoardPlaceRecord(2, 2), false, 1), (peru.YourPlace!, peru.YouAreAGuest, peru.GuestsSeen));
        Assert.Null(chile.YourPlace);
        Assert.True(chile.YouAreAGuest);
        Assert.Null((await Told("Peru", null)).YourPlace);
    }

    [Fact]
    public async Task AMixWithoutPumbilityHasNoPlacesToTell()
    {
        var you = _some.Player("PlayerOne");
        _some.Community("Example Crew", you);
        _some.Rated(you, 16_000);

        Assert.Null((await Asked(you, MixEnum.XX)).Communities.Single().YourPlace);
    }

    [Fact]
    public async Task ACommunityMadeSinceThePictureWasDrawnHasItsMembers()
    {
        var you = _some.Player("PlayerOne");
        await Asked(you);
        _some.Community("Example Crew", you);

        var made = await Told("Example Crew", you);

        Assert.Equal(1, made.Counted.Players);
        Assert.Equal(28, made.Counted.Activity.Days.Count);
        Assert.Equal(0, made.Counted.Activity.LastSevenDays[ActivityStat.Played].Sum);
    }
}
