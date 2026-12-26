using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.Storybook.Frame;

namespace ScoreTracker.Storybook.Examples.Panel;

public sealed partial class TheTopFew
{
    private static readonly Column<SampleEntry>[] _whole = [new("PUMBILITY", entry => entry.Score)];

    private static readonly IReadOnlyDictionary<string, SampleEntry[]> October = new Dictionary<string, SampleEntry[]>
    {
        ["Singles"] = [At(SamplePlayers.Twistr, 1, 2, 4_468), At(SamplePlayers.Luzia, 2, 1, 4_424), At(SamplePlayers.Brackets, 3, 3, 4_390), At(SamplePlayers.Nightjar, 23, 28, 4_236)],
        ["Doubles"] = [At(SamplePlayers.Haneul, 1, 1, 4_977), At(SamplePlayers.Neonpad, 2, 4, 4_940), At(SamplePlayers.Luzia, 3, 2, 4_913), At(SamplePlayers.Nightjar, 44, 41, 4_120)]
    };

    [CascadingParameter]
    public Holds<string> Type { get; set; } = null!;

    private SampleEntry[] _top => October[Type.Now][..3];

    private SampleEntry _you => October[Type.Now][3];

    private static SampleEntry At(PlayerCard player, int place, int was, int score) => SampleEntry.With(player, place, score) with { Was = was, Mark = SampleRanking.Of(player).Mark };
}
