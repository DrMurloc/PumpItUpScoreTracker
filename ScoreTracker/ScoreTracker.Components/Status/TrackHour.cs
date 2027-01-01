namespace ScoreTracker.Components;

[Says("One of the hours, in words.")]
public sealed record TrackHour(
    [property: Says("The hour: “24 Dec, 9 AM to 10 AM”.")] string Name,
    [property: Says("What it held, a few words each: “16 timeouts”, “restarted 9:47 AM”. An hour nobody knows about says that.")] IReadOnlyList<string> Held)
{
    [Says("Its name on the line of time, short: “8 AM”. Every fourth hour is enough, and on a phone every second of those shows.")]
    public string? Tick { get; init; }
}
