using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record RunOfficialImportCommand(Guid UserId, MixEnum Mix, RedactedString Sid, string CardId,
    string ExpectedGameTag, bool IncludeBroken, ImportKind Kind = ImportKind.Standard);
