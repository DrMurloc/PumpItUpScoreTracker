namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ImportDayRecord(DateOnly Day, int Finished, int FailedOnPiuGame, int SignInRefused, int FailedOnTheSite);
