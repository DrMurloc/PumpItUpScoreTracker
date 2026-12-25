using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

[Says("Card, tile, row and list all take it, so they can’t disagree.")]
public sealed record ChartItem([property: Says("Which chart.")] Chart Chart, [property: Says("Whose bubble, grades and scores.")] MixEnum Mix)
{
    [Says("The score, or where a play stopped. Empty says “Not played”.")]
    public ScoreEntry? Score { get; init; }

    [Says("Off in a list that isn’t about scores: what’s popular, what a mix changed, a draw. Then nothing says “Not played”.")]
    public bool ShowScore { get; init; } = true;

    [Says("Your place among your peers: the color of the number, and what a press explains.")]
    public PeerStanding? Standing { get; init; }

    [Says("What’s true about you. The part shows the first of them in the enum’s order.")]
    public IReadOnlyCollection<ChartState> Yours { get; init; } = [];

    [Says("Whose score it is, when it isn’t yours. Then there’s no border.")]
    public PlayerCard? ScoreOf { get; init; }

    [Says("The number at the end of the score’s line. Its box is hollow while the chart isn’t in your top 50.")]
    public string? Value { get; init; }

    [Says("The quiet line: what the list is sorted by, or the score that earns a gain.")]
    public string? Note { get; init; }

    [Says("Every badge it should show, core ones first. A card never cuts them: which are worth showing is decided where they’re made.")]
    public IReadOnlyList<Skill> Skills { get; init; } = [];

    [Says("The light around its bubble, on Phoenix 2.")]
    public BubbleGlow Glow { get; init; }

    [Says("The outline and the check.")]
    public bool Picked { get; init; }

    [Says("Grey: it doesn’t count here.")]
    public bool Off { get; init; }

    internal InAList? List { get; init; }

    internal bool IsToDo => Yours.Contains(ChartState.ToDo);

    internal bool IsTheirs => ScoreOf != null;

    internal bool HasPeerColor => this is { ShowScore: true, IsTheirs: false, Off: false, Standing.Place: not null, Score: { Number: not null, Result.IsBroken: false } } && !Mix.UsesLegacyScoring();

    internal bool IsHollow => Value is { } value && !value.StartsWith('+') && ShowScore && Score != null && !IsTheirs && Yours.Any(state => state > ChartState.Top50) && !Yours.Contains(ChartState.Top50);
}
