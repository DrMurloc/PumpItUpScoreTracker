using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Commands;
using ScoreTracker.WeeklyChallenge.Contracts.Events;
using ScoreTracker.WeeklyChallenge.Contracts.Messages;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Domain;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.WeeklyChallenge.Application;

internal sealed class DailyStepSaga(
    IDailyStepRepository dailySteps,
    IChartRepository charts,
    IPlayerStatsReader playerStats,
    ICurrentUserAccessor currentUser,
    IDateTimeOffsetAccessor dateTime,
    IRandomNumberGenerator random,
    IUserReader users,
    IBus bus,
    ILogger<DailyStepSaga> logger) :
    IConsumer<RotateDailyStepCommand>,
    IConsumer<DailyStepScoreObservedEvent>,
    IConsumer<PostedPlaysRecordedEvent>,
    IRequestHandler<RecordDailyStepScoreCommand>,
    IRequestHandler<GetDailyStepQuery, DailyStepBoard?>,
    IRequestHandler<GetDailyStepEntriesQuery, IEnumerable<DailyStepEntry>>,
    IRequestHandler<GetDailyStepPlacementQuery, DailyStepPlacement?>,
    IRequestHandler<GetDailyStepBoardQuery, DailyStepBoardView?>,
    IRequestHandler<GetUserDailyStepHistoryQuery, IEnumerable<DailyStepHistoryRecord>>
{
    private const int NormalMinLevel = 16;
    private const int NormalMaxLevel = 24;
    private const int LimboMinLevel = 1;
    private const int LimboMaxLevel = 15;

    public async Task Consume(ConsumeContext<RotateDailyStepCommand> context)
    {
        var mix = context.Message.Mix;
        var ct = context.CancellationToken;
        var now = dateTime.Now;

        var current = await dailySteps.GetCurrentChart(mix, ct);
        if (current != null && current.ExpirationDate > now)
            return;

        var chartDict = (await charts.GetCharts(mix, cancellationToken: ct)).ToDictionary(c => c.Id);
        if (chartDict.Count == 0)
        {
            logger.LogInformation("No charts exist for mix {Mix}; skipping daily step rotation", mix);
            return;
        }

        IReadOnlyList<DailyStepResult> finishedPlacements = Array.Empty<DailyStepResult>();
        if (current != null) finishedPlacements = await SnapshotFinishingBoard(mix, current, ct);
        await dailySteps.ClearBoard(mix, ct);

        var isLimbo = DailyStepLimboPolicy.IsLimboDay(now);
        var (minLevel, maxLevel) = isLimbo
            ? (LimboMinLevel, LimboMaxLevel)
            : (NormalMinLevel, NormalMaxLevel);
        var doubles = ChartTypeCategory.Double.TypeOn(mix);
        var candidates = chartDict.Values
            .Where(c => (c.Type == ChartType.Single || c.Type == doubles)
                        && (int)c.Level >= minLevel && (int)c.Level <= maxLevel)
            .ToArray();
        if (candidates.Length == 0)
        {
            logger.LogInformation(
                "No {Band} charts (levels {Min}-{Max}) for mix {Mix}; skipping daily step rotation",
                isLimbo ? "Limbo" : "standard", minLevel, maxLevel, mix);
            return;
        }

        var chosen = candidates[random.Next(candidates.Length)];
        await dailySteps.RegisterDailyChart(mix,
            new DailyStepBoard(chosen.Id, now, isLimbo, NextResetAfter(now)), ct);

        await bus.Publish(new DailyStepRotatedEvent(mix, current?.ChartId ?? Guid.Empty,
            current?.ForDate ?? now, current?.IsLimbo ?? false, finishedPlacements), ct);
    }

    private async Task<IReadOnlyList<DailyStepResult>> SnapshotFinishingBoard(MixEnum mix, DailyStepBoard finishing,
        CancellationToken ct)
    {
        var finished = (await dailySteps.GetEntries(mix, finishing.ChartId, ct)).ToArray();
        if (finished.Length == 0) return Array.Empty<DailyStepResult>();
        var sources = finished.ToDictionary(e => e.UserId, e => e.Source);
        var entries = finished.Select(ToRanked).ToArray();
        var ranked = (finishing.IsLimbo
            ? WeeklyChartSuggestionPolicy.ProcessIntoPlacesAscending(entries)
            : WeeklyChartSuggestionPolicy.ProcessIntoPlaces(entries)).ToArray();
        var placings = ranked
            .Select(r => new DailyStepPlacing(r.Item2.UserId, r.Item2.ChartId, finishing.ForDate,
                finishing.IsLimbo, r.Item1, r.Item2.Score, r.Item2.Plate, r.Item2.IsBroken,
                r.Item2.CompetitiveLevel, sources[r.Item2.UserId]))
            .ToArray();
        await dailySteps.WriteHistories(mix, placings, ct);
        return ranked
            .Select(r => new DailyStepResult(r.Item1, r.Item2.UserId, r.Item2.Score, r.Item2.Plate, r.Item2.IsBroken))
            .ToArray();
    }

    public async Task Consume(ConsumeContext<DailyStepScoreObservedEvent> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;

        var board = await dailySteps.GetCurrentChart(msg.Mix, ct);
        if (board == null || board.ChartId != msg.ChartId)
            return;

        int score;
        PhoenixPlate? plate;
        bool isBroken;
        if (board.IsLimbo)
        {
            if (msg.LowestPassScore == null) return;
            score = msg.LowestPassScore.Value;
            plate = ParsePlate(msg.LowestPassPlate);
            isBroken = false;
        }
        else
        {
            score = msg.BestScore;
            plate = ParsePlate(msg.BestPlate);
            isBroken = msg.BestIsBroken;
        }

        await UpsertEntry(msg.Mix, board, msg.UserId, score, plate, isBroken, ChallengeEntrySource.Official, ct);
    }

    public async Task Consume(ConsumeContext<PostedPlaysRecordedEvent> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;
        if (msg.Mix.HasOfficialSite()) return;

        var board = await dailySteps.GetCurrentChart(msg.Mix, ct);
        if (board == null) return;
        var dayStart = board.ExpirationDate - TimeSpan.FromDays(1);
        foreach (var play in msg.Plays.Where(p => p.ChartId == board.ChartId
                                                  && p.PlayedAt >= dayStart && p.PlayedAt < board.ExpirationDate
                                                  && !(board.IsLimbo && p.IsBroken)))
            await UpsertEntry(msg.Mix, board, msg.UserId, play.Score, play.Plate, play.IsBroken,
                ChallengeEntrySource.Tool, ct);
    }

    public async Task Handle(RecordDailyStepScoreCommand request, CancellationToken cancellationToken)
    {
        var board = await dailySteps.GetCurrentChart(request.Mix, cancellationToken);
        if (board == null) return;
        await UpsertEntry(request.Mix, board, currentUser.User.Id, request.Score, request.Plate,
            request.IsBroken, ChallengeEntrySource.Manual, cancellationToken);
    }

    private static PhoenixPlate? ParsePlate(string? plate)
    {
        return Enum.TryParse<PhoenixPlate>(plate, out var parsed) ? parsed : null;
    }

    private async Task UpsertEntry(MixEnum mix, DailyStepBoard board, Guid userId, PhoenixScore score,
        PhoenixPlate? plate, bool isBroken, ChallengeEntrySource source, CancellationToken ct)
    {
        var chart = (await charts.GetCharts(mix, chartIds: new[] { board.ChartId }, cancellationToken: ct))
            .SingleOrDefault();
        if (chart == null) return;
        var stats = await playerStats.GetStats(mix, userId, ct);
        var competitiveLevel = chart.Type == ChartType.Single ? stats.SinglesCompetitiveLevel
            : chart.Type == ChartTypeCategory.Double.TypeOn(mix) ? stats.DoublesCompetitiveLevel
            : stats.CompetitiveLevel;

        var existing = (await dailySteps.GetEntries(mix, board.ChartId, ct))
            .FirstOrDefault(e => e.UserId == userId);
        if (existing != null &&
            !(board.IsLimbo ? (int)score < (int)existing.Score : (int)score > (int)existing.Score))
            return;

        await dailySteps.SaveEntry(mix,
            new DailyStepEntry(userId, board.ChartId, score, plate, isBroken, competitiveLevel, source), ct);
        await bus.Publish(new ChallengeEntriesChangedEvent(userId, mix), ct);
    }

    public async Task<DailyStepBoard?> Handle(GetDailyStepQuery request, CancellationToken cancellationToken)
    {
        return await dailySteps.GetCurrentChart(request.Mix, cancellationToken);
    }

    public async Task<IEnumerable<DailyStepEntry>> Handle(GetDailyStepEntriesQuery request,
        CancellationToken cancellationToken)
    {
        return await dailySteps.GetEntries(request.Mix, null, cancellationToken);
    }

    public async Task<DailyStepPlacement?> Handle(GetDailyStepPlacementQuery request,
        CancellationToken cancellationToken)
    {
        var board = await dailySteps.GetCurrentChart(request.Mix, cancellationToken);
        if (board == null) return null;
        var entries = (await dailySteps.GetEntries(request.Mix, board.ChartId, cancellationToken))
            .Select(ToRanked).ToArray();
        var ranked = (board.IsLimbo
            ? WeeklyChartSuggestionPolicy.ProcessIntoPlacesAscending(entries)
            : WeeklyChartSuggestionPolicy.ProcessIntoPlaces(entries)).ToArray();
        var mine = ranked.Where(r => r.Item2.UserId == request.UserId).Select(r => (int?)r.Item1)
            .FirstOrDefault();
        return mine == null ? null : new DailyStepPlacement(mine.Value, ranked.Length, board.IsLimbo);
    }

    public async Task<DailyStepBoardView?> Handle(GetDailyStepBoardQuery request,
        CancellationToken cancellationToken)
    {
        var board = await dailySteps.GetCurrentChart(request.Mix, cancellationToken);
        if (board == null) return null;
        var entries = (await dailySteps.GetEntries(request.Mix, board.ChartId, cancellationToken)).ToArray();
        var byUser = entries.ToDictionary(e => e.UserId);
        var ranked = (board.IsLimbo
            ? WeeklyChartSuggestionPolicy.ProcessIntoPlacesAscending(entries.Select(ToRanked))
            : WeeklyChartSuggestionPolicy.ProcessIntoPlaces(entries.Select(ToRanked))).ToArray();
        var userDict = (await users.GetUsers(ranked.Select(r => r.Item2.UserId).Distinct().ToArray(),
            cancellationToken)).ToDictionary(u => u.Id);
        var rows = ranked
            .Select(r => new DailyStepBoardRow(r.Item1, userDict.GetValueOrDefault(r.Item2.UserId),
                byUser[r.Item2.UserId]))
            .ToArray();
        var myRow = request.UserId == null ? null : rows.FirstOrDefault(r => r.Entry.UserId == request.UserId);
        return new DailyStepBoardView(board, rows, myRow);
    }

    public async Task<IEnumerable<DailyStepHistoryRecord>> Handle(GetUserDailyStepHistoryQuery request,
        CancellationToken cancellationToken)
    {
        return await dailySteps.GetUserHistory(request.Mix, request.UserId, request.Take, cancellationToken);
    }

    internal static WeeklyTournamentEntry ToRanked(DailyStepEntry e) =>
        new(e.UserId, e.ChartId, e.Score, e.Plate, e.IsBroken, null, e.CompetitiveLevel);

    private static DateTimeOffset NextResetAfter(DateTimeOffset now)
    {
        var todayReset = new DateTimeOffset(now.Year, now.Month, now.Day, 5, 0, 0, TimeSpan.Zero);
        return now < todayReset ? todayReset : todayReset.AddDays(1);
    }
}
