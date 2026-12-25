namespace ScoreTracker.Components;

[Says("Your place on one chart among all your peers, and in each group of them. `PeerStanding.OnItsWay` while it’s still being counted.")]
public sealed record PeerStanding(
    [property: Says("How many peers you have.")] int Peers,
    [property: Says("How many of them have passed the chart.")] int Passed,
    [property: Says("How many of those have more than you.")] int Ahead,
    [property: Says("One for each group you picked, in the order they’re shown.")] IReadOnlyList<PeerBoard> Boards)
{
    public static readonly PeerStanding OnItsWay = new(0, 0, 0, []);

    [Says("How many tried it and broke.")]
    public int Broke { get; init; }

    [Says("How many have a Perfect Game. When you have one too, everyone with one is first.")]
    public int PerfectGames { get; init; }

    [Says("The day the official boards were read, when passes of theirs count here.")]
    public DateTimeOffset? OfficialAsOf { get; init; }

    internal int? Place => Passed > 0 ? Ahead + 1 : null;

    internal int Of => Passed + 1;

    internal int NotPassed => Peers - Passed;
}

[Says("One group of them. A press on its line hands it to `OnOpenBoard`.")]
public sealed record PeerBoard(
    [property: Says("`Rivals`, `Community`, `Country`, `World`, `CompetitiveLevel` or `Pumbility`: the sign before its name.")] PeerGroup Group,
    [property: Says("“NorCal Pump”.")] string Name,
    [property: Says("How many are in it, without you.")] int Peers,
    [property: Says("How many of them have passed the chart.")] int Passed,
    [property: Says("How many of those have more than you.")] int Ahead)
{
    [Says("How many of the passes are from the official boards.")]
    public int FromOfficialBoards { get; init; }

    internal int NotPassed => Peers - Passed;
}

public enum PeerGroup
{
    Rivals,
    Community,
    Country,
    World,
    CompetitiveLevel,
    Pumbility
}
