using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record PiuCenterDataIngestedEvent(IReadOnlyList<MixEnum> Mixes);
