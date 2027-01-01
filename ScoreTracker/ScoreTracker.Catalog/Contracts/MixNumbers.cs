using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MixNumbers(IReadOnlyDictionary<MixEnum, int> Charts, IReadOnlyDictionary<MixEnum, int>? Passed);
