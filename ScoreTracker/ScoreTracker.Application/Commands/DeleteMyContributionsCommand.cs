using MediatR;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Application.Commands;

[ExcludeFromCodeCoverage]
public sealed record DeleteMyContributionsCommand(Guid UserId, ContributionDeletionItems Items) : IRequest;
