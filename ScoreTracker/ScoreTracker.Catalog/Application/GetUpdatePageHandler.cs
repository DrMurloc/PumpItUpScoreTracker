using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Mixes;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetUpdatePageHandler(MixReader mixes) : IRequestHandler<GetUpdatePageQuery, UpdateAtAnAddress>
{
    public async Task<UpdateAtAnAddress> Handle(GetUpdatePageQuery request, CancellationToken cancellationToken)
    {
        var onFile = await mixes.Read(cancellationToken);
        var mix = onFile.On(request.Mix);
        var at = mix.Updates.Select(update => update.Name.Version).ToList().FindIndex(name => name.Equals(request.Update, StringComparison.OrdinalIgnoreCase));
        return at <= 0 ? new UpdateAtAnAddress(null, at == 0) : new UpdateAtAnAddress(PageOf(onFile, mix, at));
    }

    private static UpdatePage PageOf(MixesOnFile onFile, MixOnFile mix, int at)
    {
        var update = mix.Updates[at];
        var songs = update.Songs.ToLookup(song => mix.IsNewWith(song, update.Name));
        var charts = onFile.ByName(update.Songs.SelectMany(song => song.Charts), chart => chart.Song).ToArray();
        var fresh = charts.Where(mix.WasNeverSeenBefore).ToArray();
        return new UpdatePage(update.Name, onFile.Listed(songs[true]), onFile.Listed(songs[false]))
        {
            NeverSeenBefore = fresh.Length,
            Hardest = (fresh.Length > 0 ? fresh : charts).Where(chart => chart.Type != ChartType.CoOp).MaxBy(chart => (int)chart.Level),
            Before = Beside(at - 1), After = Beside(at + 1)
        };

        UpdateInShort? Beside(int other)
        {
            return other < mix.Updates.Count ? onFile.InShort(mix.Updates[other], other == 0) : null;
        }
    }
}
