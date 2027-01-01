namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetImportDaysQuery(int Days) : IQuery<IReadOnlyList<ImportDayRecord>>;
