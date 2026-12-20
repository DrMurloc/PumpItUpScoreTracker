using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface ILanguageModelClient
{
    Task<LanguageModelResponse> Complete(LanguageModelRequest request, CancellationToken cancellationToken);
}
