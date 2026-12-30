namespace ScoreTracker.Catalog.Contracts;

public enum StepChartVisibility
{
    Excluded = 0,
    StepsOnly = 1,
    Full = 2
}

public static class StepChartMarkers
{
    public static bool HasMarkers(this StepChartVisibility visibility, int? noteCount)
    {
        return visibility == StepChartVisibility.Full && noteCount > 0;
    }
}
