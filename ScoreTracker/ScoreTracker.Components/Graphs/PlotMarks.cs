namespace ScoreTracker.Components;

internal static class PlotMarks
{
    public static IReadOnlyDictionary<string, object> Of(string label, GraphNumbers? inACard, bool isPressed = false)
    {
        var marks = new Dictionary<string, object> { ["role"] = isPressed ? "group" : inACard == null ? "img" : "slider", ["aria-label"] = label };
        if (isPressed || inACard == null) return marks;
        var last = inACard.Rows.Count;
        marks["tabindex"] = 0;
        marks["aria-valuemin"] = 1;
        marks["aria-valuemax"] = last;
        marks["aria-valuenow"] = last;
        marks["aria-valuetext"] = inACard.Said(last - 1);
        return marks;
    }
}
