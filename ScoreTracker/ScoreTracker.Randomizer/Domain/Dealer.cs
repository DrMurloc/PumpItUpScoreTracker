using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Randomizer.Domain
{
    internal sealed class Dealer(IRandomNumberGenerator random)
    {
        private readonly record struct Spot(OpenCard? Card, int Bucket);

        public OpenDraw Deal(DrawTable table)
        {
            var (parts, comes, isTheWholeDraw) = table.Look();
            var goes = parts.Concat(comes).SelectMany(part => part.Back).Select(card => card.Id).ToHashSet();
            var hand = new Hand(table, table.Draw.Cards.Where(card => !goes.Contains(card.Id)),
                table.Draw.Cards.Select(card => card.ChartId));
            var fresh = comes.OrderBy(part => part.Pile.Charts.Count).SelectMany(part => Shuffled(part.Slots)
                .Select(level => Choose(part.Pile, level ?? Roll(part.Pile, hand), hand)).OfType<Chart>()
                .Select(chart => NewCard(chart, part.Pile))).ToList();
            if (isTheWholeDraw) fresh = Shuffled(fresh).ToList();

            var isShuffled = table.Draw.Plan.Order == DrawOrder.Shuffled;
            var line = new List<OpenCard>();
            foreach (var spot in isShuffled ? LineUp(table, parts) : table.Draw.Cards.Select(SpotOf))
                if (spot.Card is { } card && !goes.Contains(card.Id)) line.Add(card);
                else if (fresh.Find(one => isTheWholeDraw || one.Bucket == spot.Bucket) is { } next)
                {
                    line.Add(next);
                    fresh.Remove(next);
                }

            foreach (var card in fresh) line.Insert(random.Next(line.Count + 1), card);
            return table.Draw with { Cards = InOrder(table, line), FaceDown = [] };
        }

        public DealtCard? DealOne(DrawTable table, int bucket, int? place, Guid? inPlaceOf)
        {
            var part = table.PartOf(bucket);
            if (inPlaceOf is { } goes) return Swap(table, part, table.Draw.Cards.First(card => card.Id == goes));
            var isNew = part.Pile.Bucket.Cards == 1 && table.Draw.Cards.All(card => card.Bucket != bucket);
            return place != null || isNew ? OneThatIsMissing(table, part, place) : OneMore(table, part);
        }

        public OpenDraw LayInOrder(DrawTable table)
        {
            var isShuffled = table.Draw.Plan.Order == DrawOrder.Shuffled;
            return table.Draw with
            {
                Cards = isShuffled ? Shuffled(table.Draw.Cards).ToArray() : InOrder(table, table.Draw.Cards)
            };
        }

        public IReadOnlyList<FaceDownCard> FaceDown(DrawTable table, Survey survey)
        {
            return LineUp(table, survey.Parts).Select((spot, place) => (spot, place)).Where(one => one.spot.Card == null)
                .Select(one => new FaceDownCard(one.spot.Bucket, one.place)).ToArray();
        }

        private DealtCard? OneThatIsMissing(DrawTable table, PartOfTheDraw part, int? place)
        {
            if (part.Can == 0 || Take(table, part.Pile, OneOf(part.Ready)) is not { } card) return null;
            var others = table.Draw.FaceDown.Where(one => one.Place != place).ToArray();
            var cards = table.Draw.Cards.ToList();
            cards.Insert(place is { } shown
                ? Math.Clamp(shown - others.Count(one => one.Place < shown), 0, cards.Count)
                : random.Next(cards.Count + 1), card);
            return new DealtCard(card, table.Draw with { Cards = cards, FaceDown = others });
        }

        private DealtCard? OneMore(DrawTable table, PartOfTheDraw part)
        {
            var bucket = part.Pile.Bucket;
            if (bucket.Cards == DrawBucket.MostCards || Take(table, part.Pile, null) is not { } card) return null;
            return new DealtCard(card, table.Draw with
            {
                Plan = table.Draw.Plan.With(bucket.WithCards(bucket.Cards + 1)), Cards = [..table.Draw.Cards, card]
            });
        }

        private DealtCard? Swap(DrawTable table, PartOfTheDraw part, OpenCard goes)
        {
            var bucket = part.Pile.Bucket;
            var level = bucket.OneEach && part.Pile.Levels.Contains(table.LevelOf(goes))
                ? table.LevelOf(goes)
                : OneOf(part.Ready);
            if (Take(table, part.Pile, level, goes.ChartId) is not { } card) return null;
            var wasOnTop = part.OnTop.Any(one => one.Id == goes.Id) && bucket.Cards < DrawBucket.MostCards;
            return new DealtCard(card, table.Draw with
            {
                Plan = wasOnTop ? table.Draw.Plan.With(bucket.WithCards(bucket.Cards + 1)) : table.Draw.Plan,
                Cards = table.Draw.Cards.Select(one => one.Id == goes.Id ? card : one).ToArray()
            });
        }

        private OpenCard? Take(DrawTable table, Pile pile, FilterLevel? level, Guid? never = null)
        {
            var hand = new Hand(table, table.Draw.Cards, []) { Never = never };
            return Choose(pile, level ?? Roll(pile, hand), hand) is { } chart ? NewCard(chart, pile) : null;
        }

        private FilterLevel? OneOf(IReadOnlyList<FilterLevel> levels)
        {
            return levels.Count == 0 ? null : levels[random.Next(levels.Count)];
        }

        private static OpenCard NewCard(Chart chart, Pile pile)
        {
            return new OpenCard(Guid.NewGuid(), chart.Id, pile.Bucket);
        }

        private Chart? Choose(Pile pile, FilterLevel? level, Hand hand)
        {
            var open = pile.At(level).Where(hand.CanBeDealt).ToArray();
            var ofAnotherSong = open.Where(hand.IsAnotherSong).ToArray();
            var newOnes = ofAnotherSong.Where(hand.IsNew).ToArray();
            var best = newOnes.Length > 0 ? newOnes : ofAnotherSong.Length > 0 ? ofAnotherSong : open;
            if (best.Length == 0) return null;

            var chart = best[random.Next(best.Length)];
            hand.Add(chart);
            return chart;
        }

        private FilterLevel? Roll(Pile pile, Hand hand)
        {
            if (pile.Bucket.Odds is not { } odds) return null;
            var open = pile.Levels.Where(level => pile.At(level).Any(hand.CanBeDealt)).ToArray();
            var at = random.NextDouble() * open.Sum(level => odds[level]);
            return open.FirstOrDefault(level => (at -= odds[level]) < 0) ?? open.LastOrDefault();
        }

        private IEnumerable<T> Shuffled<T>(IEnumerable<T> all)
        {
            return all.OrderBy(_ => random.NextDouble());
        }

        private static Spot SpotOf(OpenCard card)
        {
            return new Spot(card, card.Bucket ?? 0);
        }

        private IReadOnlyList<Spot> LineUp(DrawTable table, IReadOnlyList<PartOfTheDraw> parts)
        {
            var line = table.Draw.Cards.Select(SpotOf).ToList();
            var isShuffled = table.Draw.Plan.Order == DrawOrder.Shuffled;
            var lying = parts.SelectMany(part =>
                table.Draw.FaceDown.Where(card => isShuffled && card.Bucket == part.Number).Take(part.FaceDown)).ToArray();
            foreach (var card in lying.OrderBy(card => card.Place))
                line.Insert(Math.Clamp(card.Place, 0, line.Count), new Spot(null, card.Bucket));
            foreach (var part in parts)
                for (var i = lying.Count(card => card.Bucket == part.Number); i < part.FaceDown; i++)
                    line.Insert(isShuffled ? random.Next(line.Count + 1) : line.Count, new Spot(null, part.Number));
            return line;
        }

        private static IReadOnlyList<OpenCard> InOrder(DrawTable table, IReadOnlyList<OpenCard> line)
        {
            var order = table.Draw.Plan.Order;
            if (order == DrawOrder.Shuffled) return line;
            var sign = order == DrawOrder.EasiestFirst ? 1 : -1;
            var own = new Queue<OpenCard>(line.Where(card => !card.IsPicked).OrderBy(card => sign * table.HardnessOf(card)));
            return line.Select(card => card.IsPicked ? card : own.Dequeue()).ToArray();
        }

        private sealed class Hand
        {
            private readonly IReadOnlySet<Guid> _before;
            private readonly HashSet<Guid> _charts;
            private readonly DrawTable _table;
            private readonly HashSet<Name> _songs;

            public Hand(DrawTable table, IEnumerable<OpenCard> stays, IEnumerable<Guid> before)
            {
                _table = table;
                var charts = stays.Select(table.ChartOf).ToArray();
                _charts = charts.Select(chart => chart.Id).ToHashSet();
                _songs = charts.Select(chart => chart.Song.Name).ToHashSet();
                _before = before.ToHashSet();
            }

            public Guid? Never { get; init; }

            public bool CanBeDealt(Chart chart)
            {
                return chart.Id != Never && (_table.CanDealAgain || !_charts.Contains(chart.Id));
            }

            public bool IsAnotherSong(Chart chart)
            {
                return !_table.Draw.Plan.OneChartPerSong || !_songs.Contains(chart.Song.Name);
            }

            public bool IsNew(Chart chart)
            {
                return !_before.Contains(chart.Id);
            }

            public void Add(Chart chart)
            {
                _charts.Add(chart.Id);
                _songs.Add(chart.Song.Name);
            }
        }
    }
}
