using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts
{
    public interface IOfficialPoolReader
    {
        Task<IReadOnlyList<OfficialPoolSlots>> GetFullPools(MixEnum mix, CancellationToken cancellationToken);
    }

    [ExcludeFromCodeCoverage]
    public sealed record OfficialPoolSlots(int OfficialPlayerId, ChartType? ChartType,
        IReadOnlyList<Guid> ChartIds);
}
