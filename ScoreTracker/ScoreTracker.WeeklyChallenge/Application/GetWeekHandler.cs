using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Domain;

namespace ScoreTracker.WeeklyChallenge.Application;

internal sealed class GetWeekHandler(IWeeklyTournamentRepository weeks, IDailyStepRepository dailySteps, IChartRepository catalog, IUserReader users,
    IPlayerStatsReader playerStats, IPlayerVisibilityReader visibility, IScoreReader scores, FinishedWeeks finishedWeeks, IMemoryCache cache, IDateTimeOffsetAccessor clock) : IRequestHandler<GetWeekQuery, WeekView>
{
    private const int LastSteps = 14;

    private static readonly TimeSpan AWeek = TimeSpan.FromDays(7);
    private static readonly TimeSpan TwoDays = TimeSpan.FromDays(2);
    private static readonly TimeSpan AnHour = TimeSpan.FromHours(1);
    private static readonly TimeSpan OneImport = TimeSpan.FromMinutes(1);
    private static readonly ILookup<DateTimeOffset, WeeklyTournamentEntry> NoWeeks = Array.Empty<WeeklyTournamentEntry>().ToLookup(_ => default(DateTimeOffset));

    public async Task<WeekView> Handle(GetWeekQuery request, CancellationToken cancellationToken)
    {
        var asking = finishedWeeks.DatesOn(request.Mix, async () => (await weeks.GetPastDates(request.Mix, cancellationToken)).OrderDescending().ToArray());
        var week = request.Week is { } day && (await asking).Where(date => DateOnly.FromDateTime(date.DateTime) == day).ToArray() is [var finishedOn, ..]
            ? await Finished(request, finishedOn, await asking, cancellationToken)
            : await Running(request, asking, cancellationToken);
        return week with { FinishedWeeks = await asking, LastWeek = await LastWeekOf(request, week.EndsAt, await asking, cancellationToken) };
    }

    private async Task<WeekView> Finished(GetWeekQuery request, DateTimeOffset finishedOn, IReadOnlyList<DateTimeOffset> finished, CancellationToken cancellationToken)
    {
        var month = Month.Of(finishedOn, finished, clock.Now);
        var reading = EntriesOf(request.Mix, month, cancellationToken);
        var knowing = GroupsOf(request, cancellationToken);
        var counting = MonthThatHas(request.Mix, month, reading, cancellationToken);
        var boards = await BoardsThatEnded(request, finishedOn, reading, cancellationToken);
        var week = WithGroups(new WeekView(boards, OpensOn: HighestOrFullest(boards)?.Chart.Id) { FinishedOn = finishedOn, Month = await counting }, await knowing, request.UserId, (board, _) => WithYourPlace(board, request.UserId),
            theirs => HighestOrFullest(boards.Where((_, at) => theirs[at].Rows.Count > 0))?.Chart.Id);
        return WhatHappened.HowItEnded(week, request.UserId);
    }

    private Task<ILookup<DateTimeOffset, WeeklyTournamentEntry>> EntriesOf(MixEnum mix, Month month, CancellationToken cancellationToken)
    {
        return month.FinishedWeeks.Count == 0 ? Task.FromResult(NoWeeks) : finishedWeeks.EntriesOf(mix, month, () => weeks.GetPastEntriesByWeek(mix, month.FinishedWeeks, cancellationToken));
    }

    private Task<MonthView> MonthThatHas(MixEnum mix, Month month, Task<ILookup<DateTimeOffset, WeeklyTournamentEntry>> finished, CancellationToken cancellationToken)
    {
        return finishedWeeks.MonthOf(mix, month, async () =>
        {
            var running = month.IsRunning ? await weeks.GetEntries(mix, null, cancellationToken) : [];
            var entries = (await finished).SelectMany(week => week).Concat(running).ToArray();
            var players = await PlayersOf(entries.Select(entry => entry.UserId), cancellationToken);
            return MonthOf(mix, month, entries, await ChartsBy(mix, entries.Select(entry => entry.ChartId).Distinct(), cancellationToken), players);
        });
    }

    private static MonthView MonthOf(MixEnum mix, Month month, IReadOnlyCollection<WeeklyTournamentEntry> entries, IReadOnlyDictionary<Guid, Chart> charts, IReadOnlyDictionary<Guid, User> players)
    {
        var standings = new MonthlyStandings(mix, charts, entries, month.Counts);
        var boards = MonthlyStandings.BoardsOf(mix).Select(type => new MonthBoard(type, standings.On(type)
            .Select((standing, at) => new MonthRow(at + 1, standing.UserId, players.GetValueOrDefault(standing.UserId), standing.Total, standing.CompetitiveLevel, standing.Counted)).ToArray())).ToArray();
        return new MonthView(month.Weeks, month.Counts, month.IsRunning, boards, charts);
    }

    private async Task<WeekBoard[]> BoardsThatEnded(GetWeekQuery request, DateTimeOffset finishedOn, Task<ILookup<DateTimeOffset, WeeklyTournamentEntry>> reading, CancellationToken cancellationToken)
    {
        var everybodys = await finishedWeeks.BoardsOf(request.Mix, finishedOn, async () =>
        {
            var entries = (await reading)[finishedOn].ToArray();
            var players = await PlayersOf(entries.Select(entry => entry.UserId), cancellationToken);
            var onChart = entries.ToLookup(entry => entry.ChartId, entry => (entry, (ChallengeEntrySource?)null));
            var charts = await ChartsBy(request.Mix, onChart.Select(chart => chart.Key), cancellationToken);
            return InOrder(charts.Values).Select(chart => BoardOf(chart, onChart[chart.Id], players)).ToArray();
        });
        return everybodys.Select(board => WithYourPlace(board, request.UserId)).ToArray();
    }

    private async Task<LastWeeksBest?> LastWeekOf(GetWeekQuery request, DateTimeOffset? endsAt, IReadOnlyList<DateTimeOffset> finished, CancellationToken cancellationToken)
    {
        if (request.UserId == null || endsAt - AWeek is not { } began || clock.Now >= began + TwoDays) return null;
        if (finished is not [var last, ..] || PlayWeek.OfTheBoardThatEnds(last) != PlayWeek.OfTheBoardThatEnds(began)) return null;
        var reading = EntriesOf(request.Mix, Month.Of(last, finished, clock.Now), cancellationToken);
        var best = HighestOrFullest((await BoardsThatEnded(request, last, reading, cancellationToken)).Where(board => board.Yours != null));
        return best == null ? null : new LastWeeksBest(last, best.Chart, best.Yours!.Place, best.Rows.Count);
    }

    private async Task<WeekView> Running(GetWeekQuery request, Task<IReadOnlyList<DateTimeOffset>> asking, CancellationToken cancellationToken)
    {
        var drawn = (await weeks.GetWeeklyCharts(request.Mix, cancellationToken)).ToArray();
        if (drawn.Length == 0) return new WeekView([]);

        var entering = weeks.GetEntriesWithSources(request.Mix, null, cancellationToken);
        var stepping = TodayOn(request, cancellationToken);
        var levels = LevelsOf(request, cancellationToken);
        var knowing = visibility.GetAudience(request.UserId, cancellationToken);
        var counting = PlayersWithAScoreOnEach(request, cancellationToken);
        var monthing = MonthSoFar();
        await Task.WhenAll(entering, stepping, levels, knowing, counting, monthing);

        var (entries, today, stats, audience) = ((await entering).ToArray(), await stepping, await levels, await knowing);
        var (month, finished) = await monthing;
        var ofTheMonth = finished.SelectMany(week => week).Concat(entries.Select(each => each.Entry)).ToArray();
        var players = await PlayersOf(ofTheMonth.Select(entry => entry.UserId).Concat(today.Entries.Select(entry => entry.UserId)).Concat(audience.VisibleUserIds), cancellationToken, request.Country);
        var groups = new ReadersGroups(audience, players.Values.Where(player => request.Country is { } home && player.IsPublic && player.Country == home).Select(player => player.Id));
        var bests = await BestsOf(request, drawn, entries, groups, await counting, cancellationToken);
        var charts = await ChartsBy(request.Mix, drawn.Select(chart => chart.ChartId).Concat(today.Charts).Concat(ofTheMonth.Select(entry => entry.ChartId)).Distinct(), cancellationToken);
        var onChart = entries.ToLookup(each => each.Entry.ChartId, each => (each.Entry, (ChallengeEntrySource?)each.Source));
        var boards = InOrder(drawn.Select(chart => charts.GetValueOrDefault(chart.ChartId)).OfType<Chart>())
            .Select(chart => AsYouSeeIt(BoardOf(chart, onChart[chart.Id], players), null)).ToArray();
        var week = new WeekView(boards, drawn.Max(chart => chart.ExpirationDate), OpensOn(boards, request.UserId, groups, stats))
        {
            Daily = StepOf(today, charts, players, request.UserId), Month = MonthOf(request.Mix, month, ofTheMonth, charts, players)
        };
        var inGroups = WithGroups(week, groups, request.UserId, AsYouSeeIt, theirs => NewestOn(theirs, row => row.UserId != request.UserId, stats) ?? NewestOn(theirs, _ => true, stats));
        return new WhatHappened(request.UserId, inGroups.Groups.Count == 0 ? null : player => groups.Of(player) != null, clock.Now).In(inGroups);

        async Task<(Month Month, ILookup<DateTimeOffset, WeeklyTournamentEntry> Finished)> MonthSoFar()
        {
            var month = Month.Of(null, await asking, clock.Now);
            return (month, await EntriesOf(request.Mix, month, cancellationToken));
        }

        WeekBoard AsYouSeeIt(WeekBoard board, PlayersGroup? group) => bests.Under(WithYours(board, request.UserId), group, players, Suits(board.Chart, stats));
    }

    private async Task<BestsFromBefore> BestsOf(GetWeekQuery request, IReadOnlyCollection<WeeklyTournamentChart> drawn, IEnumerable<(WeeklyTournamentEntry Entry, ChallengeEntrySource Source)> entries, ReadersGroups groups, IReadOnlyDictionary<Guid, int> playersWithAScore, CancellationToken cancellationToken)
    {
        if (request.UserId is not { } reader) return BestsFromBefore.None;
        var onChart = entries.ToLookup(each => each.Entry.ChartId, each => each.Entry.UserId);
        var playersOn = drawn.ToDictionary(chart => chart.ChartId, chart => onChart[chart.ChartId].ToArray());
        var passes = await scores.GetPlayerScores(request.Mix, groups.Everybody.Append(reader).ToArray(), playersOn.Keys, cancellationToken);
        return BestsFromBefore.Of(reader, groups, drawn.Max(chart => chart.ExpirationDate) - AWeek, playersOn, passes.ToArray(), playersWithAScore);
    }

    private async Task<IReadOnlyDictionary<Guid, int>> PlayersWithAScoreOnEach(GetWeekQuery request, CancellationToken cancellationToken)
    {
        if (request.UserId == null) return new Dictionary<Guid, int>();
        return (await cache.GetOrCreateAsync(CacheKeys.Mix(nameof(GetWeekHandler), request.Mix, "players"), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = AnHour;
            return (await scores.GetChartScoreAggregates(request.Mix, cancellationToken)).ToDictionary(chart => chart.ChartId, chart => chart.Count);
        }))!;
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

    private static WeekView WithGroups(WeekView week, ReadersGroups groups, Guid? reader, Func<WeekBoard, PlayersGroup?, WeekBoard> asYouSeeIt, Func<IReadOnlyList<WeekBoard>, Guid?> opensOn)
    {
        var inGroups = groups.All().Select(OnlyThem).ToArray();
        var known = week.Boards.Append(week.Daily?.Board).OfType<WeekBoard>().SelectMany(board => board.Rows).Select(row => row.UserId)
            .Concat(week.Month.Boards.SelectMany(board => board.Rows).Select(row => row.UserId))
            .Concat(inGroups.SelectMany(group => group.Boards).SelectMany(board => board.Before).Select(best => best.Player.Id)).Distinct()
            .Select(player => (Id: player, As: groups.Of(player))).Where(player => player.As != null).ToDictionary(player => player.Id, player => player.As!);
        return week with { Known = known, Groups = inGroups };

        WeekGroup OnlyThem(PlayersGroup group)
        {
            var boards = week.Boards.Select(board => asYouSeeIt(Among(board, group), group)).ToArray();
            return new WeekGroup(group.Crowd, group.Community, boards, week.Daily == null ? null : WithYours(Among(week.Daily.Board, group), reader), opensOn(boards))
            {
                Month = week.Month.Boards.Select(board => board with { Rows = board.Rows.Where(row => row.UserId == reader || group.Has(row.UserId)).Select((row, at) => row with { Place = at + 1 }).ToArray() }).ToArray()
            };
        }

        WeekBoard Among(WeekBoard board, PlayersGroup group)
        {
            var rows = board.Rows.Where(row => row.UserId == reader || group.Has(row.UserId)).ToArray();
            return board with { Rows = rows.Select(row => row with { Place = 1 + Array.FindIndex(rows, each => each.Place == row.Place) }).ToArray() };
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

    private async Task<Dictionary<Guid, User>> PlayersOf(IEnumerable<Guid> players, CancellationToken cancellationToken, Name? andPublicOnesFrom = null)
    {
        var ids = players.Distinct().ToArray();
        return (andPublicOnesFrom is { } country ? await users.GetUsersAndPublicOnesFrom(country, ids, cancellationToken) : await users.GetUsers(ids, cancellationToken)).ToDictionary(user => user.Id);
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
        return new WeekRow(place, entry.UserId, player, entry.Score, entry.Plate, entry.IsBroken, entry.ScoreSetAt, source == ChallengeEntrySource.Official) { ScoreBefore = entry.ScoreBefore };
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

    private static WeekBoard? HighestOrFullest(IEnumerable<WeekBoard> boards)
    {
        return boards.OrderBy(board => board.Yours?.Place ?? int.MaxValue).ThenByDescending(board => board.Rows.Count).FirstOrDefault();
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
