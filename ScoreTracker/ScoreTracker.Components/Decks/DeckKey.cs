using System.Globalization;
using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

[Says("One chart of a deck, and what the page knows about it. WeekDeck, ActivityLine and SwipeBoards take the same list.")]
public sealed record DeckKey(
    [property: Says("What the page calls it, such as “s21”. It’s what `Open` holds, and no other key in the deck has it.")] string Id,
    [property: Says("Its picture, its bubble and its name.")] Chart Chart)
{
    [Says("How many are on it, of the group that’s picked. Nobody is a dark jacket with a 0.")]
    public int Players { get; init; }

    [Says("“#7” in your blue, and a blue edge. On the open one it says “You #7”.")]
    public int? YourPlace { get; init; }

    [Says("`Rival` or `Community`: the closest of the people you know on it.")]
    public PlayerMark Sign { get; init; }

    [Says("Your country, where nobody closer is on it.")]
    public string? Country { get; init; }

    [Says("The address of that country’s flag.")]
    public string? Flag { get; init; }

    [Says("What the next place takes, or where your best would stand: “4,848 to #6”. In a dialog it’s under the name, beside a board it’s in the tip.")]
    public string? Hint { get; init; }

    [Says("Nobody from the group that’s picked is on it. A swipe, the bars and the arrow keys pass it by, and a press opens it.")]
    public bool Off { get; init; }

    [Says("The Daily Step. It’s called that in place of its song, and has the last line of the ladder.")]
    public bool Daily { get; init; }

    [Says("The same key as each group has it, by the group’s `Id`: other numbers, another sign, or off. See `Groups` on WeekDeck.")]
    public IReadOnlyDictionary<string, DeckKey> InGroups { get; init; } = new Dictionary<string, DeckKey>();

    internal DeckKey In(PlayerGroup? group) => group == null ? this : InGroups.GetValueOrDefault(group.Id, this);

    internal string NameIn(IStringLocalizer l) => Daily ? l["Daily Step"] : Chart.Song.Name;

    internal string PlayersIn(IStringLocalizer l) => Players == 1 ? l["Leaderboards: 1 player"] : l["Leaderboards: {0} players", Number];

    internal string Number => Players.ToString("N0", CultureInfo.CurrentCulture);

    internal string Aloud(MixEnum mix, string? group, IStringLocalizer l)
    {
        string whose = Off && group != null ? l["{0}: nobody yet", group] : Players == 0 ? l["nobody yet"] : PlayersIn(l);
        string? place = YourPlace == null ? null : l["you’re #{0}", YourPlace];
        string? closest = Sign switch
        {
            PlayerMark.Rival or PlayerMark.Both => l["a rival is on it"],
            PlayerMark.Community => l["somebody from your communities is on it"],
            _ => Country == null ? null : l["somebody from {0} is on it", Country]
        };
        return string.Join(", ", new[] { Daily ? NameIn(l) : null, Chart.Song.Name.ToString(), Bubble.Of(Chart, mix).Aloud(l), whose, place, closest, Hint }.OfType<string>());
    }
}
