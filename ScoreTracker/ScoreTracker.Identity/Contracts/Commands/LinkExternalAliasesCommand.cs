using MediatR;

namespace ScoreTracker.Identity.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record LinkExternalAliasesCommand(string LoginProviderName, IReadOnlyList<string> ExternalIds)
    : IRequest<ExternalLinkOutcome>
{
}
