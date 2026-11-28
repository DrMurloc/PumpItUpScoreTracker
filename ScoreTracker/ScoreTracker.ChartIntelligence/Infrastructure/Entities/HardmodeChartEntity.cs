namespace ScoreTracker.ChartIntelligence.Infrastructure.Entities
{
    internal class HardmodeChartEntity
    {
        public short SeasonId { get; set; }

        public Guid MixId { get; set; }

        public Guid ChartId { get; set; }

        public int Level { get; set; }

        public double Points { get; set; }

        public int Holders { get; set; }

        public int FolderSize { get; set; }

        public int FolderCut { get; set; }

        public DateTimeOffset ComputedAt { get; set; }
    }
}
