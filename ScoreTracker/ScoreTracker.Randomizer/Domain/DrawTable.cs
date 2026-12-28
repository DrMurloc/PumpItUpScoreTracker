using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Randomizer.Domain
{
    internal sealed record PartOfTheDraw(Pile Pile, IReadOnlyList<OpenCard> Back, IReadOnlyList<OpenCard> OnTop, int Due,
        IReadOnlyList<FilterLevel>? Open)
    {
        public int Number => Pile.Bucket.Number;

        public int Can { get; init; }

        public IReadOnlyList<FilterLevel> Ready { get; init; } = [];

        public int FaceDown => Math.Max(0, Can - Back.Count);

        public IEnumerable<FilterLevel?> Slots => Open ?? Enumerable.Repeat<FilterLevel?>(null, Due);
    }

    internal sealed record Survey(IReadOnlyList<PartOfTheDraw> Parts, IReadOnlyList<PartOfTheDraw> Comes,
        bool IsTheWholeDraw);

    internal sealed class DrawTable
    {
        private readonly IReadOnlyDictionary<Guid, Chart> _charts;
        private readonly IReadOnlySet<Guid> _dealtFromSomethingElse;
        private readonly IReadOnlyList<Pile> _piles;
        private readonly IDictionary<Guid, double> _scoringLevels;

        public DrawTable(OpenDraw draw, IReadOnlyDictionary<Guid, Chart> charts, IReadOnlyList<Pile> piles,
            IReadOnlySet<Guid> dealtFromSomethingElse, IDictionary<Guid, double> scoringLevels)
        {
            _charts = charts;
            _piles = piles;
            _dealtFromSomethingElse = dealtFromSomethingElse;
            _scoringLevels = scoringLevels;
            Draw = draw with
            {
                Plan = draw.Plan.Of(piles.Select(pile => pile.Bucket)),
                Cards = draw.Cards.Where(card => charts.ContainsKey(card.ChartId)).ToArray()
            };
        }

        public OpenDraw Draw { get; }

        public bool CanDealAgain => Draw.Plan.ChartsCanComeTwice;

        public Chart ChartOf(OpenCard card)
        {
            return _charts[card.ChartId];
        }

        public FilterLevel LevelOf(OpenCard card)
        {
            return Pile.LevelOf(ChartOf(card));
        }

        public double HardnessOf(OpenCard card)
        {
            var chart = ChartOf(card);
            if (chart.Type != ChartType.CoOp) return chart.Level;
            return _scoringLevels.TryGetValue(chart.Id, out var level) ? level : 0;
        }

        public DrawTable With(Pile pile, IEnumerable<Guid> dealtFromSomethingElse)
        {
            var bucket = pile.Bucket.Number;
            return new DrawTable(Draw, _charts, _piles.Select(one => one.Bucket.Number == bucket ? pile : one).ToArray(),
                Draw.Cards.Where(card => card.Bucket != bucket && _dealtFromSomethingElse.Contains(card.Id))
                    .Select(card => card.Id).Concat(dealtFromSomethingElse).ToHashSet(), _scoringLevels);
        }

        public PartOfTheDraw PartOf(int bucket)
        {
            return TakeStock(false).First(part => part.Number == bucket);
        }

        public Survey Look()
        {
            var parts = TakeStock(false);
            var waits = parts.Where(part => part.Can > 0).ToArray();
            return waits.Length > 0
                ? new Survey(parts, waits, false)
                : new Survey(parts, TakeStock(true).Where(part => part.Can > 0).ToArray(), true);
        }

        private IReadOnlyList<PartOfTheDraw> TakeStock(bool again)
        {
            var parts = _piles.Select(pile => Standing(pile, again)).ToArray();
            var goes = parts.SelectMany(part => part.Back).Select(card => card.Id).ToHashSet();
            var used = Draw.Cards.Where(card => !goes.Contains(card.Id)).Select(card => card.ChartId).ToHashSet();
            var stock = parts.OrderBy(part => part.Pile.Charts.Count).ToDictionary(part => part.Number, part =>
            {
                var can = part.Slots.Where(level =>
                {
                    var next = part.Pile.At(level).FirstOrDefault(chart => CanDealAgain || !used.Contains(chart.Id));
                    if (next != null) used.Add(next.Id);
                    return next != null;
                }).ToArray();
                return part with { Can = can.Length, Ready = can.OfType<FilterLevel>().ToArray() };
            });
            return parts.Select(part => stock[part.Number]).ToArray();
        }

        private PartOfTheDraw Standing(Pile pile, bool again)
        {
            var bucket = pile.Bucket;
            var cards = Draw.Cards.Where(card => card.Bucket == bucket.Number).ToArray();
            var levels = new HashSet<FilterLevel>();
            var due = bucket.Cards;

            bool Counts(OpenCard card)
            {
                if (due == 0 || (bucket.OneEach && !levels.Add(LevelOf(card)))) return false;
                due--;
                return true;
            }

            bool IsAsItWasDealt(OpenCard card)
            {
                return !again && !_dealtFromSomethingElse.Contains(card.Id);
            }

            var isCrowded = cards.Length > bucket.Cards;
            var onTop = cards.Where(card => card.IsKept).Where(card =>
                !(((IsAsItWasDealt(card) && !isCrowded) || pile.Has(card.ChartId)) && Counts(card))).ToArray();
            var back = cards.Where(card => !card.IsKept).Where(card => !(IsAsItWasDealt(card) && Counts(card))).ToArray();
            return new PartOfTheDraw(pile, back, onTop, due,
                bucket.OneEach ? pile.Levels.Where(level => !levels.Contains(level)).ToArray() : null);
        }
    }
}
