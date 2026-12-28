using System.Globalization;
using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps.Words;
using ScoreTracker.Web.Components.Recaps.Year2026.Things;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps;

public sealed class OpenedRecap(RecapEdition edition, SeenRecap seen, IEnumerable<Chart> charts)
{
    private static readonly RecapDeck Nothing = new(Array.Empty<PlainFacts>());

    private readonly IReadOnlyDictionary<(MixEnum Mix, Guid Id), Chart> _charts = charts.ToDictionary(c => (c.Mix, c.Id));
    private readonly Dictionary<Guid, int> _numbers = new();
    private int _ids;

    public static async Task<OpenedRecap> With(IMediator mediator, RecapEdition edition, SeenRecap seen, CancellationToken cancellationToken,
        string? behind = null)
    {
        var charts = new List<Chart>();
        foreach (var mix in seen.MixesOfItsCharts())
            charts.AddRange(await mediator.Send(new GetChartsQuery(mix), cancellationToken));
        return new OpenedRecap(edition, seen, charts) { Behind = behind };
    }

    public string? Behind { get; init; }

    public bool IsWhole => Behind != null;

    public RecapEdition Edition { get; } = edition;

    public RecapDeck Deck { get; } = seen.Deck ?? Nothing;

    public InPlaceOfARecap? InItsPlace { get; } = seen.InItsPlace;

    public string? AsksAgainAs => InItsPlace is null or InPlaceOfARecap.TooLate or InPlaceOfARecap.SatThisOneOut
        ? null
        : InItsPlace.GetType().Name;

    public RecapShared Shared { get; } = seen.Shared;

    public RecapPerson Player { get; } = seen.People[seen.PlayerId];

    public IReadOnlyList<RecapPerson> EverybodySeen { get; } = (seen.Deck ?? Nothing).EverybodyInIt().Distinct()
        .Select(seen.People.GetValueOrDefault).OfType<RecapPerson>().Union(seen.People.Values).ToArray();

    public ThingsOfTheYear Things { get; } =
        new(seen.Deck ?? Nothing, seen.Shared, seen.Summaries.GetValueOrDefault(seen.PlayerId) ?? new RecapSummary(false));

    public IReadOnlyList<RecapPerson> NamesInFirst { get; } = seen.NamesInFirst;

    public IReadOnlyList<RecapPerson> Known { get; } =
        (seen.Deck ?? Nothing).Known().Select(seen.People.GetValueOrDefault).OfType<RecapPerson>().ToArray();

    public bool HasPagesOfTheThings => Deck.Year != null || Deck.TheWholeSet != null || EverybodySeen.Any(person => person != Player);

    public bool IsYours { get; } = seen.IsYours;

    public bool IsPrivate { get; } = seen.IsPrivate;

    public bool IsSeenBySomebodySignedIn { get; } = seen.IsSeenBySomebodySignedIn;

    public DateOnly WorkedOutOn { get; } = seen.WorkedOutOn;

    public bool IsFinal { get; } = seen.IsFinal;

    public RecapWords Words { get; } = new(CultureInfo.CurrentUICulture, edition.From.Year);

    public string Home => $"/Player/{Player.Id}";

    public string Address => $"{Home}/Recap/{Edition.Key}";

    public string AddressOfTheViewers => $"/Recap/{Edition.Key}";

    public string AddressOfThePicture => $"{Address}/Card.png?culture={CultureInfo.CurrentUICulture.Name}";

    public Chart? ChartOn(MixEnum mix, Guid id)
    {
        return _charts.GetValueOrDefault((mix, id));
    }

    public Chart? ChartOn(ScoreOnRise score)
    {
        return ChartOn(score.Mode, score.ChartId);
    }

    public Chart? ChartOnAPad(Guid id)
    {
        return ChartOn(MixEnum.Phoenix2, id) ?? ChartOn(MixEnum.Phoenix, id);
    }

    public RecapPerson? PersonOf(Guid id)
    {
        return seen.People.GetValueOrDefault(id);
    }

    public RecapSummary? SummaryOf(Guid id)
    {
        return seen.Summaries.GetValueOrDefault(id);
    }

    public (Chart Chart, Story Story)? StoryOf(RecapPerson person)
    {
        return SummaryOf(person.Id)?.Stories().Select(story => (Chart: ChartOn(MixEnum.Phoenix2, story.ChartId), Story: story))
            .Where(told => told.Chart != null).Select(told => ((Chart, Story)?)(told.Chart!, told.Story)).FirstOrDefault();
    }

    public Proof? WhatYouDid(Thing thing)
    {
        return (Deck.TheWholeSet?.WhatYouDid ?? []).FirstOrDefault(proof => Things.Of(proof) == thing);
    }

    public Proof? WhatTheyDid(RecapPerson person, Thing thing)
    {
        if (SummaryOf(person.Id) is not { } summary) return null;

        return (thing.Achievement is { } achievement ? summary.Achievements.GetValueOrDefault(achievement)?.ProofOf(achievement) : null)
            ?? summary.WhatNumbersDontTell.FirstOrDefault(proof => Things.Of(proof) == thing);
    }

    public IEnumerable<RecapPerson> KnownWith(Thing thing)
    {
        return Known.Where(person => SummaryOf(person.Id) is { } summary && thing.IsHeldBy(summary));
    }

    public IEnumerable<RecapPerson> EverybodyWith(Thing thing)
    {
        return EverybodySeen.Where(person => SummaryOf(person.Id) is { } summary && thing.IsHeldBy(summary))
            .OrderBy(person => person.Name, StringComparer.OrdinalIgnoreCase);
    }

    public int NumberOf(RecapPerson person)
    {
        if (_numbers.Count == 0)
            foreach (var one in EverybodySeen.Prepend(Player))
                _numbers.TryAdd(one.Id, _numbers.Count);
        return _numbers[person.Id];
    }

    public string NameOfCommunity(Guid id)
    {
        return seen.Communities[id];
    }

    public string NewId()
    {
        return $"rc-{Behind}{++_ids}";
    }
}
