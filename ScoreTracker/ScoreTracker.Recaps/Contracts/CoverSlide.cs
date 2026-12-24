using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record CoverSlide(IReadOnlyList<MixEnum> Mixes, bool IsOnKeyboard);
