using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IOfficialUpdateReader
{
    IDisposable? TryKeepTheImportOut();

    Task<IReadOnlyList<UpdateNoticeTitle>> GetNotices(MixEnum mix, CancellationToken cancellationToken);

    Task<UpdateNotice> GetNotice(MixEnum mix, int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<OfficialBoard>> GetBoards(MixEnum mix, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<string, string>> GetKoreanNames(MixEnum mix, IReadOnlyCollection<string> boards, CancellationToken cancellationToken);
}
