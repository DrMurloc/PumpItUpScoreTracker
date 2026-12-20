using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record FinishLeaderboardRunCommand(MixEnum Mix, int SnapshotId);
