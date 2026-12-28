using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Exceptions;

namespace ScoreTracker.Randomizer.Contracts
{
    public sealed record DrawBucket
    {
        public const int MostCards = 30;
        public const int MostParts = 99;

        private DrawBucket(int number, int cards, string filter, bool oneEach,
            IReadOnlyDictionary<FilterLevel, int>? odds)
        {
            Number = number;
            Cards = cards;
            Filter = filter;
            OneEach = oneEach;
            Odds = odds;
        }

        public int Number { get; }

        public int Cards { get; }

        public string Filter { get; }

        public bool OneEach { get; }

        public IReadOnlyDictionary<FilterLevel, int>? Odds { get; }

        public static DrawBucket From(int number, int cards, string filter, bool oneEach = false,
            IReadOnlyDictionary<FilterLevel, int>? odds = null)
        {
            if (number < 1) throw new RandomizerException("A bucket is numbered from 1 up.");
            if (cards is < 1 or > MostCards) throw new RandomizerException($"A bucket deals 1 to {MostCards} cards.");
            if (oneEach && odds != null) throw new RandomizerException("A bucket has 1 each or Odds, never both.");
            if (odds != null && odds.Values.Any(parts => parts is < 1 or > MostParts))
                throw new RandomizerException($"A level has 1 to {MostParts} parts.");

            return new DrawBucket(number, cards, filter, oneEach, odds);
        }

        public DrawBucket WithCards(int cards)
        {
            return From(Number, cards, Filter, odds: Odds);
        }

        public DrawBucket Asking(string filter, IReadOnlyCollection<FilterLevel> levels)
        {
            var isAmongSeveral = levels.Count > 1;
            var oneEach = OneEach && isAmongSeveral && levels.Count <= MostCards;
            return new DrawBucket(Number, oneEach ? levels.Count : Cards, filter, oneEach,
                Odds is { } odds && isAmongSeveral
                    ? levels.ToDictionary(level => level, level => odds.GetValueOrDefault(level, 1))
                    : null);
        }

        public bool Equals(DrawBucket? other)
        {
            return other != null && Number == other.Number && Cards == other.Cards && OneEach == other.OneEach &&
                   AsksTheSameAs(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Number, Cards, Filter, OneEach);
        }

        internal bool AsksTheSameAs(DrawBucket other)
        {
            return Filter == other.Filter && HasTheOddsOf(other);
        }

        internal bool HasTheOddsOf(DrawBucket other)
        {
            if (Odds == null || other.Odds == null) return Odds == null && other.Odds == null;
            var (mine, theirs) = (AllParts(Odds), AllParts(other.Odds));
            return Odds.Count == other.Odds.Count && Odds.All(level =>
                other.Odds.TryGetValue(level.Key, out var parts) && level.Value / mine == parts / theirs);
        }

        private static int AllParts(IReadOnlyDictionary<FilterLevel, int> odds)
        {
            return odds.Values.Aggregate(0, (one, other) =>
            {
                while (other != 0) (one, other) = (other, one % other);
                return one;
            });
        }
    }
}
