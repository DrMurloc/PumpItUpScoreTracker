using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record OfficialPlayerRenamedEvent(MixEnum Mix, string OldTag, string NewTag);
