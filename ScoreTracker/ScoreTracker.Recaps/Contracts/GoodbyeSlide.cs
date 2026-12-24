namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record GoodbyeSlide(int PassedCharts, LastSong? LastSong);

[ExcludeFromCodeCoverage]
public sealed record LastSong(DateOnly Day, Guid ChartId);
