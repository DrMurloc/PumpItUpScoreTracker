using ScoreTracker.Domain.Exceptions;

namespace ScoreTracker.Randomizer.Contracts
{
    public sealed record DrawPlan
    {
        public const int MostBuckets = 30;

        private DrawPlan(IReadOnlyList<DrawBucket> buckets, DrawOrder order, bool oneChartPerSong,
            bool chartsCanComeTwice)
        {
            Buckets = buckets;
            Order = order;
            OneChartPerSong = oneChartPerSong;
            ChartsCanComeTwice = chartsCanComeTwice;
        }

        public IReadOnlyList<DrawBucket> Buckets { get; }

        public DrawOrder Order { get; }

        public bool OneChartPerSong { get; }

        public bool ChartsCanComeTwice { get; }

        public int NextNumber => Buckets.Max(bucket => bucket.Number) + 1;

        public static DrawPlan From(IEnumerable<DrawBucket> buckets, DrawOrder order = DrawOrder.Shuffled,
            bool oneChartPerSong = true, bool chartsCanComeTwice = false)
        {
            var all = buckets.ToArray();
            if (all.Length is < 1 or > MostBuckets)
                throw new RandomizerException($"A plan has 1 to {MostBuckets} buckets.");
            if (all.Select(bucket => bucket.Number).Distinct().Count() < all.Length)
                throw new RandomizerException("Every bucket of a plan has a number of its own.");
            if (!Enum.IsDefined(order)) throw new RandomizerException("A plan has no such order.");
            if (oneChartPerSong && chartsCanComeTwice)
                throw new RandomizerException("A chart that can come twice brings its song twice.");

            return new DrawPlan(all, order, oneChartPerSong, chartsCanComeTwice);
        }

        public DrawBucket? Find(int? bucket)
        {
            return Buckets.FirstOrDefault(one => one.Number == bucket);
        }

        public DrawPlan With(DrawBucket bucket)
        {
            return Of(Find(bucket.Number) == null
                ? Buckets.Append(bucket)
                : Buckets.Select(one => one.Number == bucket.Number ? bucket : one));
        }

        public DrawPlan Without(int bucket)
        {
            return Of(Buckets.Where(one => one.Number != bucket));
        }

        public DrawPlan InOrder(DrawOrder order)
        {
            return From(Buckets, order, OneChartPerSong, ChartsCanComeTwice);
        }

        public DrawPlan WithOneChartPerSong(bool isOn)
        {
            return From(Buckets, Order, isOn, ChartsCanComeTwice && !isOn);
        }

        public DrawPlan WithChartsThatCanComeTwice(bool isOn)
        {
            return From(Buckets, Order, OneChartPerSong && !isOn, isOn);
        }

        public bool Equals(DrawPlan? other)
        {
            return other != null && Order == other.Order && OneChartPerSong == other.OneChartPerSong &&
                   ChartsCanComeTwice == other.ChartsCanComeTwice && Buckets.SequenceEqual(other.Buckets);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Order, OneChartPerSong, ChartsCanComeTwice, Buckets.Count);
        }

        internal DrawPlan Of(IEnumerable<DrawBucket> buckets)
        {
            return From(buckets, Order, OneChartPerSong, ChartsCanComeTwice);
        }
    }
}
