using MediatR;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Application;

[ExcludeFromCodeCoverage]
internal sealed record ExecuteImportCommand(Guid UserId, MixEnum Mix, string Sid, string CardId,
    string ExpectedGameTag, bool IncludeBroken, Guid SessionId, ImportKind Kind) : IRequest<int>;
