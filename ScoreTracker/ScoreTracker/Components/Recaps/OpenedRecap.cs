using System.Globalization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps.Words;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps;

public sealed class OpenedRecap(RecapEdition edition, SeenRecap seen, RecapDeck deck, IEnumerable<Chart> charts)
{
    private readonly IReadOnlyDictionary<(MixEnum Mix, Guid Id), Chart> _charts = charts.ToDictionary(c => (c.Mix, c.Id));
    private int _ids;

    public RecapEdition Edition { get; } = edition;

    public RecapDeck Deck { get; } = deck;

    public RecapShared Shared { get; } = seen.Shared;

    public RecapPerson Player { get; } = seen.People[seen.PlayerId];

    public IReadOnlyList<RecapPerson> EverybodySeen { get; } = deck.EverybodyInIt().Distinct()
        .Select(seen.People.GetValueOrDefault).OfType<RecapPerson>().Union(seen.People.Values).ToArray();

    public bool IsYours { get; } = seen.IsYours;

    public DateOnly WorkedOutOn { get; } = seen.WorkedOutOn;

    public bool IsFinal { get; } = seen.IsFinal;

    public RecapWords Words { get; } = new(CultureInfo.CurrentUICulture, edition.From.Year);

    public string Home => $"/Player/{Player.Id}";

    public string Address => $"{Home}/Recap/{Edition.Key}";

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

    public string? NameOfCommunity(Guid id)
    {
        return seen.Communities.GetValueOrDefault(id);
    }

    public string NewId()
    {
        return $"rc-{++_ids}";
    }
}
