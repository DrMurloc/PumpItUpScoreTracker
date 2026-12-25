using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Domain;

internal interface IOfficialRecordRepository
{
    Task<IReadOnlyList<BoardRecordRow>> GetBoardRecords(MixEnum mix, CancellationToken ct);
    Task UpsertBoardRecords(IReadOnlyCollection<BoardRecordRow> records, CancellationToken ct);
    Task<IReadOnlyList<FolderRecordRow>> GetFolderRecords(MixEnum mix, CancellationToken ct);

    Task<CrossMixRecordHighs> GetCrossMixHighs(MixEnum mix, CancellationToken ct);
    Task UpsertFolderRecords(MixEnum mix, IReadOnlyCollection<FolderRecordRow> records, CancellationToken ct);
    Task ResetRecords(MixEnum mix, CancellationToken ct);

    Task WriteHighlights(int snapshotId, MixEnum mix, IReadOnlyCollection<HighlightRow> rows,
        bool isSupplemented, CancellationToken ct);

    Task ReplaceHighlights(int snapshotId, MixEnum mix, IReadOnlyCollection<HighlightRow> rows,
        bool isSupplemented, CancellationToken ct);

    Task<IReadOnlyList<HighlightRow>> GetHighlights(int snapshotId, bool isSupplemented, CancellationToken ct);
    Task DeleteHighlights(MixEnum mix, CancellationToken ct);

    Task DeleteHighlights(int snapshotId, bool isSupplemented, CancellationToken ct);
}
