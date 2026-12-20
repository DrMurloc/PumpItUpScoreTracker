using MediatR;

namespace ScoreTracker.Translations.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record RetryFailedTranslationsCommand : IRequest<int>;
