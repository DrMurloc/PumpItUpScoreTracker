using ScoreTracker.CommunityTools.Contracts;

namespace ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;

public sealed class WhatRan
{
    private const int DaysShown = 14;
    private const int AnsweredThatCount = 10;

    private readonly IReadOnlyList<ToolActivityRecord> _activity;
    private readonly DateTimeOffset _now;

    public WhatRan(IReadOnlyList<ToolActivityRecord> activity, DateTimeOffset now)
    {
        (_activity, _now) = (activity, now);
        Deliveries = activity.Where(IsDelivery).ToArray();
        LastAnswered = Deliveries.Where(d => !d.IsWaiting).Take(AnsweredThatCount).ToArray();
        LastFailed = LastAnswered.Where(HasFailed).ToArray();

        var today = DayOf(now);
        var firstWhole = activity.Count < ToolPageRecord.MostActivity ? DateOnly.MinValue : DayOf(activity[^1].OccurredAt).AddDays(1);
        if (firstWhole > today) firstWhole = today;
        var byDay = activity.ToLookup(line => DayOf(line.OccurredAt));
        Days = Enumerable.Range(1 - DaysShown, DaysShown).Select(back => today.AddDays(back))
            .Select(day => day < firstWhole ? new DayThatRan(day, false) : Whole(day, byDay[day].ToArray())).ToArray();
        WholeDays = Days.Where(day => day.IsWhole).ToArray();
    }

    public IReadOnlyList<DayThatRan> Days { get; }

    public IReadOnlyList<DayThatRan> WholeDays { get; }

    public IReadOnlyList<ToolActivityRecord> Deliveries { get; }

    public IReadOnlyList<ToolActivityRecord> LastAnswered { get; }

    public IReadOnlyList<ToolActivityRecord> LastFailed { get; }

    public bool IsBroken => LastAnswered.Count > 0 && HasFailed(LastAnswered[0]);

    public static bool HasFailed(ToolActivityRecord line) => !line.IsWaiting && line.Kind
        is ToolActivityKind.DeliveryTimedOut or ToolActivityKind.DeliveryRejected or ToolActivityKind.DeliveryUnreachable;

    public int FailedWithin(TimeSpan time) => Deliveries.Count(d => HasFailed(d) && _now - d.OccurredAt < time);

    public int TurnedAwayWithin(TimeSpan time, ApiKeyRecord? key = null) => _activity
        .Where(line => line.Kind == ToolActivityKind.RateLimited && _now - line.OccurredAt < time)
        .Where(line => key == null || IsOf(key, line)).Sum(line => line.Count);

    public IReadOnlyList<int> CallsOf(ApiKeyRecord key)
    {
        var calls = _activity.Where(line => line.Kind == ToolActivityKind.KeyUsed && IsOf(key, line)).ToLookup(line => DayOf(line.OccurredAt), line => line.Count);
        return Days.Select(day => day.IsWhole ? calls[day.Day].Sum() : 0).ToArray();
    }

    private static bool IsOf(ApiKeyRecord key, ToolActivityRecord line) => line.Detail == key.Name && line.OccurredAt >= key.CreatedAt;

    private static bool IsDelivery(ToolActivityRecord line) => line.Kind
        is ToolActivityKind.DeliverySucceeded or ToolActivityKind.DeliveryTimedOut or ToolActivityKind.DeliveryRejected or ToolActivityKind.DeliveryUnreachable;

    private static DateOnly DayOf(DateTimeOffset at) => DateOnly.FromDateTime(at.UtcDateTime);

    private static DayThatRan Whole(DateOnly day, IReadOnlyCollection<ToolActivityRecord> lines) => new(day, true)
    {
        Calls = lines.Where(line => line.Kind == ToolActivityKind.KeyUsed).GroupBy(line => line.Detail ?? "").ToDictionary(key => key.Key, key => key.Sum(line => line.Count)),
        TurnedAway = lines.Where(line => line.Kind is ToolActivityKind.RateLimited or ToolActivityKind.KeyExpired).Sum(line => line.Count),
        Delivered = lines.Count(line => line.Kind == ToolActivityKind.DeliverySucceeded),
        Failed = lines.Count(HasFailed),
        Clicks = lines.Where(line => line.Kind == ToolActivityKind.DirectoryClicked).Sum(line => line.Count)
    };
}
