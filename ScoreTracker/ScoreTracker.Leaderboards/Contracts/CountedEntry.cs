using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Leaderboards.Contracts;

[ExcludeFromCodeCoverage]
public sealed record CountedEntry(Guid ChartId, PhoenixScore Score, PhoenixPlate? Plate, bool IsBroken, double Value);
