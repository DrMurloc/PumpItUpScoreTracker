using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts.Events
{
    [ExcludeFromCodeCoverage]
    public sealed record OfficialSnapshotSealedEvent(MixEnum Mix, bool IsBaseline);
}
