using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record RebuildHardmodeChartsCommand(MixEnum Mix = MixEnum.Phoenix2);
