using System.Globalization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Words;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps;

public sealed class OpenedRecap(RecapEdition edition, SeenRecap seen, RecapDeck deck, IEnumerable<Chart> charts)
{
    private readonly IReadOnlyDictionary<Guid, Chart> _charts = charts.ToDictionary(c => c.Id);
    private int _ids;

    public RecapEdition Edition { get; } = edition;

    public RecapDeck Deck { get; } = deck;

    public RecapPerson Player { get; } = seen.People[seen.PlayerId];

    public bool IsYours { get; } = seen.IsYours;

    public DateOnly WorkedOutOn { get; } = seen.WorkedOutOn;

    public bool IsFinal { get; } = seen.IsFinal;

    public RecapWords Words { get; } = new(CultureInfo.CurrentUICulture, edition.From.Year);

    public string Home => $"/Player/{Player.Id}";

    public string Address => $"{Home}/Recap/{Edition.Key}";

    public Chart? ChartOf(Guid id)
    {
        return _charts.GetValueOrDefault(id);
    }

    public RecapPerson? PersonOf(Guid id)
    {
        return seen.People.GetValueOrDefault(id);
    }

    public string NewId()
    {
        return $"rc-{++_ids}";
    }
}
