using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class Deck2026
{
    private const int FailsOfAGrudge = 5;

    public static RecapDeck Of(TheirYear year, WhoTheyAre who, IReadOnlyDictionary<Achievement2026, Deed> achievements,
        RecapSummary summary, IReadOnlyList<PlainFacts> facts, Others others)
    {
        var everybody = others.Everybody;
        var people = new PeopleTheyKnow(year.Year, others);
        var isNew = TheStart.IsNew(year.Year.Player);
        var deck = new RecapDeck(facts)
        {
            Cover = isNew ? null : TheStart.Cover(year, who.What, everybody.There.Edition),
            Hello = isNew ? Welcome.Hello(year, who.What) : null,
            NameGotHereFirst = isNew ? Welcome.NameGotHereFirst(year) : null,
            Brought = isNew ? Welcome.Brought(year) : null,
            Goodbye = TheStart.Goodbye(year),
            Numbers = TheYearInNumbers.Of(year, who.What, isNew, everybody),
            Year = new YearSlide(who.What, everybody.PlayersOfEachKind(year.Year, who.What.Kind),
                people.ClosestFirst.Where(person => everybody.YearOf(person) == who.What.Kind).ToArray()),
            Rise = OnRise.Of(year, who.What, others),
            OlderMixes = OlderPumps.Of(year),
            Flag = TheirGroups.Flag(year.Year, people, others),
            Community = TheirGroups.Community(year, people, who.Type, everybody),
            Known = people.ClosestFirst,
            KnownFrom = people.Communities.ToDictionary(community => community.Id,
                community => (IReadOnlyList<Guid>)community.Others.Select(member => member.Person).ToArray())
        };
        if (!year.IsOnPhoenix2) return OneGameAlone.Of(deck, year, isNew, others);

        var ahead = isNew || !year.Year.HasFiftyPlays
            ? AheadOfTheMost.WorthASlide(year.Phoenix2, others.BestPassesOn(year.Phoenix2), isNew)
            : null;
        var coOps = TheirCoOps.Of(year);
        var grudge = who.What.Kind != KindOfYear2026.TheGrudgeMatch && year.MostFailed is { Fails: >= FailsOfAGrudge } siege
            ? new GrudgeSlide(siege.Chart.Id, siege.Passes)
            : null;
        var told = new Told { HasTheirCoOps = coOps != null, HasTheirPlaceInTheWorld = deck.NameGotHereFirst != null };
        var lines = new Lines(year, who.Type, who.What, achievements, others);
        if (ahead != null) told.Add(year.Phoenix2.PassedCharts[ahead.Score.ChartId].Chart.Song);
        if (grudge != null || who.What.Kind == KindOfYear2026.TheGrudgeMatch) told.Add(year.MostFailed!.Chart.Song);
        if (who.Type?.Behind is { } badge) told.Badges.Add(badge);

        var type = who.Type == null ? null : TheirType.Slide(year, who.Type, people, everybody);
        if (type?.Habits is [{ Proof: BadgeProof.FanClubPresident fan }, ..]) told.AddArtist(fan.Artist);

        var card = new TheCard(lines, told).PutTogether();
        var more = new TheDoors(lines, told).Open();
        return deck with
        {
            Ahead = ahead,
            Type = type,
            Early = who.Type == null ? new EarlySlide() : null,
            Grudge = grudge,
            CoOps = coOps,
            Card = card,
            More = more,
            InTheWorld = TheirWorld.BehindWhatIsTold(card, more, lines, people),
            TheWholeSet = TheWholeSet.Of(year.Year, achievements, summary, everybody)
        };
    }
}
