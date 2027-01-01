namespace ScoreTracker.Components;

[Says("One part. It’s always one link.")]
public sealed record MapPart(
    [property: Says("What a `MapTie` calls it. It stays the same part as long as it has the same one.")] string Id,
    [property: Says("Its name.")] string Name,
    [property: Says("In front of the name.")] IconName Icon,
    [property: Says("Where a press leads: all of this part.")] string Href)
{
    private static readonly Condition[] Worst = [Condition.Broken, Condition.NeedsALook, Condition.AtItsHour, Condition.GoesOn];

    [Says("What’s in it, in a few words: “Tickets, refunds”.")]
    public string? Holds { get; init; }

    [Says("What’s new in it, the worst first. Three show. The worst of them colors the part.")]
    public IReadOnlyList<MapNews> News { get; init; } = [];

    [Says("The cause takes it with it. Say in its news what that means for it.")]
    public bool Taken { get; init; }

    internal Condition Condition => Worst.FirstOrDefault(each => News.Any(news => news.Condition == each));
}
