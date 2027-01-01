using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ScoreTracker.Operations.Contracts;

public static partial class IssueRules
{
    public const int TwoWeeks = 14;

    public static readonly TimeSpan LooksBack = TimeSpan.FromDays(30);

    private const int ADay = 24;
    private const int HalfADay = 12;
    private const int ThreeDays = 3;
    private const int ManyInADay = 8;
    private const int TimesAsMany = 3;
    private const int EnoughEarlierDays = 4;
    private const int NearlyEveryDay = 10;
    private const int LettersOfAKey = 16;
    private const int LongestKey = 200;
    private const double MostOfThem = .7;
    private const string AnyId = "{id}";
    private const string AnyNumber = "#";

    private static readonly IReadOnlyList<(IssueCause Cause, string[] Fits)> Causes =
    [
        (IssueCause.SomebodyLeft, ["JSDisconnectedException", "TaskCanceledException", "ObjectDisposedException", "OperationCanceledException"]),
        (IssueCause.OutOfMemory, ["OutOfMemoryException"]),
        (IssueCause.SlowDatabase, ["Execution Timeout", "severe error occurred on the current command", "SqlException"]),
        (IssueCause.SilentPiuGame, ["PiuGameApi", "OfficialSiteClient", "SSL connection could not", "connected party did not properly respond", "HttpConnection+<SendAsync"]),
        (IssueCause.BareMixLink, ["localUrl"]),
        (IssueCause.LatePress, ["browser renderer", "No element is currently associated", "renderer does not have a component", "focus an invalid element"]),
        (IssueCause.BrokenScript, ["module script", "dynamically imported module", "credentialStorage", "JSException"]),
        (IssueCause.NobodySignedIn, ["UserNotLoggedInException", "AuthenticationFailureException"]),
        (IssueCause.DiscordReconnect, ["GatewayReconnect", "WebSocketException", "WebSocketClosed"]),
        (IssueCause.DiscordRefusal, ["error 50013", "error 50001"])
    ];

    public static TransientIssuesRecord Gather(DateTimeOffset now, TelemetryRecord? telemetry, IReadOnlyCollection<LastRunRecord> runs, IReadOnlyCollection<Trouble> troubles,
        IReadOnlyCollection<PutAwayRecord> putAway)
    {
        var calendar = new Calendar(now, telemetry?.Asked ?? new Dictionary<DateTimeOffset, int>());
        var all = Errors(telemetry, calendar).Concat(Requests(telemetry, calendar)).Append(Crashes(runs, calendar)).OfType<Found>().ToArray();
        var mine = putAway.Where(away => away.Key.StartsWith(TransientIssue.KeyStart, StringComparison.Ordinal) && (telemetry != null || away.Key == KeyOf(IssueCause.CrashedWork))).ToDictionary(away => away.Key);
        var back = mine.Values.Where(away => !StaysAway(away, all.FirstOrDefault(found => found.Issue.Key == away.Key), now)).Select(away => away.Key).ToHashSet();
        var shown = all.Where(found => !IsTrouble(found.Issue.Cause, troubles)).Select(found => found.Issue)
            .OrderBy(issue => issue.State).ThenByDescending(issue => issue.State == IssueState.Everyday ? issue.DaysSeen : 0)
            .ThenBy(issue => issue.State == IssueState.Everyday && issue.Cause is IssueCause.OldFile or IssueCause.MissingSteps or IssueCause.WrongDoor).ThenByDescending(issue => issue.Last)
            .ToLookup(issue => mine.ContainsKey(issue.Key) && !back.Contains(issue.Key));
        return new TransientIssuesRecord(shown[false].ToArray(), shown[true].ToArray(), back.ToArray());
    }

    private static IEnumerable<Found?> Errors(TelemetryRecord? telemetry, Calendar calendar)
    {
        return (telemetry?.Errors ?? []).Select(error => (Error: error, Cause: CauseOf(error), Words: WithoutNumbers(error.Text)))
            .GroupBy(each => each.Cause is { } cause ? KeyOf(cause) : $"{TransientIssue.KeyStart}{Shortened(each.Words)}")
            .Select(issue =>
            {
                var cause = issue.First().Cause;
                return Weigh(issue.Key, cause, issue.SelectMany(each => each.Error.Hours), calendar, calendar.ShareOf) is { } found
                    ? found with
                    {
                        Issue = found.Issue with
                        {
                            Origin = cause == IssueCause.BareMixLink ? OriginOf(telemetry!.Refused.FirstOrDefault(refused => refused.Cause == cause)) : null,
                            Errors = issue.GroupBy(each => each.Words).Select(alike => alike.Select(each => each.Error).OrderBy(error => error.Hours.Min(hour => hour.Hour)).ToArray())
                                .Where(alike => alike.Any(error => error.Hours.Any(hour => calendar.WindowOf(hour.Hour) != null)))
                                .OrderByDescending(alike => alike.Sum(error => error.Hours.Sum(hour => hour.Count)))
                                .Select(alike => new AlikeErrorsRecord(NameOf(alike[0].Kind), alike[0].Text, alike.OrderByDescending(error => error.Hours.Sum(hour => hour.Count)).Select(error => PlaceIn(error.Place)).Where(place => place.Length > 0).Distinct().ToArray()))
                                .ToArray()
                        }
                    }
                    : null;
            });
    }

