using MediatR;

namespace ScoreTracker.OfficialMirror.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record AcknowledgeImportInterruptionCommand(Guid ImportResultId) : IRequest;
