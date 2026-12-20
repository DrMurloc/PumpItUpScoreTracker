using MediatR;

namespace ScoreTracker.EventCompetition.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record ImportMoMDraftFromJournalCommand(Guid SessionId, DateTimeOffset From, DateTimeOffset To)
    : IRequest<MoMImportResult>;
