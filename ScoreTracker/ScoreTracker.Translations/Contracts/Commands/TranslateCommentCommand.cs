using MediatR;

namespace ScoreTracker.Translations.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record TranslateCommentCommand(
    string Text,
    string PivotModelId,
    string FanOutModelId)
    : IRequest<TranslationOutcome>
{
    public TranslateCommentCommand(string text, string modelId) : this(text, modelId, modelId)
    {
    }
}
