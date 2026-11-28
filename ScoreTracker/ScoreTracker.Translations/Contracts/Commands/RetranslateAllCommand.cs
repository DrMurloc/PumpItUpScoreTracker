using MediatR;

namespace ScoreTracker.Translations.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record RetranslateAllCommand : IRequest<int>;
