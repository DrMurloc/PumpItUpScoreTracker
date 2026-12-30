using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.ChartDetails;

public sealed class Recording(OpenedChart opened)
{
    public OpenedChart Opened { get; } = opened;

    public ScoreEntry? Before { get; } = ScoreEntries.Of(opened.Best.Value);

    public bool IsSaving { get; set; }

    public string? Error { get; set; }

    public SavedScore? Saved { get; set; }
}
