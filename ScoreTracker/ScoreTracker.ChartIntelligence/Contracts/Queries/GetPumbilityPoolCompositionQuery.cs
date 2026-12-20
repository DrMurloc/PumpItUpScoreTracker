using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPumbilityPoolCompositionQuery(MixEnum Mix) : IQuery<PumbilityPoolCompositionRecord?>;
