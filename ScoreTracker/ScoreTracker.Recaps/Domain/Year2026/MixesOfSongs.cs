using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class MixesOfSongs
{
    private readonly IReadOnlyDictionary<Name, MixEnum> _mixes;

    public MixesOfSongs(IEnumerable<Chart> charts)
    {
        _mixes = charts.GroupBy(chart => chart.Song.Name)
            .Select(song => (Name: song.Key, Mix: song.Select(chart => chart.OriginalMix).MinBy(mix => mix.DisplayOrder())))
            .Where(song => Contracts.OlderMixes.CameOutIn.ContainsKey(song.Mix)).ToDictionary(song => song.Name, song => song.Mix);
        OlderOnes = Contracts.OlderMixes.CameOutIn.Keys.Where(mix => mix.DisplayOrder() < MixEnum.Phoenix.DisplayOrder())
            .Intersect(_mixes.Values).OrderBy(mix => mix.DisplayOrder()).ToArray();
    }

    public IReadOnlyList<MixEnum> OlderOnes { get; }

    public MixEnum? Of(Song song)
    {
        return _mixes.TryGetValue(song.Name, out var mix) ? mix : null;
    }
}
