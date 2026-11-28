using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Contracts;

[ExcludeFromCodeCoverage]
public sealed record QualifierPlay(Chart Chart, PhoenixScore Score, double Rating, SubmissionSource Source);

[ExcludeFromCodeCoverage]
public sealed record QualifierEntry(
    Name UserName,
    bool HasAccount,
    double Total,
    IReadOnlyList<QualifierPlay> Plays);

[ExcludeFromCodeCoverage]
public sealed record QualifierBoard(
    QualifiersConfiguration Configuration,
    Name TournamentName,
    IReadOnlyList<QualifierEntry> Ranked,
    IReadOnlyList<Name> WithoutScores,
    QualifierStanding? Yours,
    bool AutoSubmitEnabled,
    bool IsClosed,
    IReadOnlyList<Guid> SuggestedChartIds);

[ExcludeFromCodeCoverage]
public sealed record QualifierStanding(
    Name UserName,
    int Place,
    int FieldSize,
    double Total,
    double? GapToNext,
    Name? NextUp);

[ExcludeFromCodeCoverage]
public sealed record QualifierAdminPlay(
    Chart Chart,
    PhoenixScore Score,
    double Rating,
    SubmissionSource Source,
    Uri? PhotoUrl,
    DateTimeOffset SubmittedAt);

[ExcludeFromCodeCoverage]
public sealed record QualifierAdminEntry(
    Name UserName,
    bool HasAccount,
    double Total,
    DateTimeOffset FirstSeen,
    IReadOnlyList<QualifierAdminPlay> Plays);

[ExcludeFromCodeCoverage]
public sealed record QualifierDuplicateGroup(IReadOnlyList<QualifierAdminEntry> Entries);

[ExcludeFromCodeCoverage]
public sealed record QualifierAdminView(
    QualifiersConfiguration Configuration,
    Name TournamentName,
    IReadOnlyList<QualifierAdminEntry> Entries,
    IReadOnlyList<Name> WithoutScores,
    IReadOnlyList<QualifierDuplicateGroup> Duplicates)
{
    public int PhotoCount => Entries.Sum(e => e.Plays.Count(p => p.Source == SubmissionSource.Manual));
}
