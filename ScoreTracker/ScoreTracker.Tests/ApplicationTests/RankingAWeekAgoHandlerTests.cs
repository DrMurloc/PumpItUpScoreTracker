using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class RankingAWeekAgoHandlerTests
{
    private readonly SomeActivity _some = new();

    private Task<IReadOnlyDictionary<PumbilityPool, IReadOnlyList<RankedAWeekAgoRecord>>> Asked(User? reader,
        string community, bool withGuests = false, MixEnum mix = MixEnum.Phoenix2)
    {
        _some.ReadBy(reader);
        return new RankingAWeekAgoHandler(_some.Pictures(), _some.CurrentUser.Object, _some.Users.Object,
                _some.Stats.Object, _some.Mediator.Object)
            .Handle(new GetRankingAWeekAgoQuery(mix, community, withGuests), CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-008")]
    public async Task TheRiseOfTheLastSevenDaysIsTakenOffAFirstSessionsToo()
    {
        var (steady, riser, newcomer) = (_some.Player("PlayerOne"), _some.Player("PlayerTwo"), _some.Player("PlayerThree"));
        _some.Community("Example Crew", steady, riser, newcomer);
        _some.Rated(steady, 15_900, 15_000);
        _some.Rated(riser, 16_100, 14_000);
        _some.Rated(newcomer, 17_000, 16_000);
        _some.Played(riser, _some.Now.AddDays(-1), pumbility: 300, singles: 20);
        _some.Played(riser, _some.Now.AddDays(-6), pumbility: 100);
        _some.Played(riser, _some.Now.AddDays(-8), pumbility: 5_000);
        _some.Played(newcomer, _some.Now.AddDays(-2), pumbility: 17_000, singles: 16_000, first: true);

        var boards = await Asked(null, "Example Crew");

        Assert.Equal(new[] { (newcomer.Id, 1, 3, 17_000d), (riser.Id, 2, 2, 400d), (steady.Id, 3, 1, 0d) },
            boards[PumbilityPool.Total].Select(row => (row.UserId, row.Place, row.PlaceAWeekAgo, row.Rose)));
        Assert.Equal(20, boards[PumbilityPool.Singles].Single(row => row.UserId == riser.Id).Rose);
        Assert.Equal(3, boards.Count);
    }

    [Fact]
    public async Task ThoseTheReaderMayNotSeeTakeNoPlace()
    {
        var (open, hidden) = (_some.Player("PlayerOne", "Peru"), _some.Player("PlayerTwo", "Peru", isPublic: false));
        _some.Place("Peru", open, hidden);
        _some.Rated(open, 16_000);
        _some.Rated(hidden, 17_000);

        Assert.Equal((open.Id, 1), (await Asked(null, "Peru"))[PumbilityPool.Total].Select(row => (row.UserId, row.Place)).Single());
        Assert.Equal(new[] { hidden.Id, open.Id }, (await Asked(open, "Peru"))[PumbilityPool.Total].Select(row => row.UserId));
    }

    [Fact]
    public async Task GuestsAreRankedWhenAskedFor()
    {
        var (resident, guest) = (_some.Player("PlayerOne", "Peru"), _some.Player("PlayerTwo", "Chile"));
        _some.Place("Peru", resident, guest);
        _some.Rated(resident, 16_000);
        _some.Rated(guest, 17_000);

        Assert.Equal(new[] { resident.Id }, (await Asked(null, "Peru"))[PumbilityPool.Total].Select(row => row.UserId));
        Assert.Equal(new[] { guest.Id, resident.Id }, (await Asked(null, "Peru", true))[PumbilityPool.Total].Select(row => row.UserId));
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-008")]
    public async Task ANetScoreBoardHasNoPlaceAWeekAgo()
    {
        _some.Community("Example Crew", _some.Player("PlayerOne"));

        Assert.Empty(await Asked(null, "Example Crew", mix: MixEnum.XX));
    }
}
