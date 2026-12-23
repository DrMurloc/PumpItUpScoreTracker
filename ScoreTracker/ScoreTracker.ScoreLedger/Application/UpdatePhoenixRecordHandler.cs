using MassTransit;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Events;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class UpdatePhoenixRecordHandler(IPhoenixRecordRepository records,
        ICurrentUserAccessor user,
        IDateTimeOffsetAccessor dateTimeOffset,
        IBus bus,
        IMessageScheduler scheduler,
        IPlayerScoreBatchAccumulator batches,
        IScoreJournalRepository journal,
        IScoreSessionRepository sessions,
        IMemoryCache cache,
        IChartRepository charts,
        SeasonalBestWriter seasonalBests,
        ILogger<UpdatePhoenixRecordHandler> logger)
    : IRequestHandler<UpdatePhoenixBestAttemptCommand, ScoreSaveResult>,
        IRequestHandler<AnnounceScoreChangesCommand>,
        IRequestHandler<DrainScoreBatchCommand>,
        IRequestHandler<ClaimScoreBatchCommand, IReadOnlyList<ScoreSaveResult>>,
        IConsumer<UpdatePhoenixRecordHandler.TryFireScoreCommand>,
        IConsumer<FlushOverdueScoreBatchesCommand>
{
    public async Task<ScoreSaveResult> Handle(UpdatePhoenixBestAttemptCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Mix.UsesLegacyScoring())
            throw new WrongScoringModelException(request.Mix, "letter grade");

        var nothing = new ScoreSaveResult(request.ChartId, ScoreSaveChange.None);

        var (sessionId, isNewSession) = batches.GetOrExtendSession(request.Mix, user.User.Id, request.Source,
            dateTimeOffset.Now, request.SessionId);
        if (isNewSession)
            await sessions.Open(sessionId, user.User.Id, request.Mix, request.Source, null, null,
                dateTimeOffset.Now, cancellationToken);
        if (BestAttemptPolicy.IsWalkOff(request.IsBroken, request.Score, request.Judgements)) return nothing;

        if (!BestAttemptPolicy.CanBeRecord(request.IsStageBroken))
        {
            if (request.RecordedAt is { } playedAt)
            {
                var breakFacts = request.Judgements == null
                    ? default
                    : await NoteCountWatch.FactsFor(charts, request.Mix, request.ChartId, cancellationToken);
                await journal.AppendObservations(new[]
                {
                    new ScoreJournalEntry(playedAt, request.Source, user.User.Id, request.ChartId, null, null, true,
                        request.Mix, sessionId,
                        PhoenixComboSolver.WithMaxCombo(request.Judgements, null, null, isBroken: true),
                        false, IsStageBroken: true,
                        Cause: NoteCountWatch.CauseFor(true, request.Judgements, breakFacts, request.Mix))
                }, cancellationToken);
                await bus.Publish(new StoredScoresChangedEvent(user.User.Id, request.Mix), cancellationToken);

                if (request.Judgements != null)
                    await SessionStageBreaks.Resolve(journal, user.User.Id, request.Mix, sessionId,
                        new Dictionary<Guid, ChartFacts> { [request.ChartId] = breakFacts }, cancellationToken);
            }
            return nothing;
        }

        var existing = await records.GetRecordedScore(request.Mix, user.User.Id, request.ChartId, cancellationToken);
        var plate = BestAttemptPolicy.PlateFor(request.IsBroken, request.Plate);

        if (request.KeepBestStats &&
            !BestAttemptPolicy.Beats(existing, request.Score, plate, request.IsBroken)) return nothing;

        var recordChanged = existing == null || request.Score != existing.Score || plate != existing.Plate ||
                            request.IsBroken != existing.IsBroken;
        if (!recordChanged) return nothing;

        var noteCount = request.Judgements == null
            ? null
            : await NoteCountWatch.NoteCountFor(charts, request.Mix, request.ChartId, cancellationToken);
        NoteCountWatch.WarnOnDisagreement(logger, request.Mix, request.ChartId, request.Judgements, noteCount,
            request.IsBroken, false);
        var judgements =
            PhoenixComboSolver.WithMaxCombo(request.Judgements, request.Score, noteCount, request.IsBroken);
        var recordedAt = request.RecordedAt ?? dateTimeOffset.Now;

        var recorded = new RecordedPhoenixScore(request.ChartId, request.Score, plate, request.IsBroken,
            recordedAt, request.Source, judgements);
        await records.UpdateBestAttempt(request.Mix, user.User.Id, recorded, cancellationToken);
        await seasonalBests.Write(request.Mix, user.User.Id, request.Source,
            new[] { new SeasonalBestWriter.Candidate(recorded, request.RaisedExistingRecord) }, cancellationToken);
        var entry = new ScoreJournalEntry(recordedAt, request.Source, user.User.Id,
            request.ChartId, request.Score, plate, request.IsBroken, request.Mix, sessionId, judgements);
        if (await journal.Append(entry, cancellationToken) == JournalAppend.TimeHeldByAnotherPlay)
            await journal.Append(entry with { OccurredAt = dateTimeOffset.Now }, cancellationToken);
        await bus.Publish(new StoredScoresChangedEvent(user.User.Id, request.Mix), cancellationToken);
        cache.Remove(LedgerCacheKeys.LimboBoard(request.Mix, request.ChartId));
        var isNewScore = (existing?.IsBroken ?? true) && !request.IsBroken;
        var isUpscore = existing?.Score != null && request.Score != null && existing.Score < request.Score;
        if (!isNewScore && !isUpscore) return nothing;
        PhoenixScore? upscoredFrom = isUpscore ? existing!.Score!.Value : null;
        var result = isNewScore
            ? new ScoreSaveResult(request.ChartId, ScoreSaveChange.NewPass)
            : new ScoreSaveResult(request.ChartId, ScoreSaveChange.Upscore, (int)upscoredFrom!.Value);
        if (request.DeferAnnouncement) return result;

        var fireAt = dateTimeOffset.Now.UtcDateTime + ScoreBatchPolicy.HoldWindow;
        if (batches.AddToBatch(request.Mix, user.User.Id, fireAt, request.ChartId, isNewScore, upscoredFrom,
                sessionId))
        {
            await scheduler.SchedulePublish(fireAt + ScoreBatchPolicy.DrainBuffer,
                new TryFireScoreCommand(user.User.Id, request.Mix),
                cancellationToken);
        }

        return result;
    }

    public async Task Handle(AnnounceScoreChangesCommand request, CancellationToken cancellationToken)
    {
        var fold = new ScoreChangeFold();
        if (batches.TakeBatch(request.Mix, request.UserId) is { } open) fold.Add(open);
        foreach (var save in request.Saves) fold.Add(save);

        if (fold.IsEmpty)
        {
            await sessions.MarkProcessed(request.SessionId, dateTimeOffset.Now, cancellationToken);
            if (request.TitlesFound is { Count: > 0 } titles)
                await bus.Publish(new TitlesDetectedEvent(request.UserId, titles, request.Mix, request.SessionId),
                    cancellationToken);
            return;
        }

        await PublishScoreEvents(request.UserId, fold.ToBatch(request.Mix, request.SessionId), cancellationToken,
            request.TitlesFound);
    }

    public Task<IReadOnlyList<ScoreSaveResult>> Handle(ClaimScoreBatchCommand request,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<ScoreSaveResult> claimed = batches.TakeBatch(request.Mix, request.UserId) is { } open
            ? open.NewChartIds.Select(chartId => new ScoreSaveResult(chartId, ScoreSaveChange.NewPass))
                .Concat(open.UpscoredChartIds.Select(upscore =>
                    new ScoreSaveResult(upscore.Key, ScoreSaveChange.Upscore, upscore.Value)))
                .ToArray()
            : Array.Empty<ScoreSaveResult>();
        return Task.FromResult(claimed);
    }

    public async Task Handle(DrainScoreBatchCommand request, CancellationToken cancellationToken)
    {
        if (!batches.MakeDue(request.Mix, request.UserId, dateTimeOffset.Now.UtcDateTime)) return;
        await bus.Publish(new TryFireScoreCommand(request.UserId, request.Mix), cancellationToken);
    }

    public sealed record TryFireScoreCommand(Guid UserId, MixEnum Mix);

    public async Task Consume(ConsumeContext<TryFireScoreCommand> context)
    {
        var fireAt = batches.GetFireAt(context.Message.Mix, context.Message.UserId);
        if (fireAt is null) return;
        if (dateTimeOffset.Now.UtcDateTime < fireAt.Value)
        {
            await scheduler.SchedulePublish(fireAt.Value + ScoreBatchPolicy.DrainBuffer,
                new TryFireScoreCommand(context.Message.UserId, context.Message.Mix),
                context.CancellationToken);
            return;
        }

        var batch = batches.TakeBatch(context.Message.Mix, context.Message.UserId);
        if (batch is null) return;
        if (batch.NewChartIds.Length == 0 && batch.UpscoredChartIds.Count == 0) return;
        await PublishScoreEvents(context.Message.UserId, batch, context.CancellationToken);
    }

    private async Task PublishScoreEvents(Guid userId, PendingScoreBatch batch,
        CancellationToken cancellationToken, IReadOnlyList<string>? titlesFound = null)
    {
        var involved = batch.NewChartIds.Concat(batch.UpscoredChartIds.Keys).ToHashSet();
        var bests = (await records.GetRecordedScores(batch.Mix, userId, cancellationToken) ?? [])
            .Where(r => involved.Contains(r.ChartId))
            .ToDictionary(r => r.ChartId);
        var changes = ScoreChangeAssembler.Build(batch, bests);
        if (batch.SessionId is { } sessionId)
            await sessions.Touch(sessionId, dateTimeOffset.Now, batch.NewChartIds.Length,
                batch.UpscoredChartIds.Count, cancellationToken);
        await bus.Publish(
            PlayerScoresUpdatedEvent.Create(dateTimeOffset.Now, userId, batch.Mix, changes, batch.SessionId,
                titlesFound: titlesFound),
            cancellationToken);
    }

    public async Task Consume(ConsumeContext<FlushOverdueScoreBatchesCommand> context)
    {
        var claimBefore = dateTimeOffset.Now.UtcDateTime - ScoreBatchPolicy.DrainBuffer;
        foreach (var due in batches.TakeDueBatches(claimBefore))
        {
            if (due.Batch.NewChartIds.Length == 0 && due.Batch.UpscoredChartIds.Count == 0) continue;
            await PublishScoreEvents(due.UserId, due.Batch, context.CancellationToken);
        }

        await bus.Publish(new OverdueScoreBatchesFlushedEvent(dateTimeOffset.Now),
            context.CancellationToken);
    }
}
