using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Domain;

internal interface IOfficialHardmodeRatingRepository
{
    Task Replace(MixEnum mix, IReadOnlyCollection<OfficialHardmodeRating> rows, DateTimeOffset computedAt,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<OfficialHardmodeRow>> GetBoard(MixEnum mix, ChartType? pool,
        CancellationToken cancellationToken);
}

internal sealed record OfficialHardmodeRating(int OfficialPlayerId, double Combined, double Singles,
    double Doubles, int Held, int SinglesHeld, int DoublesHeld);
