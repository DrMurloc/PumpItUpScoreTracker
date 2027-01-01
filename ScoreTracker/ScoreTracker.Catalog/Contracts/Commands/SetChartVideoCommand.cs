using MediatR;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record SetChartVideoCommand(Guid ChartId, Uri Video, Name Channel) : IRequest;
