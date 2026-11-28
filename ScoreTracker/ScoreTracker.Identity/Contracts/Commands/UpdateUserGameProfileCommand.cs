using MediatR;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Identity.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record UpdateUserGameProfileCommand(Name GameTag, Uri? AvatarUrl) : IRequest
{
}
