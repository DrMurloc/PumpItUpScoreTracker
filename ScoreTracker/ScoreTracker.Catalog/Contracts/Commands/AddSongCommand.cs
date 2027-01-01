using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record AddSongCommand(MixEnum Mix, string Version, DateOnly? Day, SongToAdd Song) : IRequest<SongAdded?>;
