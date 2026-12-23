using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Domain;

internal interface ILeaderboardMondayRepository
{
    Task<DateOnly?> GetMonday(MixEnum mix, CancellationToken cancellationToken);

    Task<ILookup<Guid, MondayFigure>> GetFigures(MixEnum mix, CancellationToken cancellationToken);

    Task Replace(MixEnum mix, DateOnly monday, IReadOnlyList<MondayFigure> figures,
        CancellationToken cancellationToken);
}
