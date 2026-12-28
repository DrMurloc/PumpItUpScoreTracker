using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Randomizer.Contracts;

namespace ScoreTracker.Randomizer.Domain
{
    internal static class DrawWithPlan
    {
        public static DrawDto Of(DrawDto draw, DrawPlan plan, IReadOnlyList<Pile> piles)
        {
            var room = piles.OrderBy(pile => pile.Charts.Count)
                .Select(pile => (Pile: pile, Charts: pile.Charts.ToDictionary(chart => chart.Id), Cards: new List<FilterLevel>()))
                .ToArray();
            return draw with
            {
                Plan = plan, Cards = draw.Cards.OrderBy(card => card.Order).Select(card => card with
                {
                    Bucket = BucketFor(card.ChartId)
                }).ToArray()
            };

            int? BucketFor(Guid chartId)
            {
                foreach (var (pile, charts, cards) in room)
                {
                    if (cards.Count == pile.Bucket.Cards || !charts.TryGetValue(chartId, out var chart)) continue;
                    var level = Pile.LevelOf(chart);
                    if (pile.Bucket.OneEach && cards.Contains(level)) continue;
                    cards.Add(level);
                    return pile.Bucket.Number;
                }

                return null;
            }
        }
    }
}
