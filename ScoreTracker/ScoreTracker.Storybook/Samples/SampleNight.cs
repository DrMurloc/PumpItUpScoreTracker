using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public sealed record SampleNight(PlayerCard Player, int Charts, double Level, string Downtime, string Date, bool HasVideo, int Points) : BoardEntry(Player, MixEnum.Phoenix2)
{
    public static readonly IReadOnlyList<SampleNight> Fall =
    [
        new(SamplePlayers.Twistr, 35, 22.91, "23:12", "12 Oct", true, 52_870) { Place = 1, Mark = PlayerMark.Rival }, new(SamplePlayers.Neonpad, 34, 22.58, "27:31", "4 Oct", true, 48_215) { Place = 2 },
        new(SamplePlayers.Brackets, 33, 22.40, "31:05", "18 Oct", false, 44_902) { Place = 3, Mark = PlayerMark.Both }, new(SamplePlayers.Nightjar, 36, 22.32, "30:38", "19 Oct", false, 42_587) { Place = 4, Mark = PlayerMark.You },
        new(SamplePlayers.Kaiju7, 35, 20.87, "33:48", "11 Oct", true, 41_377) { Place = 5 }, new(SamplePlayers.Luzia, 31, 20.66, "36:52", "5 Oct", false, 34_158) { Place = 6, Mark = PlayerMark.Community }
    ];
}
