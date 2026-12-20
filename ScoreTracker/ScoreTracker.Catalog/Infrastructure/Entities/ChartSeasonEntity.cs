namespace ScoreTracker.Catalog.Infrastructure.Entities;

internal sealed class ChartSeasonEntity
{
    public short SeasonId { get; set; }

    public Guid MixId { get; set; }

    public Guid ChartId { get; set; }

    public int Level { get; set; }

    public int PrintedLevel { get; set; }

    public short MovedThisRoll { get; set; }

    public double? HoldWeight { get; set; }

    public int? HoldRank { get; set; }

    public int? LivePlayers { get; set; }

    public bool IsPinned { get; set; }
}
