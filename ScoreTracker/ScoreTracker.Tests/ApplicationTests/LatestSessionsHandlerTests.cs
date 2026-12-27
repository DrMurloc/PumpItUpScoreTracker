using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class LatestSessionsHandlerTests
{
    private const string Crew = "Example Crew";

    private static readonly SignificantWin ATitle = new(WinKind.BigTitle, TitleName: "[S] ADVANCED LV.7");
    private static readonly SignificantWin AGem = new(WinKind.BigTitle, TitleName: "[P.B] GOLD");
    private static readonly SignificantWin AFolder = new(WinKind.FolderComplete, Difficulty: "S21");

    private readonly SomeActivity _some = new();

    private Task<IReadOnlyList<LatestSessionRecord>> Asked(User? reader, string? community = Crew)
    {
        _some.ReadBy(reader);
        return new LatestSessionsHandler(_some.Pictures(), _some.Communities.Object, _some.Offered.Object, _some.Finder(),
                _some.CurrentUser.Object, _some.Users.Object, _some.Mediator.Object)
            .Handle(new GetLatestSessionsQuery(MixEnum.Phoenix2, community), CancellationToken.None);
    }

    private void Earned(User player, DateTimeOffset at, string[] offeredTo, params SignificantWin[] wins)
    {
        _some.Won(player, _some.Played(player, at, passes: 12, upscores: 5, titles: 1, pumbility: 41), at, offeredTo, wins);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-007")]
    [Trait("Verifies", "BIGWIN-009")]
    public async Task AVisitorSeesThatATitleWasEarnedAndNotWhich()
    {
        var five = _some.Player("PlayerFive");
        _some.Community(Crew, five);
        Earned(five, _some.Now.AddDays(-1), [Crew], ATitle);

        var session = Assert.Single(await Asked(null));

        Assert.Equal("PlayerFive", session.Player.Name.ToString());
        Assert.Equal((1d, 12d, 5), (session[ActivityStat.Titles], session[ActivityStat.Passes], session.Upscores));
        Assert.Empty(session.Wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-009")]
    public async Task APublicReaderReadsThePublicWinsOfACommunityTheyAreNotIn()
    {
        var (winner, reader) = (_some.Player("PlayerTwelve"), _some.Player("PlayerFourteen"));
        _some.Community(Crew, winner);
        Earned(winner, _some.Now.AddDays(-1), [Crew], ATitle);

        Assert.Equal(ATitle, Assert.Single(Assert.Single(await Asked(reader)).Wins));
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-007")]
    [Trait("Verifies", "BIGWIN-009")]
    public async Task APrivatePlayersSessionIsThereForFellowMembersOnly()
    {
        var hidden = _some.Player("PlayerFifteen", isPublic: false);
        var (member, outsider) = (_some.Player("PlayerThirteen"), _some.Player("PlayerFourteen"));
        _some.Community(Crew, hidden, member);
        Earned(hidden, _some.Now.AddDays(-1), [Crew], ATitle, AGem, AFolder);

        Assert.Empty(await Asked(null));
        Assert.Empty(await Asked(outsider));
        Assert.Equal(hidden.Id, Assert.Single(await Asked(member)).Player.UserId);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-007")]
    public async Task APrivatePlayersSessionSaysItsBigWinsAndNothingElse()
    {
        var hidden = _some.Player("PlayerFifteen", isPublic: false);
        var member = _some.Player("PlayerThirteen");
        _some.Community(Crew, hidden, member);
        Earned(hidden, _some.Now.AddDays(-1), [Crew], ATitle, AGem, AFolder);
        _some.Played(hidden, _some.Now.AddDays(-2), passes: 40, titles: 2);

        var session = Assert.Single(await Asked(member));

        Assert.Equal(3, session.Wins.Count);
        Assert.Equal(new double[] { 1, 2, 0, 0, 1, 1 }, session.Sums);
        Assert.Equal(0, session.Upscores);
        Assert.Equal(2, (await Asked(hidden)).Count);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-009")]
    public async Task APrivateReaderReadsOnlyWhatWasOfferedToACommunityTheyShare()
    {
        var reader = _some.Player("PlayerThirteen", isPublic: false);
        var (fellow, stranger) = (_some.Player("PlayerTwelve"), _some.Player("PlayerSixteen"));
        _some.Community(Crew, fellow, stranger);
        _some.Community("Sample Club", fellow, reader);
        Earned(fellow, _some.Now.AddDays(-1), [Crew, "Sample Club"], ATitle);
        Earned(fellow, _some.Now.AddDays(-2), [Crew], AFolder);
        Earned(stranger, _some.Now.AddDays(-3), [Crew], AGem);

        var sessions = await Asked(reader);

        Assert.Equal(new[] { 1, 0, 0 }, sessions.Select(session => session.Wins.Count));
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-007")]
    public async Task OnTheMapEachPlayerIsSeenWhereTheReaderMaySeeThem()
    {
        var reader = _some.Player("PlayerOne", "Peru");
        var open = _some.Player("PlayerTwo", "Spain");
        var fellow = _some.Player("PlayerThree", "Peru", isPublic: false);
        var stranger = _some.Player("PlayerFour", "Spain", isPublic: false);
        var nowhere = _some.Player("PlayerFive");
        _some.Place("Peru", reader, fellow, open);
        _some.Place("Spain", open, stranger);
        _some.Community("World", reader, open, nowhere);
        _some.PrivateCommunity("Sample Club", open);
        foreach (var player in new[] { reader, open, fellow, stranger, nowhere })
            Earned(player, _some.Now.AddDays(-1), ["Peru", "Spain"], ATitle);

        var seen = (await Asked(reader, null)).ToDictionary(session => session.Player.Name.ToString(),
            session => session.Player.In.Select(name => name.ToString()).Order().ToArray());

        Assert.Equal(new[] { "PlayerOne", "PlayerThree", "PlayerTwo" }, seen.Keys.Order());
        Assert.Equal(new[] { "Peru", "World" }, seen["PlayerOne"]);
        Assert.Equal(new[] { "Spain", "World" }, seen["PlayerTwo"]);
        Assert.Equal(new[] { "Peru" }, seen["PlayerThree"]);
    }

    [Fact]
    public async Task AGuestOfAPlaceIsInItsAnswerAndNotAtHomeThere()
    {
        var (resident, guest) = (_some.Player("PlayerOne", "Peru"), _some.Player("PlayerTwo", "Chile"));
        _some.Place("Peru", resident, guest);
        _some.Played(resident, _some.Now.AddDays(-1));
        _some.Played(guest, _some.Now.AddDays(-2));

        var sessions = await Asked(null, "Peru");

        Assert.Equal(new Name[] { "Peru" }, sessions[0].Player.In);
        Assert.Empty(sessions[1].Player.In);
    }

    [Fact]
    public async Task TheLatestComesFirstAndTwentyEightDaysAreListed()
    {
        var player = _some.Player("PlayerOne");
        _some.Community(Crew, player);
        _some.Played(player, _some.Now.AddDays(-27));
        _some.Played(player, _some.Now.AddDays(-28));
        _some.Played(player, _some.Now.AddDays(-2), passes: 900, first: true);

        var sessions = await Asked(null);

        Assert.Equal(new[] { new DateOnly(2026, 12, 20), new DateOnly(2026, 11, 25) }, sessions.Select(session => session.Day));
        Assert.True(sessions[0].IsFirst);
        Assert.Equal(0, sessions[0][ActivityStat.Passes]);
    }

    [Fact]
    public async Task ACommunityTheReaderMayNotReadIsNotFound()
    {
        _some.Map = FeatureState.SemiDark;
        var member = _some.Player("PlayerOne", state: "OR");
        _some.Place(Places.NameUntilLive("Oregon"), member);

        await Assert.ThrowsAsync<CommunityNotFoundException>(() => Asked(member, Places.NameUntilLive("Oregon")));
        await Assert.ThrowsAsync<CommunityNotFoundException>(() => Asked(member, "Nobody Made This"));
    }
}