    private static IEnumerable<Found?> Requests(TelemetryRecord? telemetry, Calendar calendar)
    {
        return (telemetry?.Refused ?? []).Where(refused => refused.Cause != IssueCause.BareMixLink).Select(refused => Weigh(refused.Call == null ? KeyOf(refused.Cause) : $"{TransientIssue.KeyStart}{refused.Call}", refused.Cause, refused.Hours, calendar, calendar.ShareOf) is { } found
            ? found with { Issue = found.Issue with { Call = refused.Call, AskedBy = refused.AskedBy, Origin = OriginOf(refused) } }
            : null);
    }

    private static Found? Crashes(IReadOnlyCollection<LastRunRecord> runs, Calendar calendar)
    {
        var crashes = runs.Where(each => each.Run.Broke).GroupBy(each => each.Run.Name)
            .SelectMany(work => work.OrderByDescending(each => each.Run.EndedAt).Where((each, at) => each.Run.Kind == RunKind.OnItsOwn || at >= each.BrokeInARow)).Select(each => each.Run).OrderByDescending(run => run.EndedAt).ToArray();
        return Weigh(KeyOf(IssueCause.CrashedWork), IssueCause.CrashedWork, crashes.Select(run => new HourCountRecord(Calendar.HourOf(run.EndedAt!.Value), 1)), calendar, hour => hour.Count) is { } found
            ? found with { Issue = found.Issue with { Crashes = crashes.Where(run => calendar.WindowOf(Calendar.HourOf(run.EndedAt!.Value)) != null).ToArray() } }
            : null;
    }

    private static Found? Weigh(string key, IssueCause? cause, IEnumerable<HourCountRecord> hours, Calendar calendar, Func<HourCountRecord, double> share)
    {
        var seen = hours.Where(hour => hour.Hour <= calendar.ThisHour).ToArray();
        var recent = seen.Where(hour => calendar.WindowOf(hour.Hour) != null).ToArray();
        if (recent.Length == 0) return null;
        var windows = recent.ToLookup(hour => calendar.WindowOf(hour.Hour)!.Value);
        var days = recent.ToLookup(hour => Calendar.DayOf(hour.Hour));
        var (day, times) = calendar.DaysThatCount.Select(each => (Day: each, Times: TimesItsUsualDay(days, each, share))).FirstOrDefault(each => each.Times >= TimesAsMany && days[each.Day].Sum(hour => hour.Count) >= ManyInADay);
        var state = seen.Min(hour => hour.Hour) > calendar.ThisHour.AddDays(-ThreeDays) ? IssueState.New
            : times > 0 ? IssueState.MoreThanUsual
            : windows.Count >= NearlyEveryDay && cause != IssueCause.RefusedCall ? IssueState.Everyday
            : cause == null && windows.Count <= ThreeDays ? IssueState.Rare
            : IssueState.NowAndThen;
        return new Found(new TransientIssue(key[..Math.Min(key.Length, LongestKey)], cause, state, Enumerable.Range(0, TwoWeeks).Select(day => windows[day].Sum(share)).ToArray(), windows.Count, recent.Min(hour => hour.Hour), recent.Max(hour => hour.Hour), times),
            seen.Select(hour => hour.Hour).Distinct().Order().ToArray(), day);
    }

    private static double TimesItsUsualDay(ILookup<DateOnly, HourCountRecord> days, DateOnly day, Func<HourCountRecord, double> share)
    {
        var earlier = days.Where(each => each.Key < day && each.Key > day.AddDays(-TwoWeeks)).Select(each => each.Sum(share)).Order().ToArray();
        return earlier.Length < EnoughEarlierDays || earlier[earlier.Length / 2] == 0 ? 0 : days[day].Sum(share) / earlier[earlier.Length / 2];
    }

