namespace ScoreTracker.Web.Services;

public static class StageBreakProgress
{
    public static int? PercentIn(int? judgedNotes, int? chartNoteCount)
    {
        if (judgedNotes is not { } judged || chartNoteCount is not { } notes || notes <= 0 || judged < 0) return null;

        return Math.Min(100, (int)Math.Round(100.0 * judged / notes, MidpointRounding.AwayFromZero));
    }
}
