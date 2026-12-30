using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.ScoreLedger.Domain;

internal interface IScoreJournalRepository
{
    Task<JournalAppend> Append(ScoreJournalEntry entry, CancellationToken cancellationToken);
    Task AppendObservations(IReadOnlyList<ScoreJournalEntry> entries, CancellationToken cancellationToken);

    Task<(int TotalGroups, IReadOnlyList<JournalSessionRows> Groups)> GetSessionGroups(Guid userId,
        int page, int pageSize, DateTimeOffset? before, CancellationToken cancellationToken);

    Task<JournalSessionRows?> GetSessionGroupContaining(Guid userId, Guid sessionId,
        CancellationToken cancellationToken);

    Task<JournalSessionRows?> GetLatestSessionGroup(Guid userId, MixEnum mix, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreJournalEntry>> GetChartHistories(Guid userId, IEnumerable<Guid> chartIds,
        CancellationToken cancellationToken);

    Task<bool> HasPlayed(Guid userId, Guid chartId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreJournalEntry>> GetEveryPlay(Guid userId, MixEnum mix, CancellationToken cancellationToken);

    Task<IReadOnlySet<Guid>> GetChartsPassedOnOtherMixes(Guid userId, MixEnum mix, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreJournalEntry>> GetJournalPage(Guid userId, MixEnum mix,
        DateTimeOffset? beforeOccurredAt, Guid? beforeChartId, DateTimeOffset? since, int limit,
        CancellationToken cancellationToken);

    Task DeleteForUser(Guid userId, MixEnum? mix, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserPhoenixScore>> GetLowestPassingPlays(MixEnum mix, Guid chartId, int limit,
        CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, int>> GetChartPlayCounts(Guid userId, MixEnum mix,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreJournalEntry>> GetSessionEntries(Guid userId, Guid sessionId,
        CancellationToken cancellationToken);

    Task DeleteSession(Guid userId, Guid sessionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreJournalEntry>> GetJudgedPlays(Guid userId, MixEnum mix, int limit,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> GetUsersWithJudgedEntries(MixEnum mix, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> GetUsersWithPlaysInWindow(MixEnum mix, DateTimeOffset from, DateTimeOffset to,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreJournalEntry>> GetPlaysInWindow(Guid userId, MixEnum mix, DateTimeOffset from,
        DateTimeOffset to, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreJournalEntry>> GetJudgedStageBreaks(Guid userId, MixEnum mix,
        CancellationToken cancellationToken);

    Task<ChartStageBreaksRead> GetChartStageBreaks(MixEnum mix, Guid chartId,
        CancellationToken cancellationToken);

    Task SetStageBreakCauses(Guid userId, MixEnum mix,
        IReadOnlyList<(Guid ChartId, DateTimeOffset OccurredAt, StageBreakCause Cause)> causes,
        CancellationToken cancellationToken);
}

internal sealed record JournalSessionRows(
    Guid? SessionId,
    IReadOnlyList<Guid> SessionIds,
    DateOnly? Day,
    MixEnum Mix,
    IReadOnlyList<ScoreJournalEntry> Rows);

internal sealed record ChartStageBreakRow(Guid UserId, JudgementCounts Judgements, bool IsNonLifebarBreak,
    string? PassPlate = null, string? PassGrade = null, bool IsWalkOff = false, DateTimeOffset OccurredAt = default);

internal sealed record ChartStageBreaksRead(IReadOnlyList<ChartStageBreakRow> Rows, int Unplaced,
    int FinishedFails = 0);
