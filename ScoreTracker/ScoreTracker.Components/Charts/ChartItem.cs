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

    [Says("The quiet line: what the list is sorted by, or the score that earns a gain. On a card with `ShowCredits` it stands beside the score.")]
    public string? Note { get; init; }

    [Says("Every badge it should show, core ones first. A card never cuts them: which are worth showing is decided where they’re made.")]
    public IReadOnlyList<Skill> Skills { get; init; } = [];

    [Says("On a card, under the song’s name: its artist, and under that the step artist with the BPM at the end. What nobody knows is left out. In a row, both names behind the note: “NATO · EXC”.")]
    public bool ShowCredits { get; init; }

    [Says("Lights that BPM, and says “BPM unknown” where nobody knows it: the list is sorted by it. Then the `Note` needn’t say it again.")]
    public bool IsSortedByBpm { get; init; }

    [Says("The mix it first came out on: “New” when that’s this one, or else “From Prime 2”. In a card’s corner, unless the page has something there, and behind the name of a row. With it, or with a `Trail`, the cut stands behind the song’s name: “Paradoxx Remix”, and a score without a `Standing` has its grade’s color.")]
    public MixEnum? Debut { get; init; }

    [Says("Every mix it was on, for a list over several of them: the small line at the foot of a card and a tile, and in a row. A card has it in place of its foot, so its buttons are on the picture. Without a score it says your newest from another mix.")]
    public IReadOnlyList<TrailStop>? Trail { get; init; }

    [Says("Where that line leads: the song’s page.")]
    public string? SongHref { get; init; }

    [Says("Says the mix by name. For a list over several mixes, where this one isn’t the reader’s.")]
    public bool NamesItsMix { get; init; }

    [Says("The outline and the check.")]
    public bool Picked { get; init; }

    [Says("Grey: it doesn’t count here.")]
    public bool Off { get; init; }

    internal InAList? List { get; init; }

    internal TrailStop? Elsewhere => this is { ShowScore: true, Score: null, IsTheirs: false } ? Trail?.Where(stop => stop.Best != null && stop.Mix != Mix).MaxBy(stop => stop.Mix.DisplayOrder()) : null;

    internal bool IsOneOfManyMixes => Trail != null || Debut != null;

    internal bool IsToDo => Yours.Contains(ChartState.ToDo);

    internal bool IsTheirs => ScoreOf != null;

    internal bool HasPeerColor => this is { ShowScore: true, IsTheirs: false, Off: false, Standing.Place: not null, Score: { Number: not null, Result.IsBroken: false } } && !Mix.UsesLegacyScoring();

    internal bool IsHollow => Value is { } value && !value.StartsWith('+') && ShowScore && Score != null && !IsTheirs && Yours.Any(state => state > ChartState.Top50) && !Yours.Contains(ChartState.Top50);
}
