using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Recaps.Year2026.Things;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Groups;

public sealed class PersonsPage
{
    public PersonsPage(OpenedRecap recap, RecapPerson person)
    {
        var theirs = recap.SummaryOf(person.Id) ?? new RecapSummary(false);
        var held = recap.Things.BadgesAndAchievementsOf(theirs).ToLookup(thing => thing.IsYours);
        Person = person;
        IsThePlayer = person == recap.Player;
        Type = theirs.Type;
        Kinds = recap.Things.TypeAndYearOf(theirs).ToArray();
        InCommon = held[true].ToArray();
        Community = recap.Deck.Community is { } community && (IsThePlayer || community.Others.Any(other => other.Id == person.Id))
            ? recap.NameOfCommunity(community.CommunityId)
            : null;
        if (IsThePlayer) return;

        TheirsAlone = held[false].ToArray();
        Story = recap.StoryOf(person);
    }

    public RecapPerson Person { get; }

    public bool IsThePlayer { get; }

    public PlayerType2026? Type { get; }

    public IReadOnlyList<Thing> Kinds { get; }

    public IReadOnlyList<Thing> InCommon { get; }

    public IReadOnlyList<Thing> TheirsAlone { get; } = Array.Empty<Thing>();

    public string? Community { get; }

    public (Chart Chart, Story Story)? Story { get; }

    public IEnumerable<Thing> Things => InCommon.Concat(TheirsAlone);
}
