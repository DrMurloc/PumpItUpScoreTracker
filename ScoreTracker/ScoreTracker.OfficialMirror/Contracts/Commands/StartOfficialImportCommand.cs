using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record StartOfficialImportCommand(ImportCredentialSource Source, MixEnum Mix, string CardId,
    string ExpectedGameTag, bool IncludeBroken, bool ChecksLogin = false) : IRequest<ImportStartResult>;
