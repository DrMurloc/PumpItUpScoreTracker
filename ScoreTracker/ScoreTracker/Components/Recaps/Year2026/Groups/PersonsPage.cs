using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Groups;

public sealed class PersonsPage
{
    private const int MuchInCommon = 11;

    public PersonsPage(OpenedRecap recap, RecapPerson person)
    {
        var theirs = recap.SummaryOf(person.Id) ?? new RecapSummary(false);
        var yours = recap.SummaryOf(recap.Player.Id) ?? new RecapSummary(false);
        var held = ThingHeld.By(theirs, yours, recap.Shared).ToLookup(thing => thing.IsYoursToo);
        Person = person;
        Type = theirs.Type;
        Kinds = KindOfPlayer.Of(theirs, yours).ToArray();
        InCommon = held[true].ToArray();
        TheirsAlone = held[false].Take(InCommon.Count > MuchInCommon ? 6 : 10).ToArray();
        MoreOfTheirs = held[false].Count() - TheirsAlone.Count;
        Community = recap.Deck.Community is { } community && community.Others.Any(other => other.Id == person.Id)
            ? recap.NameOfCommunity(community.CommunityId)
            : null;
        Story = theirs.Stories().Select(story => (Chart: recap.ChartOn(MixEnum.Phoenix2, story.ChartId), Story: story))
            .Where(told => told.Chart != null).Select(told => ((Chart, Story)?)(told.Chart!, told.Story)).FirstOrDefault();
    }

    public RecapPerson Person { get; }

    public PlayerType2026? Type { get; }

    public IReadOnlyList<KindOfPlayer> Kinds { get; }

    public IReadOnlyList<ThingHeld> InCommon { get; }

    public IReadOnlyList<ThingHeld> TheirsAlone { get; }

    public int MoreOfTheirs { get; }

    public string? Community { get; }

    public (Chart Chart, Story Story)? Story { get; }

    public IEnumerable<ThingHeld> Things => InCommon.Concat(TheirsAlone);
}
