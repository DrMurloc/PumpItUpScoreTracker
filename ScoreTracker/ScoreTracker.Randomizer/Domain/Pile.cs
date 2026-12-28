using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Randomizer.Domain
{
    internal sealed class Pile
    {
        private readonly ILookup<FilterLevel, Chart> _byLevel;
        private readonly IReadOnlySet<Guid> _ids;

        public Pile(DrawBucket bucket, IReadOnlyList<Chart> charts, IReadOnlyList<FilterLevel> levels)
        {
            Bucket = bucket;
            Charts = charts;
            Levels = levels;
            _byLevel = charts.ToLookup(LevelOf);
            _ids = charts.Select(chart => chart.Id).ToHashSet();
        }

        public DrawBucket Bucket { get; }

        public IReadOnlyList<Chart> Charts { get; }

        public IReadOnlyList<FilterLevel> Levels { get; }

        public static FilterLevel LevelOf(Chart chart)
        {
            var side = chart.Type.Category();
            return new FilterLevel(side, side == ChartTypeCategory.CoOp ? chart.PlayerCount : chart.Level);
        }

        public bool Has(Guid chartId)
        {
            return _ids.Contains(chartId);
        }

        public IEnumerable<Chart> At(FilterLevel? level)
        {
            return level == null ? Charts : _byLevel[level];
        }
    }
}
