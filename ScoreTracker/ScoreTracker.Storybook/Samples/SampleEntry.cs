using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public sealed record SampleEntry(PlayerCard Player, MixEnum Mix) : BoardEntry(Player, Mix)
{
    public RecapPlayerType? Playstyle { get; init; }

    public double Singles { get; init; }

    public double Doubles { get; init; }

    public double Pumbility { get; init; }

    public int Average { get; init; }

    public int Score { get; init; }

    public PhoenixPlate? Plate { get; init; }

    public static SampleEntry With(PlayerCard player, int? place, int score, PhoenixPlate? plate = null) => new(player, MixEnum.Phoenix2) { Place = place, Score = score, Plate = plate };
}
