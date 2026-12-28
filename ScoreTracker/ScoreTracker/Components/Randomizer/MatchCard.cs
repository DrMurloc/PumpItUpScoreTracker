using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed record MatchCard(Guid Id, Chart Chart, int Number, DrawCardState State)
{
    public static IReadOnlyList<MatchCard> Of(IEnumerable<(Guid Id, Guid ChartId, DrawCardState State)> cards, IReadOnlyDictionary<Guid, Chart> charts)
    {
        return cards.Where(card => charts.ContainsKey(card.ChartId)).Select((card, at) => new MatchCard(card.Id, charts[card.ChartId], at + 1, card.State)).ToArray();
    }
}
