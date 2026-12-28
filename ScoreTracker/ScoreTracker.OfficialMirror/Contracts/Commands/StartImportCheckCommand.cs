using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record StartImportCheckCommand(
    ImportCredentialSource Source,
    MixEnum Mix,
    string CardId,
    string ExpectedGameTag,
    bool DeepScan,
    bool IncludeBroken,
    bool ChecksLogin = false) : IRequest<ImportCheckStartResult>;
