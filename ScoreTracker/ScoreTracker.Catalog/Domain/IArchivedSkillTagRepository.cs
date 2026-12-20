namespace ScoreTracker.Catalog.Domain;

internal interface IArchivedSkillTagRepository
{
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<string>>> GetArchivedTags(IEnumerable<Guid> chartIds,
        CancellationToken cancellationToken = default);
}
