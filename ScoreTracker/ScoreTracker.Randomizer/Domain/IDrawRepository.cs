using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Randomizer.Domain
{
    internal sealed record DrawOwner(Guid Slug, Guid? UserId, Guid? TournamentId);

    internal interface IDrawRepository
    {
        Task<DrawDto> ReplacePersonalDraw(Guid userId, MixEnum mix, IReadOnlyList<Guid> chartIds,
            CancellationToken cancellationToken);

        Task<DrawDto> CreateTournamentDraw(Guid tournamentId, string name, MixEnum mix,
            IReadOnlyList<Guid> chartIds, CancellationToken cancellationToken);

        Task<DrawDto> RedrawCards(Guid drawId, MixEnum mix, IReadOnlyList<Guid> chartIds,
            CancellationToken cancellationToken);

        Task RenameDraw(Guid drawId, string name, CancellationToken cancellationToken);
        Task SetCardState(Guid drawId, Guid pullId, DrawCardState state, CancellationToken cancellationToken);
        Task<DrawDto> ClearVetoed(Guid drawId, CancellationToken cancellationToken);
        Task<DrawDto> AddChart(Guid drawId, Guid chartId, CancellationToken cancellationToken);
        Task<DrawDto> Keep(Guid userId, OpenDraw draw, string? name, string? whosPlaying, Guid? slugOfAFirstOne,
            CancellationToken cancellationToken);

        Task<bool> Mark(Guid drawId, IReadOnlyDictionary<Guid, DrawCardState> marks, CancellationToken cancellationToken);
        Task<DrawOwner?> GetOwner(Guid drawId, CancellationToken cancellationToken);
        Task<DrawDto?> GetDraw(Guid drawId, CancellationToken cancellationToken);
        Task<DrawDto?> GetActiveDraw(Guid? userId, Guid? tournamentId, CancellationToken cancellationToken);
        Task<DrawDto?> GetBySlug(Guid slug, CancellationToken cancellationToken);
        Task<IEnumerable<DrawDto>> GetTournamentDraws(Guid tournamentId, CancellationToken cancellationToken);
        Task DeleteDraw(Guid drawId, CancellationToken cancellationToken);

        Task<DrawDto> DrawMatch(Guid tournamentId, OpenDraw draw, string numberedFor, string? whosPlaying,
            CancellationToken cancellationToken);

        Task KeepMatch(Guid drawId, OpenDraw draw, CancellationToken cancellationToken);
        Task EditMatch(Guid drawId, string name, string? whosPlaying, CancellationToken cancellationToken);
        Task EndMatch(Guid drawId, CancellationToken cancellationToken);
        Task RestoreMatch(Guid drawId, bool takesBackTheEnd, CancellationToken cancellationToken);
        Task PutBackMatch(DrawDto match, CancellationToken cancellationToken);
    }
}
