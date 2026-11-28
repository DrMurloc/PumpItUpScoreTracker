using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class UpdateXXBestAttemptHandler : IRequestHandler<UpdateXXBestAttemptCommand>
{
    private readonly IXXChartAttemptRepository _attempts;
    private readonly IChartRepository _charts;
    private readonly IDateTimeOffsetAccessor _dateTimeOffset;
    private readonly IScoreJournalRepository _journal;
    private readonly ICurrentUserAccessor _user;

    public UpdateXXBestAttemptHandler(
        IXXChartAttemptRepository attempts,
        ICurrentUserAccessor user,
        IDateTimeOffsetAccessor dateTimeOffset,
        IChartRepository charts,
        IScoreJournalRepository journal)
    {
        _charts = charts;
        _attempts = attempts;
        _user = user;
        _dateTimeOffset = dateTimeOffset;
        _journal = journal;
    }

    public async Task Handle(UpdateXXBestAttemptCommand request, CancellationToken cancellationToken)
    {
        var chart = await _charts.GetChart(request.Mix, request.chartId, cancellationToken);
        var userId = _user.User.Id;
        if (request.LetterGrade == null)
        {
            await _attempts.RemoveBestAttempt(userId, chart, cancellationToken);
            return;
        }

        var now = _dateTimeOffset.Now;
        var incoming = new XXChartAttempt(request.LetterGrade.Value, request.IsBroken, request.Score, now);

        var stored = request.KeepBestStats
            ? await _attempts.GetBestAttempt(userId, chart, cancellationToken)
            : null;

        var best = request.KeepBestStats
            ? LegacyBestAttemptPolicy.Merge(stored, incoming, now)
            : incoming;

        if (request.KeepBestStats && ReferenceEquals(best, stored)) return;

        await _attempts.SetBestAttempt(userId, chart, best, now, cancellationToken);

        await _journal.Append(new ScoreJournalEntry(best.RecordedOn, request.Source, userId,
                request.chartId, null, null, best.IsBroken, request.Mix,
                LegacyScore: best.Score, LegacyGrade: best.LetterGrade),
            cancellationToken);
    }
}
