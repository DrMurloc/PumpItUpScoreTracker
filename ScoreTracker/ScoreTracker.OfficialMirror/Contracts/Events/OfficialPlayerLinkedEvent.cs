using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record OfficialPlayerLinkedEvent(MixEnum Mix, string Tag, Guid UserId);
