namespace ScoreTracker.Components;

[Says("One moment.")]
public sealed record HourMark([property: Says("When it was. One outside the hours isn’t drawn.")] DateTimeOffset At)
{
    [Says("Beside it, where there’s room: “10:20 PM”. The words of its hour have it too, or a phone never shows it.")]
    public string? Words { get; init; }
}
