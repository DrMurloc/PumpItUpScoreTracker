using MediatR;

namespace ScoreTracker.Catalog.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record AddPatchSongCommand(string Version, PatchSongRecord AsShown, IReadOnlyDictionary<string, string> Answers) : IRequest<PatchSongAnswer>;
