using System.Text.Json;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Randomizer.Infrastructure
{
    internal static class PlanJson
    {
        private sealed record Kept(IReadOnlyList<KeptBucket> Buckets, string Order, bool OneChartPerSong,
            bool ChartsCanComeTwice);

        private sealed record KeptBucket(int Number, int Cards, string Filter, bool OneEach,
            IReadOnlyList<KeptOdds>? Odds);

        private sealed record KeptOdds(string Side, int Level, int Parts);

        public static readonly string OfANameThatWaits =
            JsonSerializer.Serialize(new Kept([], nameof(DrawOrder.Shuffled), true, false));

        public static string Write(DrawPlan plan)
        {
            return JsonSerializer.Serialize(new Kept(plan.Buckets.Select(bucket => new KeptBucket(bucket.Number,
                    bucket.Cards, bucket.Filter, bucket.OneEach, bucket.Odds?.Select(level =>
                        new KeptOdds(level.Key.Side.ToString(), level.Key.Number, level.Value)).ToArray())).ToArray(),
                plan.Order.ToString(), plan.OneChartPerSong, plan.ChartsCanComeTwice));
        }

        public static DrawPlan? Read(string? json)
        {
            if (json == null || JsonSerializer.Deserialize<Kept>(json) is not { Buckets.Count: > 0 } kept) return null;
            return DrawPlan.From(kept.Buckets.Select(bucket => DrawBucket.From(bucket.Number, bucket.Cards, bucket.Filter,
                    bucket.OneEach, bucket.Odds?.ToDictionary(
                        level => new FilterLevel(Enum.Parse<ChartTypeCategory>(level.Side), level.Level),
                        level => level.Parts))), Enum.Parse<DrawOrder>(kept.Order), kept.OneChartPerSong,
                kept.ChartsCanComeTwice);
        }
    }
}
