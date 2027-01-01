using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

[Says("Everything that’s true about a song in a list.")]
public sealed record SongItem([property: Says("Its picture, its name and its artist, and for the Table its BPM and its length.")] Song Song, [property: Says("The mix in view: the brightest mark of its strip.")] MixEnum Mix,
    [property: Says("Every mix it was on, in any order.")] IReadOnlyCollection<MixEnum> Mixes)
{
    [Says("Where its name leads: its page.")]
    public string Href { get; init; } = "#";

    [Says("The year of its first mix. It stands behind that mix’s name.")]
    public int? Since { get; init; }

    [Says("The charts that fit what was asked, each on the mix it’s read on. They’re the bubbles, and what’s true about you is the line under each. With nothing asked over several mixes, hand over those of the mix in view.")]
    public IReadOnlyList<ChartItem> Charts { get; init; } = [];

    [Says("Its other charts: only their numbers.")]
    public IReadOnlyList<ChartItem> Others { get; init; } = [];

    [Says("Once something is asked: the mixes of the charts that fit. The strip’s other marks get darker, and the other charts lose their “Not on Phoenix 2”.")]
    public IReadOnlyCollection<MixEnum>? Lit { get; init; }
}
