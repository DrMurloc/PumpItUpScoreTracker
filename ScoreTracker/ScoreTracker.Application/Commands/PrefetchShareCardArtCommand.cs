using MediatR;

namespace ScoreTracker.Application.Commands;

[ExcludeFromCodeCoverage]
public sealed record PrefetchShareCardArtCommand(IReadOnlyList<string> Urls) : IRequest;
