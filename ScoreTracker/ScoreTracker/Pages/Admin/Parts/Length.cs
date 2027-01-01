using System.Globalization;
using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public static class Length
{
    public static string Of(TimeSpan? took)
    {
        return took switch
        {
            null => "an unknown time",
            { TotalSeconds: < 1 } => "less than 1 s",
            { TotalMinutes: < 1 } some => $"{some.TotalSeconds:0} s",
            { TotalHours: < 2 } some => $"{some.TotalMinutes:0} min",
            { } some => $"{(int)some.TotalHours} h {some.Minutes} min"
        };
    }

    public static string OfAnAnswer(TimeSpan took)
    {
        return took.TotalSeconds switch { < 1 => $"{took.TotalMilliseconds:0} ms", < 10 => $"{took.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)} s", _ => $"{took.TotalSeconds:0} s" };
    }

    public static string? Usually(this AdminJob job, IEnumerable<PastRunRecord> past)
    {
        if (job.Facts?.Takes is { } takes) return takes.InASentence();
        if (job.Schedule.KeepsOneLineADay) return null;
        var took = past.Where(run => !run.Broke).Select(run => run.EndedAt - run.BeganAt).Order().ToArray();
        return took.Length == 0 ? null : $"about {Of(took[took.Length / 2])}";
    }
}
