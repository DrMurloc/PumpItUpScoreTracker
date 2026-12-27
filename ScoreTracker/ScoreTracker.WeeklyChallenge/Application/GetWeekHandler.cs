using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;

namespace ScoreTracker.WeeklyChallenge.Application;

internal sealed class GetWeekHandler(IWeeklyTournamentRepository weeks, IChartRepository charts, IUserReader users,
    IPlayerStatsReader playerStats) : IRequestHandler<GetWeekQuery, WeekView>
{
    public async Task<WeekView> Handle(GetWeekQuery request, CancellationToken cancellationToken)
    {
        var drawn = (await weeks.GetWeeklyCharts(request.Mix, cancellationToken)).ToArray();
        if (drawn.Length == 0) return new WeekView([]);

        var entering = weeks.GetEntriesWithSources(request.Mix, null, cancellationToken);
        var catalog = charts.GetCharts(request.Mix, chartIds: drawn.Select(chart => chart.ChartId).ToArray(), cancellationToken: cancellationToken);
        var levels = request.UserId is { } reader ? playerStats.GetStats(request.Mix, reader, cancellationToken) : null;
        await Task.WhenAll(new Task?[] { entering, catalog, levels }.OfType<Task>());

        var entries = (await entering).ToLookup(each => each.Entry.ChartId);
        var players = (await users.GetUsers(entries.SelectMany(onChart => onChart.Select(each => each.Entry.UserId)).Distinct().ToArray(), cancellationToken))
            .ToDictionary(user => user.Id);
        var boards = (await catalog).OrderBy(chart => WeeklyBoardOrder.SortKey(chart))
            .Select(chart => BoardOf(chart, entries[chart.Id].ToArray(), players, request.UserId)).ToArray();
        return new WeekView(boards, drawn.Max(chart => chart.ExpirationDate), OpensOn(boards, request.UserId, levels == null ? null : await levels));
    }

    private static WeekBoard BoardOf(Chart chart, IReadOnlyCollection<(WeeklyTournamentEntry Entry, ChallengeEntrySource Source)> entries,
        IReadOnlyDictionary<Guid, User> players, Guid? reader)
    {
        var sources = entries.ToDictionary(each => each.Entry.UserId, each => each.Source);
        var rows = WeeklyChartSuggestionPolicy.ProcessIntoPlaces(entries.Select(each => each.Entry))
            .Select(placed => RowOf(placed.Item1, placed.Item2, players.GetValueOrDefault(placed.Item2.UserId), sources[placed.Item2.UserId])).ToArray();
        return new WeekBoard(chart, rows, StandingOf(reader, rows));
    }

    private static WeekRow RowOf(int place, WeeklyTournamentEntry entry, User? player, ChallengeEntrySource source)
    {
        return new WeekRow(place, entry.UserId, player, entry.Score, entry.Plate, entry.IsBroken, entry.ScoreSetAt, source == ChallengeEntrySource.Official);
    }

    private static WeekStanding? StandingOf(Guid? reader, IReadOnlyList<WeekRow> rows)
    {
        if (reader == null || rows.FirstOrDefault(row => row.UserId == reader) is not { } yours) return null;
        if (rows.LastOrDefault(row => row.Place < yours.Place) is { } next)
            return new WeekStanding(yours.Place, new NextPlace(next.Place, next.Score - yours.Score + 1));

        var isShared = rows.Any(row => row.Place == yours.Place && row != yours);
        return new WeekStanding(yours.Place, FirstBy: isShared || rows.FirstOrDefault(row => row.Place > yours.Place) is not { } behind ? null : yours.Score - behind.Score);
    }

    private static Guid? OpensOn(IReadOnlyList<WeekBoard> boards, Guid? reader, PlayerStatsRecord? levels)
    {
        var suiting = boards.Where(board => levels == null || WeeklyChartSuggestionPolicy.Suits(board.Chart, levels.DoublesCompetitiveLevel, levels.SinglesCompetitiveLevel)).ToArray();
        var newest = suiting.SelectMany(board => board.Rows.Where(row => row.UserId != reader).Select(row => (board.Chart.Id, At: row.ScoreSetAt ?? DateTimeOffset.MinValue)))
            .OrderByDescending(entry => entry.At).Select(entry => (Guid?)entry.Id).FirstOrDefault();
        return newest ?? suiting.FirstOrDefault()?.Chart.Id ?? boards.FirstOrDefault()?.Chart.Id;
    }
}
