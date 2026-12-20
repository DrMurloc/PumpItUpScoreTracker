using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Domain;

internal interface IPumbilityPoolCompositionRepository
{
    Task Save(PumbilityPoolCompositionRecord composition, CancellationToken cancellationToken);

    Task<PumbilityPoolCompositionRecord?> Get(MixEnum mix, CancellationToken cancellationToken);
}
