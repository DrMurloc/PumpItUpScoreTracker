using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Randomizer.Domain
{
    internal static class OldSettings
    {
        private static readonly IReadOnlyList<Picked> WithNonePicked =
            Enumerable.Range(15, 4).Select(number => new Picked(new FilterLevel(ChartTypeCategory.Single, number), 1)).ToArray();

        private readonly record struct Picked(FilterLevel Level, int Weight);

        private sealed record Asked(long Cards, IReadOnlyList<Picked> Levels, bool ByWeight = false, bool OneEach = false);

        public static DrawPlan ToPlan(RandomSettings settings)
        {
            return DrawPlan.From(BucketsOf(settings).Take(DrawPlan.MostBuckets), settings.Ordering switch
            {
                RandomSettings.ResultsOrdering.IncreasingLevel => DrawOrder.EasiestFirst,
                RandomSettings.ResultsOrdering.DecreasingLevel => DrawOrder.HardestFirst,
                _ => DrawOrder.Shuffled
            }, !settings.AllowRepeats, settings.AllowRepeats);
        }

        private static IEnumerable<DrawBucket> BucketsOf(RandomSettings settings)
        {
            var picked = PickedIn(settings);
            var minimums = MinimumsOf(settings, picked)
                .Where(minimum => minimum.Cards > 0 && minimum.Levels.Count > 0).ToArray();
            var left = settings.Count - minimums.Sum(minimum => minimum.Cards);
            var asked = IsOneOfEach(minimums) && !settings.UseScoringLevels
                ? [new Asked(minimums.Length, minimums.SelectMany(minimum => minimum.Levels).ToArray(), OneEach: true)]
                : minimums.ToList();
            if (left > 0 || asked.Count == 0) asked.Add(new Asked(left, picked, ByWeight: true));

            return asked.Select(one => (one.Cards, one.OneEach, Filter: OldSettingsFilter.Of(settings, LevelsOf(one)),
                    Odds: settings.UseScoringLevels ? null : OddsOf(one)))
                .GroupBy(one => (one.Filter, one.OneEach, Odds: string.Join(",", one.Odds?.Values ?? [])))
                .Select((same, i) => DrawBucket.From(i + 1,
                    (int)Math.Clamp(same.Sum(one => one.Cards), 1, DrawBucket.MostCards), same.Key.Filter,
                    same.Key.OneEach, same.First().Odds));
        }

        private static IReadOnlyList<Picked> PickedIn(RandomSettings settings)
        {
            var picked = On(ChartTypeCategory.Single, settings.LevelWeights)
                .Concat(On(ChartTypeCategory.Double, settings.DoubleLevelWeights))
                .Concat(On(ChartTypeCategory.CoOp, settings.PlayerCountWeights)).ToArray();
            return picked.Length > 0 ? picked : WithNonePicked;
        }

        private static IEnumerable<Picked> On(ChartTypeCategory side, IDictionary<int, int> weights)
        {
            return weights.Where(level => level.Value > 0).OrderBy(level => level.Key)
                .Select(level => new Picked(new FilterLevel(side, level.Key), level.Value))
                .Where(level => CanBeAsked(level.Level));
        }

        private static bool CanBeAsked(FilterLevel level)
        {
            return level.Side == ChartTypeCategory.CoOp
                ? level.Number is >= 2 and <= 5
                : DifficultyLevel.IsValid(level.Number);
        }

        private static IEnumerable<Asked> MinimumsOf(RandomSettings settings, IReadOnlyList<Picked> picked)
        {
            foreach (var (type, cards) in settings.ChartTypeMinimums)
                yield return new Asked(cards ?? 0,
                    picked.Where(level => level.Level.Side == type.Category()).ToArray(), ByWeight: true);
            foreach (var (number, cards) in settings.LevelMinimums)
                yield return new Asked(cards ?? 0, picked.Where(level => level.Level.Number == number).ToArray());
            foreach (var (name, cards) in settings.ChartTypeLevelMinimums.Where(minimum => minimum.Value > 0))
                yield return new Asked(cards!.Value,
                    DifficultyLevel.TryParseShortHand(name, out var type, out var level) ? Named([(type, level)]) : []);
            foreach (var (names, cards) in settings.CustomMinimums.Where(minimum => minimum.Value > 0))
                yield return new Asked(cards,
                    LevelBucket.TryParse(names, out var bucket) ? Named(bucket.GetDifficulties()) : []);
        }

        private static IReadOnlyList<Picked> Named(IEnumerable<(ChartType Type, DifficultyLevel Level)> levels)
        {
            return levels.Select(named => new FilterLevel(named.Type.Category(), named.Level)).Where(CanBeAsked)
                .Distinct().Select(level => new Picked(level, 1)).ToArray();
        }

        private static bool IsOneOfEach(IReadOnlyList<Asked> minimums)
        {
            return minimums.Count is > 1 and <= DrawBucket.MostCards &&
                   minimums.All(minimum => minimum is { Cards: 1, Levels.Count: 1 }) &&
                   minimums.Select(minimum => minimum.Levels[0].Level).Distinct().Count() == minimums.Count;
        }

        private static IReadOnlyList<FilterLevel> LevelsOf(Asked asked)
        {
            return asked.Levels.Select(level => level.Level).ToArray();
        }

        private static IReadOnlyDictionary<FilterLevel, int>? OddsOf(Asked asked)
        {
            return asked.ByWeight && asked.Levels.Select(level => level.Weight).Distinct().Count() > 1
                ? asked.Levels.ToDictionary(level => level.Level, level => Math.Min(level.Weight, DrawBucket.MostParts))
                : null;
        }
    }
}
