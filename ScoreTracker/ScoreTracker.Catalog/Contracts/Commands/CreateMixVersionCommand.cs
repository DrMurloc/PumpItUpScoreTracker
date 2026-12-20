using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record CreateMixVersionCommand(MixEnum Mix, string Name, DateOnly? ReleaseDate) : IRequest<Guid>;
