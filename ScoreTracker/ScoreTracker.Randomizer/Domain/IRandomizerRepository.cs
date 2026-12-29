using ScoreTracker.Domain.Models;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Randomizer.Domain
{
    internal interface IRandomizerRepository
    {
        Task SaveSettings(Guid userId, Name settingsName, RandomSettings settings, MixEnum mix,
            CancellationToken cancellationToken);

        Task<bool> SavePreset(Guid userId, Name name, DrawPlan plan, MixEnum mix, CancellationToken cancellationToken);

        Task<bool> CopyPreset(Guid userId, Guid linkId, CancellationToken cancellationToken);

        Task DeleteSettings(Guid userId, Name settingsName, MixEnum mix, CancellationToken cancellationToken);

        Task SaveTournamentSettings(Guid tournamentId, Name settingsName, RandomSettings settings, MixEnum mix,
            CancellationToken cancellationToken);

        Task AddTournamentPreset(Guid tournamentId, Name name, MixEnum mix, DrawPlan? plan,
            CancellationToken cancellationToken);

        Task<bool> SaveTournamentPreset(Guid tournamentId, Name name, DrawPlan plan, MixEnum mix,
            CancellationToken cancellationToken);

        Task<bool> RenameTournamentPreset(Guid tournamentId, Name name, Name newName, CancellationToken cancellationToken);

        Task DeleteTournamentSettings(Guid tournamentId, Name settingsName, CancellationToken cancellationToken);

        Task<Guid> EnsureShareToken(Guid userId, Name settingsName, MixEnum mix, Guid? idOfAFirstOne,
            CancellationToken cancellationToken);
    }
}
