using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class AccountPlacementTests : IAsyncLifetime
{
    private const int NamesOnABoard = 100;

    private static readonly DateTimeOffset September = new(2026, 9, 6, 16, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset YearStarts = new(2026, 1, 1, 5, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset YearEnds = YearStarts.AddYears(1);
    private static readonly Guid Account = Guid.NewGuid();
    private static readonly Guid Skybound = Guid.NewGuid();
    private static readonly Guid Slam = Guid.NewGuid();

    private readonly SqlServerFixture _fixture;
    private readonly EFOfficialSnapshotRepository _snapshots;
    private readonly IOfficialPlacementReader _boards;
    private int[] _crowd = Array.Empty<int>();
    private int _tag;

    public AccountPlacementTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _snapshots = new EFOfficialSnapshotRepository(fixture.DbContextFactory,
            new MemoryCache(new MemoryCacheOptions()));
        _boards = new OfficialPlacementReader(Mock.Of<IMediator>(), null!, _snapshots);
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();
        var tags = await _snapshots.EnsurePlayers(MixEnum.Phoenix2, Enumerable.Range(0, 150)
            .Select(i => ($"CROWD#{i}", (Uri?)null)).Append(("OURS#1", null)).ToArray(), September, CancellationToken.None);
        _crowd = tags.Where(t => t.Username != "OURS#1").Select(t => t.Id).ToArray();
        _tag = tags.Single(t => t.Username == "OURS#1").Id;
        await new EFOfficialPlayerIdentityRepository(_fixture.DbContextFactory).LinkPlayer(MixEnum.Phoenix2, "OURS#1",
            Account, September, CancellationToken.None);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task AWeek(DateTimeOffset at, bool isFinished, params (Guid Chart, int Place, int Names, int InFirst)[] boards)
    {
        await AWeek(at, isFinished, false, LeaderboardTypes.Chart, boards);
    }

    private async Task AWeek(DateTimeOffset at, bool isFinished, bool isSupplemented, string type,
        params (Guid Chart, int Place, int Names, int InFirst)[] boards)
    {
        var week = await _snapshots.CreateRun(MixEnum.Phoenix2, false, at, CancellationToken.None);
        foreach (var (chart, place, names, inFirst) in boards)
        {
            var board = await _snapshots.EnsureBoard(MixEnum.Phoenix2, type, $"{type} {chart}", chart, "Single", 18,
                CancellationToken.None);
            var others = _crowd.Take(names - 1).Select((tag, i) => new PlacementRow(board.Id, tag,
                i < (place == 1 ? inFirst - 1 : inFirst) ? 1 : 200 + i, 900_000));
            await _snapshots.WritePlacements(week,
                others.Append(new PlacementRow(board.Id, _tag, place, 990_000, isSupplemented)).ToArray(),
                CancellationToken.None);
        }

        if (isFinished) await _snapshots.Seal(week, at.AddMinutes(41), CancellationToken.None);
    }

    private Task<IReadOnlyList<AccountPlacement>> Read(Guid? userId = null)
    {
        return _boards.GetAccountPlacements(MixEnum.Phoenix2, YearStarts, YearEnds, NamesOnABoard, userId ?? Account,
            CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "DECK-011")]
    public async Task EachBoardGivesItsBestPlaceAsItWasInTheLastWeekThePlayerHeldIt()
    {
        await AWeek(September, true, (Skybound, 1, 110, 24), (Slam, 40, 120, 1));
        await AWeek(September.AddDays(7), true, (Skybound, 1, 130, 3), (Slam, 12, 140, 2));
        await AWeek(September.AddDays(14), true, (Skybound, 7, 150, 5));

        var placements = await Read();

        Assert.Equal([(Skybound, 1, 130, 3), (Slam, 12, 140, 2)],
            placements.OrderBy(p => p.Place).Select(p => (p.ChartId, p.Place, p.Names, p.NamesInFirst)));
        Assert.Equal([September.AddMinutes(41), September.AddDays(7).AddMinutes(41)], placements.Single(p => p.ChartId == Skybound).WeeksInFirst);
        Assert.Empty(placements.Single(p => p.ChartId == Slam).WeeksInFirst);
        Assert.Empty(await Read(Guid.NewGuid()));
    }

    [Fact]
    [Trait("Verifies", "DECK-011")]
    public async Task OnlyFinishedWeeksOfTheTimeOnBoardsOfAHundredNamesCount()
    {
        await AWeek(YearStarts.AddDays(-7), true, (Skybound, 1, 120, 1));
        await AWeek(September, true, (Skybound, 1, 99, 1), (Slam, 30, 100, 1));
        await AWeek(September.AddDays(7), false, (Slam, 1, 120, 1));
        await AWeek(YearEnds.AddDays(2), true, (Slam, 2, 120, 1));

        var only = Assert.Single(await Read());
        Assert.Equal((Slam, 30, 100, 1), (only.ChartId, only.Place, only.Names, only.NamesInFirst));
    }

    [Fact]
    [Trait("Verifies", "DECK-011")]
    [Trait("Verifies", "SUPPL-011")]
    public async Task ARowPiuScoresAddedAndARatingBoardAreNoPlaceInTheWorld()
    {
        await AWeek(September, true, true, LeaderboardTypes.Chart, (Skybound, 1, 120, 1));
        await AWeek(September.AddDays(7), true, false, LeaderboardTypes.Rating, (Slam, 1, 120, 1));

        Assert.Empty(await Read());
    }

    private async Task<string[]> ReadWhoIsInFirst(Guid chart, DateTimeOffset? until = null, Guid? userId = null)
    {
        return (await _boards.GetNamesInFirstWith(MixEnum.Phoenix2, chart, YearStarts, until ?? YearEnds, NamesOnABoard, userId ?? Account,
            CancellationToken.None)).Select(name => name.Tag).Order(StringComparer.Ordinal).ToArray();
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    [Trait("Verifies", "SUPPL-011")]
    public async Task WhoSharesAFirstPlaceIsReadFromTheLastFinishedWeekThePlayerHeldIt()
    {
        await AWeek(YearStarts.AddDays(-7), true, (Skybound, 1, 120, 9));
        await AWeek(September, true, (Skybound, 1, 110, 24), (Slam, 1, 120, 1));
        await AWeek(September.AddDays(7), true, (Skybound, 1, 130, 3));
        await AWeek(September.AddDays(14), true, (Skybound, 7, 150, 5), (Slam, 3, 120, 4));
        await AWeek(September.AddDays(21), true, (Skybound, 1, 99, 2));
        await AWeek(September.AddDays(28), true, true, LeaderboardTypes.Chart, (Skybound, 1, 120, 6));
        await AWeek(September.AddDays(35), false, (Skybound, 1, 120, 7));

        Assert.Equal(["CROWD#0", "CROWD#1", "OURS#1"], await ReadWhoIsInFirst(Skybound));
        Assert.Equal(24, (await ReadWhoIsInFirst(Skybound, September.AddDays(3))).Length);
        Assert.Equal(["OURS#1"], await ReadWhoIsInFirst(Slam));
        Assert.Empty(await ReadWhoIsInFirst(Skybound, September));
        Assert.Empty(await ReadWhoIsInFirst(Skybound, userId: Guid.NewGuid()));
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public async Task ANameOnABoardComesWithItsPictureAndTheAccountItsLinkedTo()
    {
        await AWeek(September, true, (Skybound, 1, 120, 2));
        await _snapshots.EnsurePlayers(MixEnum.Phoenix2, [("CROWD#0", new Uri("https://example.com/crowd.png"))], September, CancellationToken.None);

        var names = await _boards.GetNamesInFirstWith(MixEnum.Phoenix2, Skybound, YearStarts, YearEnds, NamesOnABoard, Account, CancellationToken.None);

        Assert.Equal(new NameOnABoard[] { new("CROWD#0", new Uri("https://example.com/crowd.png"), null), new("OURS#1", null, Account) }.ToHashSet(), names.ToHashSet());
    }

    private Task<IReadOnlyList<AccountOnBoard>> ReadTheBoardsTheyAreOn(DateTimeOffset until, Guid? userId = null)
    {
        return _boards.GetAccountsOnChartBoards(MixEnum.Phoenix2, YearStarts, until, userId ?? Account, CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-011")]
    [Trait("Verifies", "SUPPL-011")]
    public async Task TheWorldsBoardsOfTheYearSayWhichOnesStillHaveTheNameInTheLatestFinishedWeekWithoutTheRowsPiuScoresAdded()
    {
        await AWeek(YearStarts.AddDays(-7), true, (Skybound, 1, 120, 1));
        Assert.Empty(await ReadTheBoardsTheyAreOn(YearEnds));

        await AWeek(September, true, (Skybound, 1, 110, 24));
        await AWeek(September.AddDays(7), true, false, LeaderboardTypes.Chart, (Slam, 40, 9, 1));
        await AWeek(September.AddDays(14), false, (Skybound, 1, 110, 24));

        Assert.Equal(new[] { new AccountOnBoard(Account, Skybound, false), new AccountOnBoard(Account, Slam, true) }.ToHashSet(),
            (await ReadTheBoardsTheyAreOn(YearEnds)).ToHashSet());
        Assert.Equal(new AccountOnBoard(Account, Skybound, true), Assert.Single(await ReadTheBoardsTheyAreOn(September.AddDays(3))));
        Assert.Empty(await ReadTheBoardsTheyAreOn(YearEnds, Guid.NewGuid()));
        Assert.Empty(await ReadTheBoardsTheyAreOn(September));

        await AWeek(September.AddDays(21), true, true, LeaderboardTypes.Chart, (Skybound, 1, 110, 24));
        Assert.All(await ReadTheBoardsTheyAreOn(YearEnds), board => Assert.False(board.IsStillThere));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-011")]
    public async Task ARatingBoardIsNoneOfTheWorldsBoardsAndATagWithoutAnAccountIsNobodysName()
    {
        await AWeek(September, true, false, LeaderboardTypes.Rating, (Slam, 1, 120, 1));

        Assert.Empty(await ReadTheBoardsTheyAreOn(YearEnds));
    }

    private async Task<(DateTimeOffset At, int Boards, int BestPlace)[]> ReadTheirWeeks(DateTimeOffset until, params Guid[] players)
    {
        return (await _boards.GetWeeksOnBoards(MixEnum.Phoenix2, players, until, CancellationToken.None)).OrderBy(week => week.CompletedAt)
            .Select(week => (week.CompletedAt, week.Boards, week.BestPlace)).ToArray();
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-004")]
    [Trait("Verifies", "SUPPL-011")]
    public async Task EveryFinishedWeekSaysOnHowManyOfItsOwnBoardsTheOfficialSiteHadTheirName()
    {
        await AWeek(YearStarts.AddYears(-1), true, (Slam, 61, 9, 1));
        await AWeek(September, true, (Skybound, 40, 110, 24), (Slam, 7, 9, 1));
        await AWeek(September.AddDays(7), true, true, LeaderboardTypes.Chart, (Skybound, 1, 120, 1));
        await AWeek(September.AddDays(14), true, false, LeaderboardTypes.Rating, (Slam, 26, 120, 1));
        await AWeek(September.AddDays(21), false, (Skybound, 1, 110, 1));

        Assert.Equal([(YearStarts.AddYears(-1).AddMinutes(41), 1, 61), (September.AddMinutes(41), 2, 7), (September.AddDays(14).AddMinutes(41), 1, 26)],
            await ReadTheirWeeks(YearEnds, [.. Enumerable.Range(0, 60).Select(_ => Guid.NewGuid()), Account]));
        Assert.Equal(2, (await ReadTheirWeeks(September.AddDays(3), Account)).Length);
        Assert.Empty(await ReadTheirWeeks(YearEnds, Guid.NewGuid()));
        Assert.Empty(await ReadTheirWeeks(YearEnds));
    }
}
