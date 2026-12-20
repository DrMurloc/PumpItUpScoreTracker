using ScoreTracker.Domain.Records;

namespace ScoreTracker.PlayerProgress.Domain;

internal interface IFeedbackRepository
{
    Task SaveFeedback(Guid userId, SuggestionFeedbackRecord feedback, CancellationToken cancellationToken = default);

    Task<IEnumerable<SuggestionFeedbackRecord>> GetFeedback(Guid userId,
        CancellationToken cancellationToken = default);
}
