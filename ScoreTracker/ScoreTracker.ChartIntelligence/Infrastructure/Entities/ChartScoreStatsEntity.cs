namespace ScoreTracker.ChartIntelligence.Infrastructure.Entities
{
    internal class ChartScoreStatsEntity
    {
        public Guid MixId { get; set; }
        public Guid ChartId { get; set; }
        public double ScoreStandardDeviation { get; set; }
        public int ScoreCount { get; set; }
    }
}
