using MediatR;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Translations.Contracts;
using ScoreTracker.Translations.Contracts.Commands;
using ScoreTracker.Translations.Domain;

namespace ScoreTracker.ExplorationTests.Translations;

internal sealed class TranslateCommentHandler(ILanguageModelClient languageModel)
    : IRequestHandler<TranslateCommentCommand, TranslationOutcome>
{
    public async Task<TranslationOutcome> Handle(TranslateCommentCommand request,
        CancellationToken cancellationToken)
    {
        var pivotResponse = await languageModel.Complete(new LanguageModelRequest(
            request.PivotModelId,
            PivotPrompt.System(),
            PivotPrompt.User(request.Text),
            PivotPrompt.Schema), cancellationToken);

        var pivot = TranslationResponseReader.ReadPivot(pivotResponse.Text);

        var targets = TranslationTarget.ForSource(pivot.SourceLanguage);

        var fanOutResponse = await languageModel.Complete(new LanguageModelRequest(
            request.FanOutModelId,
            FanOutPrompt.System(targets),
            FanOutPrompt.User(PivotPrompt.Render(pivot)),
            FanOutPrompt.Schema(targets)), cancellationToken);

        var translations = TranslationResponseReader.ReadTranslations(fanOutResponse.Text);

        return new TranslationOutcome(pivot, translations, new[]
        {
            new TranslationCall("pivot", pivotResponse.ModelId, pivotResponse.Usage),
            new TranslationCall("fan-out", fanOutResponse.ModelId, fanOutResponse.Usage)
        });
    }
}
