using MediatR;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Identity.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record ResolveExternalUserCommand(
    string LoginProviderName,
    IReadOnlyList<string> ExternalIds,
    Name DisplayName,
    Name? GameTag,
    Uri? ProfileImage) : IRequest<ExternalUserResolution>
{
}
