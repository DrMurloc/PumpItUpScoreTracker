namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record StepChartsRecord(StepChartsInBrief? Update, bool HasToken)
{
    public StepFilesRecord? Found { get; init; }

    public StepFilesLookRecord? Look { get; init; }

    public StepChartWorkRecord? Work { get; init; }

    public RefusedRelease? Refused { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record StepChartsInBrief(string Version, int Songs, int Charts, int ChartsWithout);

[ExcludeFromCodeCoverage]
public sealed record StepFilesRecord(string? Version, int Songs, int Charts, IReadOnlyList<string> NotInTheCatalog);

[ExcludeFromCodeCoverage]
public sealed record StepFilesLookRecord(DateTimeOffset BeganAt)
{
    public NoNewStepFiles? Nothing { get; init; }

    public string? StoppedBy { get; init; }

    public bool IsOver => Nothing != null || StoppedBy != null;
}

[ExcludeFromCodeCoverage]
public sealed record NoNewStepFiles(string? Than, DateOnly Day);

[ExcludeFromCodeCoverage]
public sealed record StepChartWorkRecord(DateTimeOffset BeganAt, StepFilesRecord Files)
{
    public StepChartStep Step { get; init; }

    public Uri? OnGitHub { get; init; }

    public ReleaseInNumbers? Release { get; init; }

    public string? StoppedBy { get; init; }

    public bool IsLoaded { get; init; }

    public bool IsOver => IsLoaded || StoppedBy != null;
}

[ExcludeFromCodeCoverage]
public sealed record RefusedRelease(int Number, string Why);

[ExcludeFromCodeCoverage]
public sealed record ReleaseInNumbers(int Songs, int ChartsTaken, int Charts, int New, int Unchanged);

public enum StepChartStep
{
    Files,
    Analysis,
    Comparison,
    Loading
}
