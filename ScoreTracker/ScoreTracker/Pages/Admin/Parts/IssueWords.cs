using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public static class IssueWords
{
    private const int LongestTitle = 74;
    private const double NearlyAll = .9;
    private const int AWeek = 7;
    private const int MostNamed = 5;

    private static readonly HashSet<string> WithAnArticle = ["United States", "United Kingdom", "Netherlands", "Philippines", "United Arab Emirates", "Dominican Republic", "Bahamas"];

    public static AdminPart Part(this TransientIssue issue) => issue.Cause switch
    {
        IssueCause.SilentPiuGame => AdminParts.Imports,
        IssueCause.DiscordReconnect or IssueCause.DiscordRefusal => AdminParts.DiscordPart,
        IssueCause.RefusedCall => AdminParts.Tools,
        IssueCause.MissingSteps => AdminParts.Charts,
        _ => AdminParts.Site
    };

    public static bool CanHaveIssues(this AdminPart part) => new[] { AdminParts.Site, AdminParts.Imports, AdminParts.DiscordPart, AdminParts.Tools, AdminParts.Charts }.Contains(part);

    public static string Title(this TransientIssue issue) => issue.Cause switch
    {
        IssueCause.SomebodyLeft => "Somebody left while a page was still working",
        IssueCause.OutOfMemory => "The site ran out of memory",
        IssueCause.SlowDatabase => "A question to the database took over 30 s",
        IssueCause.SilentPiuGame => "PIUGAME didn’t answer",
        IssueCause.BareMixLink => "The mix link was opened without a page to go back to",
        IssueCause.LatePress => "A press arrived for something no longer on the page",
        IssueCause.BrokenScript => "A script didn’t load in somebody’s browser",
        IssueCause.NobodySignedIn => "A page asked for a player’s own things, and nobody was signed in",
        IssueCause.DiscordReconnect => "Discord asked the bot to reconnect",
        IssueCause.DiscordRefusal => "Discord refused the bot",
        IssueCause.RefusedCall => $"{issue.Call} is refused every time",
        IssueCause.OldFile => "Files from before a deploy were asked for",
        IssueCause.MissingSteps => "Step charts were asked for that aren’t there",
        IssueCause.WrongDoor => "Strangers tried doors that don’t exist",
        IssueCause.CrashedWork => "Work crashed, and hasn’t since",
        _ => issue.Errors[0].Text.InShort()
    };

    public static string? What(this TransientIssue issue, IReadOnlyCollection<ToolHealthRecord> tools) => issue.Cause switch
    {
        IssueCause.SomebodyLeft => "They closed the tab or lost the connection, and the page noticed too late. Nobody saw it.",
        IssueCause.OutOfMemory => "Pages slow down and some fail, until it restarts.",
        IssueCause.SlowDatabase => "Whatever asked gave up: a page, an import, a piece of work.",
        IssueCause.SilentPiuGame => "That import or sign-in failed, and the player was told.",
        IssueCause.BareMixLink => "It answers with an error page. The menu always says where to go back to, so a player doesn’t get here. Still a small bug of the site’s own.",
        IssueCause.LatePress => "The page had moved on. The press did nothing.",
        IssueCause.BrokenScript => "Something on that page was missing for them, usually a graph.",
        IssueCause.NobodySignedIn => "A sign-in that ran out, or a page that didn’t check first.",
        IssueCause.DiscordReconnect => "It does so by itself. If it stays offline for 5 minutes, the bot watch restarts it.",
        IssueCause.DiscordRefusal => "One of the servers lets it do less than a role or a post needs. Only that server’s owner can change that.",
        IssueCause.RefusedCall => $"Every call of the last seven days was refused{WhoAsked(issue, tools)}. Most likely it’s one program that’s out of date, and it never gets what it’s after.",
        IssueCause.OldFile => "Somebody works from an old copy of a page. All from one place is a crawler. From many, it’s players whose page was open during the deploy, and reloading helps.",
        IssueCause.MissingSteps => "The site’s own pages don’t ask for steps a chart hasn’t got, so a burst like this is a program going through every chart.",
        IssueCause.WrongDoor => "Bots looking for passwords and settings, on every site there is. They got nothing.",
        IssueCause.CrashedWork => "The next run finished, or it was work that no job and no press began. If a job crashes again, it goes to the top of Admin.",
        _ => null
    };

    public static string? Tag(this TransientIssue issue) => issue.State switch { IssueState.New => "New", IssueState.MoreThanUsual => "More than usual", _ => null };

    public static string Address(this TransientIssue issue) => $"/Admin?issue={Uri.EscapeDataString(issue.Key[TransientIssue.KeyStart.Length..])}";

    public static string Seen(this TransientIssue issue, DateTimeOffset now)
    {
        var (first, last) = (issue.First, issue.Last);
        if (last - first >= TimeSpan.FromDays(1)) return $"On {issue.DaysSeen} of {IssueRules.TwoWeeks} days, last {Around(last, now)}";
        if (first == last) return $"Once, {Around(first, now)}";
        var end = Eastern.Hour(last.AddHours(1));
        return Eastern.DaysFrom(first, last) == 0
            ? $"Only {Eastern.DaysFrom(now, first) switch { 0 => "today", -1 => "yesterday", _ => Eastern.Day(first) }}, {Eastern.Hour(first)} to {end}"
            : $"Only {Eastern.Day(first)}, {Eastern.Hour(first)}, to {Eastern.Day(last)}, {end}";
    }

    public static string Note(this TransientIssue issue, DateTimeOffset now)
    {
        var said = $"{issue.Seen(now)}{(issue.Origin is { } origin ? $", {(origin.Share >= 1 ? "all" : origin.Share >= NearlyAll ? "nearly all" : "mostly")} from {(WithAnArticle.Contains(origin.Country) ? "the " : "")}{origin.Country}" : "")}";
        return issue.Cause == null && issue.Errors[0].Places.Count > 0 ? $"{said} · {issue.Errors[0].InPlaces()}" : said;
    }

    public static string InPlaces(this AlikeErrorsRecord error)
    {
        var more = error.Places.Count - 1;
        return more < 1 ? error.Places.FirstOrDefault() ?? "" : $"{error.Places[0]} and {more} more {(more == 1 ? "place" : "places")}";
    }

    public static string InShort(this string text)
    {
        var line = string.Join(' ', text.ReplaceLineEndings("\n").Split('\n')[0].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (line.Length <= LongestTitle) return line;
        var words = line[..LongestTitle];
        return $"{(words.LastIndexOf(' ') is var end and > 0 ? words[..end] : words)}…";
    }

    private static string Around(DateTimeOffset hour, DateTimeOffset now) => Eastern.DaysFrom(now, hour) switch
    {
        0 => $"today around {Eastern.Hour(hour)}",
        -1 => $"yesterday around {Eastern.Hour(hour)}",
        > -AWeek => $"on {Eastern.Weekday(hour)}",
        _ => $"on {Eastern.ShortDay(hour)}"
    };

    private static string WhoAsked(TransientIssue issue, IReadOnlyCollection<ToolHealthRecord> tools)
    {
        var who = issue.AskedBy.Select(caller => caller switch
        {
            "personal" => "with a player’s own token",
            "anonymous" => "without a key that works",
            "session" => "by somebody signed in here",
            _ => $"by the tool {tools.FirstOrDefault(tool => caller == $"tool {tool.Id}")?.Name ?? caller.Split(' ')[^1]}"
        }).Distinct().ToArray();
        return who.Length == 0 ? "" : $", asked {string.Join(" or ", who.Take(MostNamed))}{(who.Length > MostNamed ? $" or {who.Length - MostNamed} others" : "")}";
    }
}
