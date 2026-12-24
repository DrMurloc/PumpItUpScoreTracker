using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetTranslatedSongNamesHandler
    : IRequestHandler<GetTranslatedSongNamesQuery, IReadOnlyDictionary<Name, Name>>
{
    private readonly IChartRepository _charts;

    public GetTranslatedSongNamesHandler(IChartRepository charts)
    {
        _charts = charts;
    }

    public async Task<IReadOnlyDictionary<Name, Name>> Handle(GetTranslatedSongNamesQuery request,
        CancellationToken cancellationToken)
    {
        return (await _charts.GetSongNames(request.CultureCode, cancellationToken)).AsReadOnly();
    }
}
