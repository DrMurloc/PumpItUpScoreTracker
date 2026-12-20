using MediatR;

namespace ScoreTracker.EventCompetition.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record RemoveMoMDraftChartCommand(Guid SessionId, int Ordinal) : IRequest;
