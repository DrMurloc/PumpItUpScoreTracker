
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.SecondaryPorts
{
    public interface ITierListRepository
    {
        Task SaveEntry(MixEnum mix, SongTierListEntry entry, CancellationToken cancellationToken);

        Task<IEnumerable<Guid>> GetUsersOnLevel(MixEnum mix, DifficultyLevel level,
            CancellationToken cancellationToken, bool requireActive = false);

        Task<IEnumerable<SongTierListEntry>> GetAllEntries(MixEnum mix, Name tierListName,
            CancellationToken cancellationToken);

        Task SaveEntries(MixEnum mix, IEnumerable<SongTierListEntry> entry, CancellationToken cancellationToken);

        Task SavePumbilityTierLists(MixEnum mix, ChartType chartType, DifficultyLevel level,
            IReadOnlyDictionary<string, PumbilityTierListFolder> byPeerKey,
            CancellationToken cancellationToken);

        Task<PumbilityTierListFolder> GetPumbilityTierList(MixEnum mix, ChartType chartType,
            DifficultyLevel level, string peerKey, CancellationToken cancellationToken);

        Task<IEnumerable<(ChartType ChartType, int Level)>> GetPumbilityTierListFolders(MixEnum mix,
            string peerKey, CancellationToken cancellationToken);
    }
}
