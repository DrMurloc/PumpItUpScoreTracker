namespace ScoreTracker.EventCompetition.Infrastructure.Entities
{
    internal sealed class MoMChartLevelEntity
    {
        public Guid SeasonId { get; set; }
        public Guid MixId { get; set; }
        public Guid ChartId { get; set; }
        public double Level { get; set; }
    }
}
