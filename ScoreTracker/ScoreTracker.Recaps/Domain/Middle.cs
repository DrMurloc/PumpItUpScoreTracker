namespace ScoreTracker.Recaps.Domain;

internal static class Middle
{
    public static double Of(IEnumerable<double> values)
    {
        var inOrder = values.Order().ToArray();
        return (inOrder[(inOrder.Length - 1) / 2] + inOrder[inOrder.Length / 2]) / 2;
    }
}
