using System.Globalization;
using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public static class TroubleWords
{
    private const double NearlyAll = 2 / 3d;
    private const int MostToolsDrawn = 20;

    public static IEnumerable<Trouble> ThatAreDrawn(this IReadOnlyList<Trouble> troubles) => troubles.Except(troubles.OfType<LosingTool>().Skip(MostToolsDrawn));

    public static int ToolsLeftOut(this IReadOnlyList<Trouble> troubles) => Math.Max(0, troubles.OfType<LosingTool>().Count() - MostToolsDrawn);

    public static string Title(this Trouble trouble) => trouble switch
    {
        OutOfMemory => "The site is out of memory",
        SlowDatabase => "The database is too slow",
        SilentPiuGame => "PIUGAME isn’t answering",
        CrashedWork crash => AdminParts.WhereItRuns(crash.Last.Run.Name)!.Broke(crash.Last.Run.Outcome),
        SlowPages => "Pages are slow",
        LosingTool losing => $"{losing.Tool.Name} loses {(losing.Share >= .97 ? "everything" : $"{losing.Share.Lost()} of what")} it’s sent",
        _ => throw new ArgumentOutOfRangeException(nameof(trouble))
    };

    public static string Href(this Trouble trouble) => trouble switch
    {
        SlowDatabase => AdminParts.TheDatabase,
        SilentPiuGame => $"/Admin?see={WhatHangs.PiuGame}",
        CrashedWork crash => AdminParts.WhereItRuns(crash.Last.Run.Name)!.Href,
        LosingTool => AdminParts.Tools.Href,
        _ => AdminParts.Site.Href
    };

    public static string Button(this Trouble trouble) => trouble switch
    {
        SlowDatabase => "See how it went",
        OutOfMemory or SilentPiuGame => "See the last 24 hours",
        CrashedWork crash when AdminParts.WhereItRuns(crash.Last.Run.Name)!.Job != null => "See the job",
        _ => "See it"
    };

    public static string? WhatToDo(this Trouble trouble, DateTimeOffset now) => trouble switch
    {
        OutOfMemory => "A restart clears it. What’s running then is lost, so look at the jobs first.",
        SlowDatabase => "Start nothing long now. Run what crashed again once an hour has gone by without a timeout.",
        SilentPiuGame =>
            $"Players can import again when it’s back. If it’s still down {Eastern.Soon(AdminParts.Boards.JobOf(AdminParts.ReadsTheBoards)!.Schedule.NextAfter(now), now)}, run the official boards by hand afterwards.",
        _ => null
    };

    public static string Note(this Trouble trouble, DateTimeOffset now, Func<RunRecord, CrashReason> reasons, AdminHealth health) => trouble switch
    {
        OutOfMemory memory => memory.InNumbers(now),
        SlowDatabase slow => slow.InNumbers(now),
        SilentPiuGame silent =>
            $"Since {Eastern.FromHour(silent.Since, now)}, {(silent.FailedShare < NearlyAll ? $"1 in {OneIn(silent.FailedShare)} calls to it fails" : "nearly all calls to it fail")}, and slow ones wait {Length.OfAnAnswer(silent.Slowest)}. It’s their site: nothing to fix here.",
        CrashedWork { Last.Run: var run } => $"{reasons(run).Words}, {Eastern.When(run.EndedAt!.Value, now)}.",
        SlowPages pages => $"1 in 20 takes over {Length.OfAnAnswer(pages.Slowest)}.",
        LosingTool losing => $"{(health.IsTooSlow(losing) ? "Its server takes longer than 10 seconds to answer." : "Its server turns it down, or can’t be reached.")} {(health.LosesSessions(losing) ? "A session is handed over once, so what’s lost is gone." : "Each is tried five times within about an hour, then it’s gone.")}",
        _ => throw new ArgumentOutOfRangeException(nameof(trouble))
    };

    public static string InNumbers(this SlowDatabase slow, DateTimeOffset now)
    {
        var timeouts = slow.WorstHour is { } worst
            ? $"{Times(worst.Timeouts, "timeout")} between {Eastern.Hour(worst.Hour)} and {Eastern.Hour(worst.Hour.AddHours(1))}, {slow.TimeoutsInADay} since yesterday. "
            : "";
        if (slow.Crashes.Count == 0) return timeouts.TrimEnd();
        var (parts, last) = (slow.Crashes.Select(crash => AdminParts.WhereItRuns(crash.Run.Name)!.Part).Distinct().Count(), slow.Crashes[0].Run.EndedAt!.Value);
        return $"{timeouts}{(slow.Crashes.Count == 1 ? "One thing" : $"{slow.Crashes.Count} things")} crashed on it, in {Times(parts, "part")}. The last one {(Eastern.DaysFrom(now, last) == 0 ? "at " : "")}{Eastern.When(last, now)}.";
    }

    private static string InNumbers(this OutOfMemory memory, DateTimeOffset now)
    {
        var said = new[] { memory.Slowest is { } slowest ? $"1 page in 20 takes over {Length.OfAnAnswer(slowest)}" : null, memory.FailedShare > 0 ? memory.FailedShare.Fails() : null }.OfType<string>().ToArray();
        return $"Since {Eastern.When(memory.Since, now)}.{(said.Length == 0 ? "" : $" {string.Join(", and ", said)}.")}";
    }

    public static string Fails(this double share) => share < NearlyAll ? $"1 in {OneIn(share)} fails" : "Nearly all fail";

    public static string Lost(this double share) => share switch
    {
        >= .97 => "everything", > .52 => "over half", > .45 => "about half", > .3 => "a third", > .22 => "a quarter", _ => $"1 in {OneIn(share)}"
    };

    public static string Percent(this double share, string figures = "0") => $"{(100 * share).ToString(figures, CultureInfo.InvariantCulture)}%";

    public static string Times(int count, string one) => $"{count} {(count == 1 ? one : $"{one}s")}";

    private static int OneIn(double share) => (int)Math.Round(1 / share);
}
