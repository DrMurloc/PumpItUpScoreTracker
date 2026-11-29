using MediatR;

namespace ScoreTracker.Identity.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record SpendDeepScanCommand(Guid UserId) : IRequest<bool>;
