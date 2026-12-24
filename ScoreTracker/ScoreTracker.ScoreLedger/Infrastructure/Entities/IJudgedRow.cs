namespace ScoreTracker.ScoreLedger.Infrastructure.Entities;

internal interface IJudgedRow
{
    Guid Id { get; }
    Guid UserId { get; }
    Guid ChartId { get; }
    Guid MixId { get; }
    int? Score { get; }
    bool IsBroken { get; }
    int? Perfects { get; }
    int? Greats { get; }
    int? Goods { get; }
    int? Bads { get; }
    int? Misses { get; }
    int? MaxCombo { get; }
}
