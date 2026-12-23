using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.Leaderboards.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class LeaderboardMondayRepositoryTests : IAsyncLifetime
{
    private static readonly DateOnly Monday = new(2026, 12, 21);
    private static readonly Guid PlayerOne = Guid.NewGuid();
    private static readonly Guid PlayerTwo = Guid.NewGuid();

    private readonly SqlServerFixture _fixture;
    private readonly EFLeaderboardMondayRepository _repository;

    public LeaderboardMondayRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _repository = new EFLeaderboardMondayRepository(fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private Task Replace(MixEnum mix, DateOnly monday, params MondayFigure[] figures)
    {
        return _repository.Replace(mix, monday, figures, CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    [Trait("Verifies", "BOARDS-019")]
    public async Task ANewMondayTakesTheLastOnesPlaceOnItsMixAlone()
    {
        await Replace(MixEnum.Phoenix2, Monday, new MondayFigure(PlayerOne, LeaderboardKind.Pumbility, 17_828.405),
            new MondayFigure(PlayerTwo, LeaderboardKind.Pumbility, 900));
        await Replace(MixEnum.Rise, Monday, new MondayFigure(PlayerTwo, LeaderboardKind.ChartFirsts, 12));

        await Replace(MixEnum.Phoenix2, Monday.AddDays(7), new MondayFigure(PlayerOne, LeaderboardKind.Pumbility, 17_901.25),
            new MondayFigure(PlayerOne, LeaderboardKind.WeeklyCharts, 1_334.70));

        var figures = await _repository.GetFigures(MixEnum.Phoenix2, CancellationToken.None);
        Assert.Equal(PlayerOne, Assert.Single(figures).Key);
        Assert.Equal(new[] { (LeaderboardKind.Pumbility, 17_901.25), (LeaderboardKind.WeeklyCharts, 1_334.70) },
            figures[PlayerOne].Select(f => (f.Board, f.Value)).Order());
        Assert.Equal(12, Assert.Single((await _repository.GetFigures(MixEnum.Rise, CancellationToken.None))[PlayerTwo]).Value);
        Assert.Equal(Monday.AddDays(7), await _repository.GetMonday(MixEnum.Phoenix2, CancellationToken.None));
        Assert.Equal(Monday, await _repository.GetMonday(MixEnum.Rise, CancellationToken.None));
        Assert.Null(await _repository.GetMonday(MixEnum.Phoenix, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-019")]
    public async Task EveryBoardsNameFitsItsColumn()
    {
        await Replace(MixEnum.Phoenix2, Monday,
            Enum.GetValues<LeaderboardKind>().Select(board => new MondayFigure(PlayerOne, board, 1)).ToArray());

        Assert.Equal(Enum.GetValues<LeaderboardKind>().Order(),
            (await _repository.GetFigures(MixEnum.Phoenix2, CancellationToken.None))[PlayerOne].Select(f => f.Board).Order());
    }
}
