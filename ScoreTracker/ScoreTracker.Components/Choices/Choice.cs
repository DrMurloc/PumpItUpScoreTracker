using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

[Says("One answer. `Segmented`, `ChoiceChips`, `ChoiceCards`, `RadioList` and `Select` take a list of them, a `ListBar` its orders, and each draws what it has a place for.")]
public sealed record Choice<T>([property: Says("What’s picked.")] T Value, [property: Says("Its words.")] string Words)
{
    [Says("What it means, in one sentence: under a card’s words, and a quiet second line in a list.")]
    public string? Note { get; init; }

    [Says("How many are behind it.")]
    public int? Count { get; init; }

    [Says("A number of its own: `17,737.55`. Over the word in a `Segmented`, in front of it in `StatPicks`.")]
    public string? Figure { get; init; }

    [Says("In front of the words.")]
    public IconName? Icon { get; init; }

    [Says("A real picture of it. A chip shows it in place of the words, which are still read aloud.")]
    public RenderFragment? Picture { get; init; }

    [Says("A dot in the color of this kind of badge, in front of a chip’s words.")]
    public SkillKind Dot { get; init; }

    [Says("The name it stands under, with the others of it.")]
    public string? Group { get; init; }

    [Says("It can’t be picked. It stays where it is.")]
    public bool Disabled { get; init; }

    [Says("Why it can’t be picked. It’s printed.")]
    public string? Why { get; init; }

    [Says("How a list runs when the order goes down: “hardest first”. For a `ListBar`. An order that says neither this nor `Up` is “highest first” and “lowest first”.")]
    public string? Down { get; init; }

    [Says("The same turned round: “easiest first”. An order that says only one of the two goes one way.")]
    public string? Up { get; init; }

    [Says("It starts with `Up`, as names do: “A to Z”.")]
    public bool StartsUp { get; init; }

    [Says("In a `Segmented`: its icon alone. The words show under a mouse, and are read aloud.")]
    public bool ShowsOnlyItsIcon { get; init; }
}
