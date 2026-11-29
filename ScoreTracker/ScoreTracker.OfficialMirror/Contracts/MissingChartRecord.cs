namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MissingChartRecord(int Id, string SongName, string ChartType, int? Level,
    DateTimeOffset FirstIdentified, DateTimeOffset LastIdentified);
