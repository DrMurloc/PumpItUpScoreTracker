using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface ILanguageModelClient
{
    bool IsConfigured { get; }

    Task<LanguageModelResponse> Complete(LanguageModelRequest request, CancellationToken cancellationToken);
}
