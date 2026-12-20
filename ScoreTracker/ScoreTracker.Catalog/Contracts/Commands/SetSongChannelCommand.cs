using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record SetSongChannelCommand(MixEnum Mix, Guid SongId, Channel Channel) : IRequest;
