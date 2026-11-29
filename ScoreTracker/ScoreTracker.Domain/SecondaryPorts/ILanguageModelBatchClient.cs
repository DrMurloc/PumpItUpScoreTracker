using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface ILanguageModelBatchClient
{
    bool IsConfigured { get; }

    Task<string> SubmitBatch(IReadOnlyList<LanguageModelBatchItem> items, CancellationToken cancellationToken);

    Task<LanguageModelBatchStatus> GetStatus(string batchId, CancellationToken cancellationToken);

    IAsyncEnumerable<LanguageModelBatchResult> GetResults(string batchId, CancellationToken cancellationToken);
}
