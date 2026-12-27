using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Domain;

namespace ScoreTracker.WeeklyChallenge.Application;

internal sealed class GetPlayerBoardsHandler(
    IWeeklyTournamentRepository weeklyCharts,
    IWeeklyHistoryRepository weeklyHistory,
    IDailyStepRepository dailySteps,
    IUserAccessService userAccess) : IRequestHandler<GetPlayerBoardsQuery, PlayerBoards>
{
    public async Task<PlayerBoards> Handle(GetPlayerBoardsQuery request, CancellationToken cancellationToken)
    {
        var (userId, mix) = request;
        if (!await userAccess.HasAccessTo(userId, cancellationToken)) return PlayerBoards.None;

        var finishedWeeks = weeklyHistory.GetFinishedWeeks(mix, userId, cancellationToken);
        var thisWeek = ThisWeek(mix, userId, cancellationToken);
        var finishedDays = dailySteps.GetUserHistory(mix, userId, int.MaxValue, cancellationToken);
        var today = Today(mix, userId, cancellationToken);
        await Task.WhenAll(finishedWeeks, thisWeek, finishedDays, today);

        return new PlayerBoards(
            (await finishedWeeks).Concat(await thisWeek).DistinctBy(entry => (entry.Week, entry.ChartId))
            .OrderBy(entry => entry.Week).ThenBy(entry => entry.Place).ThenBy(entry => entry.ChartId).ToArray(),
            (await finishedDays).Select(entry => new PlayerBoards.DailyStep(PlayDay.Of(entry.ForDate), entry.ChartId,
                entry.Score, entry.Place, entry.TotalPlayers, false, entry.IsLimbo))
            .Concat(await today).DistinctBy(entry => entry.Day)
            .OrderBy(entry => entry.Day).ToArray());
    }

    private async Task<IReadOnlyList<PlayerBoards.WeeklyChart>> ThisWeek(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        var board = await weeklyCharts.GetWeeklyCharts(mix, cancellationToken);
        var entries = (await weeklyCharts.GetEntries(mix, null, cancellationToken)).ToLookup(entry => entry.ChartId);
        return board.SelectMany(chart =>
        {
            var placed = WeeklyChartSuggestionPolicy.ProcessIntoPlaces(entries[chart.ChartId]).ToArray();
            return placed.Where(each => each.Item2.UserId == userId).Select(theirs => new PlayerBoards.WeeklyChart(
                PlayWeek.OfTheBoardThatEnds(chart.ExpirationDate), chart.ChartId, theirs.Item2.Score, theirs.Item1,
                placed.Length, true));
        }).ToArray();
    }

    private async Task<IReadOnlyList<PlayerBoards.DailyStep>> Today(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        if (await dailySteps.GetCurrentChart(mix, cancellationToken) is not { } board)
            return Array.Empty<PlayerBoards.DailyStep>();

        var entries = (await dailySteps.GetEntries(mix, board.ChartId, cancellationToken)).Select(DailyStepSaga.ToRanked);
        var placed = (board.IsLimbo
            ? WeeklyChartSuggestionPolicy.ProcessIntoPlacesAscending(entries)
            : WeeklyChartSuggestionPolicy.ProcessIntoPlaces(entries)).ToArray();
        return placed.Where(each => each.Item2.UserId == userId).Select(theirs => new PlayerBoards.DailyStep(
            PlayDay.Of(board.ForDate), board.ChartId, theirs.Item2.Score, theirs.Item1, placed.Length, true,
            board.IsLimbo)).ToArray();
    }
}
