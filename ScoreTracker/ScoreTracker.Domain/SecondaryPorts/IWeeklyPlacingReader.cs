using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IWeeklyPlacingReader
{
    Task<IEnumerable<WeeklyPlacingRow>> GetAllPlacings(MixEnum mix, CancellationToken cancellationToken = default);
}
