using MediatR;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record AddMoMDraftChartCommand(
    Guid SessionId,
    Guid ChartId,
    PhoenixScore Score,
    PhoenixPlate Plate,
    bool IsBroken) : IRequest<MoMEntryResult>;