    private static bool StaysAway(PutAwayRecord away, Found? found, DateTimeOffset now)
    {
        if (found == null) return false;
        var wasThatAlready = Calendar.DayOf(away.At) >= found.ItsBusyDay && away.Amount >= TimesAsMany;
        if (found.Issue.State == IssueState.MoreThanUsual && !wasThatAlready) return false;
        var since = new[] { away.At, now - LooksBack }.Max();
        return found.Hours.Where(hour => hour > since).Prepend(since).Append(now).Aggregate((Last: since, Stays: true), (before, hour) => (hour, before.Stays && hour - before.Last < TimeSpan.FromDays(TwoWeeks))).Stays;
    }

    private static bool IsTrouble(IssueCause? cause, IReadOnlyCollection<Trouble> troubles) => cause switch
    {
        IssueCause.OutOfMemory => troubles.Any(trouble => trouble is OutOfMemory),
        IssueCause.SlowDatabase => troubles.Any(trouble => trouble is SlowDatabase),
        IssueCause.SilentPiuGame => troubles.Any(trouble => trouble is SilentPiuGame),
        _ => false
    };

    private static IssueCause? CauseOf(LoggedErrorRecord error)
    {
        var all = $"{error.Kind} {error.Place} {error.Text}";
        return Causes.Where(each => each.Fits.Any(words => all.Contains(words, StringComparison.OrdinalIgnoreCase))).Select(each => (IssueCause?)each.Cause).FirstOrDefault();
    }

    private static IssueOrigin? OriginOf(RefusedRequestsRecord? refused)
    {
        if (refused == null || refused.Countries.Count == 0) return null;
        var (country, count) = refused.Countries.MaxBy(each => each.Value);
        var share = (double)count / refused.Countries.Values.Sum();
        return share >= MostOfThem && country.Length > 0 ? new IssueOrigin(country, share) : null;
    }

    private static string KeyOf(IssueCause cause) => $"{TransientIssue.KeyStart}{cause}";

    private static string Shortened(string words) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(words)))[..LettersOfAKey];

    private static string WithoutNumbers(string text) => ANumber().Replace(AnIdentifier().Replace(text.ReplaceLineEndings("\n").Split('\n')[0].Trim(), AnyId), AnyNumber);

    private static string NameOf(string kind) => ATypesName().Match(kind).Value.Split('.')[^1];

    private static string PlaceIn(string place)
    {
        if (AMethodOfAClass().Match(place) is { Success: true } method) return $"{method.Groups[1].Value}.{method.Groups[2].Value}";
        return string.Join('.', AGeneric().Replace(place, "").Split('.').TakeLast(2));
    }

    [GeneratedRegex(@"\b[0-9a-f]{8}-[0-9a-f-]{27}\b", RegexOptions.IgnoreCase)]
    private static partial Regex AnIdentifier();

    [GeneratedRegex(@"\d+")]
    private static partial Regex ANumber();

    [GeneratedRegex(@"^[\w.]+")]
    private static partial Regex ATypesName();

    [GeneratedRegex(@"(\w+)(?:`\d+)?(?:\+<>c[^+.]*)?\+<+([A-Za-z]+)")]
    private static partial Regex AMethodOfAClass();

    [GeneratedRegex(@"`\d+")]
    private static partial Regex AGeneric();

    private sealed record Found(TransientIssue Issue, IReadOnlyList<DateTimeOffset> Hours, DateOnly ItsBusyDay);

    private sealed class Calendar
    {
        private readonly Dictionary<DateOnly, int> _asked;

        public Calendar(DateTimeOffset now, IReadOnlyDictionary<DateTimeOffset, int> asked)
        {
            ThisHour = HourOf(now);
            _asked = asked.Where(hour => hour.Key <= ThisHour).GroupBy(hour => DayOf(hour.Key)).ToDictionary(day => day.Key, day => day.Sum(hour => hour.Value));
        }

        public DateTimeOffset ThisHour { get; }

        public IEnumerable<DateOnly> DaysThatCount => ThisHour.Hour < HalfADay ? [DayOf(ThisHour), DayOf(ThisHour).AddDays(-1)] : [DayOf(ThisHour)];

        public static DateTimeOffset HourOf(DateTimeOffset at) => new(at.UtcDateTime.Date.AddHours(at.UtcDateTime.Hour), TimeSpan.Zero);

        public static DateOnly DayOf(DateTimeOffset at) => DateOnly.FromDateTime(at.UtcDateTime);

        public int? WindowOf(DateTimeOffset hour) => (int)(ThisHour - hour).TotalHours is var ago && ago >= 0 && ago < TwoWeeks * ADay ? TwoWeeks - 1 - ago / ADay : null;

        public double ShareOf(HourCountRecord hour) => _asked.TryGetValue(DayOf(hour.Hour), out var asked) && asked > 0 ? (double)hour.Count / asked : 0;
    }
}
