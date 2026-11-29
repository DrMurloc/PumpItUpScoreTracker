using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Domain;

internal interface IHardmodeRatingRepository
{
    Task Save(MixEnum mix, IReadOnlyCollection<HardmodeRatingRow> rows, CancellationToken cancellationToken);

    Task Clear(MixEnum mix, CancellationToken cancellationToken);

    Task<HardmodeBoardRecord> GetBoard(MixEnum mix, ChartType? pool, Guid? viewerId,
        CancellationToken cancellationToken);

    Task<HardmodeRatingRow?> Get(MixEnum mix, Guid userId, CancellationToken cancellationToken);

    Task<(int Place, int Field)?> GetStanding(MixEnum mix, ChartType? pool, Guid userId,
        CancellationToken cancellationToken);
}

internal sealed record HardmodeRatingRow(Guid UserId, double Combined, double Singles, double Doubles,
    int Held, int SinglesHeld, int DoublesHeld);
