using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Domain;

namespace ScoreTracker.WeeklyChallenge.Application;

internal sealed class GetWeekHandler(IWeeklyTournamentRepository weeks, IDailyStepRepository dailySteps, IChartRepository catalog, IUserReader users,
    IPlayerStatsReader playerStats, IPlayerVisibilityReader visibility, FinishedWeeks finishedWeeks) : IRequestHandler<GetWeekQuery, WeekView>
{
    private const int LastSteps = 14;

    private static readonly TimeSpan OneImport = TimeSpan.FromMinutes(1);

    public async Task<WeekView> Handle(GetWeekQuery request, CancellationToken cancellationToken)
    {
        var asking = finishedWeeks.DatesOn(request.Mix, async () => (await weeks.GetPastDates(request.Mix, cancellationToken)).OrderDescending().ToArray());
        var week = request.Week is { } day && (await asking).Where(date => DateOnly.FromDateTime(date.DateTime) == day).ToArray() is [var finishedOn, ..]
            ? await Finished(request, finishedOn, cancellationToken)
            : await Running(request, cancellationToken);
        return week with { FinishedWeeks = await asking };
    }

    private async Task<WeekView> Finished(GetWeekQuery request, DateTimeOffset finishedOn, CancellationToken cancellationToken)
    {
        var knowing = GroupsOf(request, cancellationToken);
        var everybodys = await finishedWeeks.BoardsOf(request.Mix, finishedOn, async () =>
        {
            var entries = (await weeks.GetPastEntries(request.Mix, finishedOn, cancellationToken)).ToArray();
            var players = await PlayersOf(entries, cancellationToken);
            var onChart = entries.ToLookup(entry => entry.ChartId, entry => (entry, (ChallengeEntrySource?)null));
            var charts = await ChartsBy(request.Mix, onChart.Select(chart => chart.Key), cancellationToken);
            return InOrder(charts.Values).Select(chart => BoardOf(chart, onChart[chart.Id], players)).ToArray();
        });
        var boards = everybodys.Select(board => WithYourPlace(board, request.UserId)).ToArray();
        return WithGroups(new WeekView(boards, OpensOn: HighestOrFullest(boards)) { FinishedOn = finishedOn }, await knowing, request.UserId, WithYourPlace);
    }

    private async Task<WeekView> Running(GetWeekQuery request, CancellationToken cancellationToken)
    {
        var drawn = (await weeks.GetWeeklyCharts(request.Mix, cancellationToken)).ToArray();
        if (drawn.Length == 0) return new WeekView([]);

        var entering = weeks.GetEntriesWithSources(request.Mix, null, cancellationToken);
        var stepping = TodayOn(request, cancellationToken);
        var levels = LevelsOf(request, cancellationToken);
        var knowing = GroupsOf(request, cancellationToken);
        await Task.WhenAll(entering, stepping, levels, knowing);

        var (entries, today, stats, groups) = ((await entering).ToArray(), await stepping, await levels, await knowing);
        var players = await PlayersOf(entries.Select(each => each.Entry).Concat(today.Entries.Select(DailyStepSaga.ToRanked)), cancellationToken);
        var charts = await ChartsBy(request.Mix, drawn.Select(chart => chart.ChartId).Concat(today.Charts), cancellationToken);
        var onChart = entries.ToLookup(each => each.Entry.ChartId, each => (each.Entry, (ChallengeEntrySource?)each.Source));
        var boards = InOrder(drawn.Select(chart => charts.GetValueOrDefault(chart.ChartId)).OfType<Chart>())
            .Select(chart => WithYours(BoardOf(chart, onChart[chart.Id], players), request.UserId)).ToArray();
        var week = new WeekView(boards, drawn.Max(chart => chart.ExpirationDate), OpensOn(boards, request.UserId, groups, stats)) { Daily = StepOf(today, charts, players, request.UserId) };
        return WithGroups(week, groups, request.UserId, WithYours, stats);
    }

    private async Task<PlayerStatsRecord?> LevelsOf(GetWeekQuery request, CancellationToken cancellationToken)
    {
        return request.UserId is { } reader ? await playerStats.GetStats(request.Mix, reader, cancellationToken) : null;
    }

    private async Task<ReadersGroups> GroupsOf(GetWeekQuery request, CancellationToken cancellationToken)
    {
        if (request.UserId is not { } reader) return ReadersGroups.None;
        var knowing = visibility.GetAudience(reader, cancellationToken);
        var countrymen = request.Country is { } country ? await users.GetPublicUserIdsFrom(country, cancellationToken) : [];
        return new ReadersGroups(await knowing, countrymen);
    }

    private static WeekView WithGroups(WeekView week, ReadersGroups groups, Guid? reader, Func<WeekBoard, Guid?, WeekBoard> withYours, PlayerStatsRecord? levels = null)
    {
        var known = week.Boards.Append(week.Daily?.Board).OfType<WeekBoard>().SelectMany(board => board.Rows).Select(row => row.UserId).Distinct()
            .Select(player => (Id: player, As: groups.Of(player))).Where(player => player.As != null).ToDictionary(player => player.Id, player => player.As!);
        return week with { Known = known, Groups = groups.All().Select(OnlyThem).ToArray() };

        WeekGroup OnlyThem(PlayersGroup group)
        {
            var boards = week.Boards.Select(board => Among(board, group)).ToArray();
            var opensOn = week.FinishedOn == null ? NewestOn(boards, row => row.UserId != reader, levels) ?? NewestOn(boards, _ => true, levels) : HighestOrFullest(boards.Where(board => board.Rows.Count > 0));
            return new WeekGroup(group.Crowd, group.Community, boards, week.Daily == null ? null : Among(week.Daily.Board, group), opensOn);
        }

        WeekBoard Among(WeekBoard board, PlayersGroup group)
        {
            var rows = board.Rows.Where(row => row.UserId == reader || group.Has(row.UserId)).ToArray();
            return withYours(board with { Rows = rows.Select(row => row with { Place = 1 + Array.FindIndex(rows, each => each.Place == row.Place) }).ToArray() }, reader);
        }
    }

    private async Task<Today> TodayOn(GetWeekQuery request, CancellationToken cancellationToken)
    {
        if (await dailySteps.GetCurrentChart(request.Mix, cancellationToken) is not { } board) return new Today(null, [], []);
        var entries = dailySteps.GetEntries(request.Mix, board.ChartId, cancellationToken);
        var last = request.UserId is { } reader ? await dailySteps.GetUserHistory(request.Mix, reader, LastSteps, cancellationToken) : [];
        return new Today(board, (await entries).ToArray(), last.ToArray());
    }

    private static TodaysStep? StepOf(Today today, IReadOnlyDictionary<Guid, Chart> charts, IReadOnlyDictionary<Guid, User> players, Guid? reader)
    {
        if (today.Board is not { } step || charts.GetValueOrDefault(step.ChartId) is not { } chart) return null;
        var board = BoardOf(chart, today.Entries.Select(entry => (DailyStepSaga.ToRanked(entry), (ChallengeEntrySource?)entry.Source)), players, step.IsLimbo);
        return new TodaysStep(WithYours(board, reader), step.IsLimbo, step.ExpirationDate,
            today.YourLast.Where(last => charts.ContainsKey(last.ChartId)).Select(last => new PastStep(charts[last.ChartId], last)).ToArray());
    }

    private async Task<Dictionary<Guid, Chart>> ChartsBy(MixEnum mix, IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        return (await catalog.GetCharts(mix, chartIds: ids.ToArray(), cancellationToken: cancellationToken)).ToDictionary(chart => chart.Id);
    }

    private async Task<Dictionary<Guid, User>> PlayersOf(IEnumerable<WeeklyTournamentEntry> entries, CancellationToken cancellationToken)
    {
        return (await users.GetUsers(entries.Select(entry => entry.UserId).Distinct().ToArray(), cancellationToken)).ToDictionary(user => user.Id);
    }

    private static IEnumerable<Chart> InOrder(IEnumerable<Chart> charts)
    {
        return charts.OrderBy(chart => WeeklyBoardOrder.SortKey(chart));
    }

    private static WeekBoard BoardOf(Chart chart, IEnumerable<(WeeklyTournamentEntry Entry, ChallengeEntrySource? Source)> given, IReadOnlyDictionary<Guid, User> players, bool isLimbo = false)
    {
        var entries = given.ToArray();
        var sources = entries.ToDictionary(each => each.Entry.UserId, each => each.Source);
        var ranked = isLimbo ? WeeklyChartSuggestionPolicy.ProcessIntoPlacesAscending(entries.Select(each => each.Entry)) : WeeklyChartSuggestionPolicy.ProcessIntoPlaces(entries.Select(each => each.Entry));
        return new WeekBoard(chart, ranked.Select(placed => RowOf(placed.Item1, placed.Item2, players.GetValueOrDefault(placed.Item2.UserId), sources[placed.Item2.UserId])).ToArray());
    }

    private static WeekBoard WithYourPlace(WeekBoard board, Guid? reader)
    {
        return board with { Yours = RowOf(reader, board.Rows) is { } yours ? new WeekStanding(yours.Place) : null };
    }

    private static WeekBoard WithYours(WeekBoard board, Guid? reader)
    {
        return board with { Yours = StandingOf(reader, board.Rows) };
    }

    private static WeekRow RowOf(int place, WeeklyTournamentEntry entry, User? player, ChallengeEntrySource? source)
    {
        return new WeekRow(place, entry.UserId, player, entry.Score, entry.Plate, entry.IsBroken, entry.ScoreSetAt, source == ChallengeEntrySource.Official);
    }

    private static WeekRow? RowOf(Guid? reader, IReadOnlyList<WeekRow> rows)
    {
        return reader == null ? null : rows.FirstOrDefault(row => row.UserId == reader);
    }

    private static WeekStanding? StandingOf(Guid? reader, IReadOnlyList<WeekRow> rows)
    {
        if (RowOf(reader, rows) is not { } yours) return null;
        if (rows.LastOrDefault(row => row.Place < yours.Place) is { } next)
            return new WeekStanding(yours.Place, new NextPlace(next.Place, Between(next, yours) + 1));

        var isShared = rows.Any(row => row.Place == yours.Place && row != yours);
        return new WeekStanding(yours.Place, FirstBy: isShared || rows.FirstOrDefault(row => row.Place > yours.Place) is not { } behind ? null : Between(yours, behind));
    }

    private static int Between(WeekRow one, WeekRow other)
    {
        return Math.Abs(one.Score - other.Score);
    }

    private static Guid? HighestOrFullest(IEnumerable<WeekBoard> boards)
    {
        return boards.OrderBy(board => board.Yours?.Place ?? int.MaxValue).ThenByDescending(board => board.Rows.Count).Select(board => (Guid?)board.Chart.Id).FirstOrDefault();
    }

    private static Guid? OpensOn(IReadOnlyList<WeekBoard> boards, Guid? reader, ReadersGroups groups, PlayerStatsRecord? levels)
    {
        var suiting = boards.Where(board => Suits(board.Chart, levels)).ToArray();
        return NewestOn(boards, row => groups.Of(row.UserId) != null, levels) ?? NewestOn(suiting, row => row.UserId != reader, levels)
            ?? suiting.FirstOrDefault()?.Chart.Id ?? boards.FirstOrDefault()?.Chart.Id;
    }

    private static Guid? NewestOn(IEnumerable<WeekBoard> boards, Func<WeekRow, bool> counts, PlayerStatsRecord? levels)
    {
        var entries = boards.SelectMany(board => board.Rows.Where(counts).Select(row => (board.Chart, At: row.ScoreSetAt ?? DateTimeOffset.MinValue))).ToArray();
        if (entries.Length == 0) return null;
        var newest = entries.Max(entry => entry.At);
        return entries.Where(entry => newest - entry.At <= OneImport).OrderByDescending(entry => Suits(entry.Chart, levels)).ThenByDescending(entry => entry.At).First().Chart.Id;
    }

    private static bool Suits(Chart chart, PlayerStatsRecord? levels)
    {
        return levels == null || WeeklyChartSuggestionPolicy.Suits(chart, levels.DoublesCompetitiveLevel, levels.SinglesCompetitiveLevel);
    }

    private sealed record Today(DailyStepBoard? Board, IReadOnlyList<DailyStepEntry> Entries, IReadOnlyList<DailyStepHistoryRecord> YourLast)
    {
        public IEnumerable<Guid> Charts => YourLast.Select(last => last.ChartId).Concat(Board == null ? [] : [Board.ChartId]);
    }
}
