using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetMixChannelsHandler : IRequestHandler<GetMixChannelsQuery, IReadOnlyList<MixChannelRecord>>
{
    private readonly IChartRepository _charts;

    public GetMixChannelsHandler(IChartRepository charts)
    {
        _charts = charts;
    }

    public async Task<IReadOnlyList<MixChannelRecord>> Handle(GetMixChannelsQuery request,
        CancellationToken cancellationToken)
    {
        var charts = await _charts.GetCharts(request.Mix, cancellationToken: cancellationToken);
        return charts
            .Where(c => c.Song.Channel != null)
            .GroupBy(c => c.Song.Channel!.Value)
            .OrderBy(g => g.Key)
            .Select(g => new MixChannelRecord(request.Mix, g.Key,
                g.Select(c => c.Song.Name).Distinct(new NameComparer()).Count(), g.Count()))
            .ToArray();
    }

    private sealed class NameComparer : IEqualityComparer<Name>
    {
        public bool Equals(Name x, Name y)
        {
            return x.ToString().Equals(y.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        public int GetHashCode(Name obj)
        {
            return StringComparer.OrdinalIgnoreCase.GetHashCode(obj.ToString());
        }
    }
}

internal sealed class SetSongChannelHandler : IRequestHandler<SetSongChannelCommand>
{
    private readonly ISongMixRepository _songMixes;

    public SetSongChannelHandler(ISongMixRepository songMixes)
    {
        _songMixes = songMixes;
    }

    public Task Handle(SetSongChannelCommand request, CancellationToken cancellationToken)
    {
        return _songMixes.SetChannel(request.Mix, request.SongId, request.Channel, cancellationToken);
    }
}
