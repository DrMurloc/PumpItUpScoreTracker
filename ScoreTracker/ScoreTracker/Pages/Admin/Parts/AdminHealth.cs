using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Components;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public sealed class AdminHealth
{
    private const int ADay = 24;

    private readonly DateTimeOffset _now;
    private readonly IReadOnlyCollection<ToolHealthRecord> _tools;
    private readonly HealthRecord _health;

    public AdminHealth(DateTimeOffset now, AzureAnswer azure, IReadOnlyCollection<LastRunRecord> broken, IReadOnlyCollection<ToolHealthRecord> tools, IReadOnlyCollection<PutAwayRecord> putAway)
    {
        (_now, Azure, _tools) = (now, azure, tools);
        _health = TroubleRules.Weigh(now, azure.Telemetry, broken, tools.Select(LossOf).ToArray(), putAway);
    }

    public AzureAnswer Azure { get; }

    public IReadOnlyList<Trouble> Troubles => _health.Troubles;

    public IReadOnlyList<LosingTool> PutAway => _health.PutAway;

    public IReadOnlyList<string> NoLongerPutAway => _health.NoLongerPutAway;

    public Trouble? FirstRed => Troubles.FirstOrDefault(trouble => trouble.IsRed);

    public SlowDatabase? Database => Troubles.OfType<SlowDatabase>().FirstOrDefault();

    public SilentPiuGame? PiuGame => Troubles.OfType<SilentPiuGame>().FirstOrDefault();

    public Condition TheSite => ConditionOf(Troubles.Where(each => each is OutOfMemory or SlowDatabase or SlowPages));

    public IEnumerable<Trouble> ThatReach(AdminPart part) => Troubles.Where(trouble => trouble switch
    {
        OutOfMemory or SlowPages => part == AdminParts.Site,
        SlowDatabase slow => part == AdminParts.Site || slow.Crashes.Any(crash => AdminParts.WhereItRuns(crash.Run.Name)?.Part == part),
        SilentPiuGame => NeedsPiuGame(part),
        CrashedWork crash => AdminParts.WhereItRuns(crash.Last.Run.Name)?.Part == part,
        LosingTool => part == AdminParts.Tools,
        _ => false
    });

    public bool CanTell(AdminPart part) => Azure.Telemetry != null || (part != AdminParts.Site && !NeedsPiuGame(part));

    public static Condition ConditionOf(IEnumerable<Trouble> troubles)
    {
        var all = troubles.ToArray();
        return all.Length == 0 ? Condition.Plain : all.Any(trouble => trouble.IsRed) ? Condition.Broken : Condition.NeedsALook;
    }

    public bool LosesSessions(LosingTool losing) => _tools.Any(tool => tool.Id == losing.Tool.Id && tool.Mode == WebhookMode.PiuGameSession);

    public bool IsTooSlow(LosingTool losing)
    {
        var days = _tools.Where(tool => tool.Id == losing.Tool.Id).SelectMany(tool => tool.Days).TakeLast(ToolLossRecord.AWeek).ToArray();
        return 2 * days.Sum(day => day.TimedOut) >= days.Sum(day => day.Lost);
    }

    public (Condition Condition, string Words) Says(OutsideServer server, ImportsTodayRecord? imports = null)
    {
        if (server.Id == WhatHangs.ToolServers)
        {
            var (losing, today) = (Troubles.OfType<LosingTool>().ToArray(), DateOnly.FromDateTime(_now.UtcDateTime));
            var all = losing.Length + PutAway.Count;
            return all == 0 ? (Condition.Plain, "All take it") : (ConditionOf(losing), $"{all} of {_tools.Count(tool => LossOf(tool).WeekUntil(today).Sent > 0)} too slow");
        }

        if (server.Measured is not { } measured) return (Condition.Plain, "Not measured");
        if (!Azure.HasCome) return (Condition.Plain, "Asking Azure");
        if (Azure.Telemetry is not { } telemetry)
            return (Condition.Plain, measured == RemoteServer.PiuGame && imports != null ? $"{imports.FailedOnPiuGame} of {imports.Ended} {(imports.Ended == 1 ? "import" : "imports")} failed on it" : "Can’t tell");

        var day = telemetry.LastHours(measured, _now, ADay);
        var (calls, failed) = (day.Sum(hour => hour.Calls), day.Sum(hour => hour.Failed));
        if (calls == 0) return (Condition.Plain, "Can’t tell");
        if (measured == RemoteServer.PiuGamePhoenix) return (Condition.Plain, failed == 0 ? "Answers" : $"{((double)failed / calls).Fails()}, as ever");
        return TroubleRules.LastHourOf(telemetry, measured, _now) is { } last && TroubleRules.IsFailing(last)
            ? (measured == RemoteServer.PiuGame ? Condition.Broken : Condition.NeedsALook, last.FailedShare.Fails())
            : (Condition.Plain, "Answers");
    }

    private static bool NeedsPiuGame(AdminPart part) => WhatHangs.TakenBy(WhatHangs.PiuGame).Any(each => each.To == part.Id && each.How != Stop.GoesOn);

    private static ToolLossRecord LossOf(ToolHealthRecord tool) => new(tool.Id, tool.Name, tool.Days.Select(day => new LossDayRecord(day.Day, day.Sent, day.Lost)).ToArray());
}
