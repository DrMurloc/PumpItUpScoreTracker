using System.Globalization;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

[Says("One of the month’s boards, and where you stand on it.")]
public sealed record MonthKey(
    [property: Says("What the page calls it, such as “singles”. It’s what `Open` holds.")] string Id,
    [property: Says("Its name on the key: “Singles”.")] string Name)
{
    [Says("How many are on it.")]
    public int Players { get; init; }

    [Says("“You #8”, in your blue. Not on it: a dash.")]
    public int? YourPlace { get; init; }

    [Says("Who has first place. Without anybody it says “Nobody yet”.")]
    public string? Leader { get; init; }

    [Says("The same key as each group has it, by the group’s `Id`: its players, your place among them, and who leads them. See `Groups` on MonthDeck.")]
    public IReadOnlyDictionary<string, MonthKey> InGroups { get; init; } = new Dictionary<string, MonthKey>();

    internal MonthKey In(PlayerGroup? group) => group == null ? this : InGroups.GetValueOrDefault(group.Id, this);

    internal string Number => Players.ToString("N0", CultureInfo.CurrentCulture);

    internal string Aloud(IStringLocalizer l)
    {
        string where = YourPlace is { } place ? l["you’re #{0} of {1}", place, Number] : Players == 1 ? l["Leaderboards: 1 player"] : l["Leaderboards: {0} players", Number];
        return string.Join(", ", new[] { Name, where, Leader == null ? null : l["{0} leads", Leader].Value }.OfType<string>());
    }
}
