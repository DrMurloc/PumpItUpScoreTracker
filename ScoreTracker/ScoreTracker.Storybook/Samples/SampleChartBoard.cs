using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public static class SampleChartBoard
{
    private const int Everyone = 1204;
    private const int Seed = 11;
    private const int Lowest = 612_000;
    private const int Highest = 1_000_000;

    private static readonly Dictionary<PlayerCard, int> Known = new() { [SamplePlayers.Nightjar] = 988_643, [SamplePlayers.Twistr] = 987_220, [SamplePlayers.Zeromiss] = Highest };

    private static readonly Lazy<IReadOnlyList<SampleEntry>> Drawn = new(Draw);

    public static IReadOnlyList<SampleEntry> CapriceOfDjOtada => Drawn.Value;

    public static ScoreEntry Of(SampleEntry entry) => new(entry.Score, entry.Plate ?? Likely(entry.Score));

    internal static PhoenixPlate Likely(int score) => score switch
    {
        Highest => PhoenixPlate.PerfectGame, >= 999_000 => PhoenixPlate.UltimateGame, >= 996_500 => PhoenixPlate.ExtremeGame, >= 992_000 => PhoenixPlate.SuperbGame, >= 985_000 => PhoenixPlate.MarvelousGame,
        >= 965_000 => PhoenixPlate.TalentedGame, >= 930_000 => PhoenixPlate.FairGame, _ => PhoenixPlate.RoughGame
    };

    private static SampleEntry[] Draw()
    {
        var chance = new Chance(Seed);
        var world = SampleRanking.All;
        var some = world.Select(entry => (Entry: entry, Key: Known.ContainsKey(entry.Player) ? -1 : chance.Next())).ToArray().OrderBy(each => each.Key).Take(Everyone).Select(each => each.Entry).ToArray();
        var scored = some.Select(entry => entry with { Was = null, Mark = PlayerMark.None, Score = Known.TryGetValue(entry.Player, out var known) ? known : ScoreOf(entry.Place!.Value / (double)world.Count, chance) }).ToArray();
        var places = scored.GroupBy(entry => entry.Score).OrderByDescending(group => group.Key).ToArray();
        var place = 1;
        return places.SelectMany(group =>
        {
            var shared = place;
            place += group.Count();
            return group.Select(entry => entry with { Place = shared });
        }).ToArray();
    }

    private static int ScoreOf(double rank, Chance chance) =>
        (int)Math.Clamp(Math.Floor(Highest - (500 + 98_000 * Math.Pow(rank, 1.5)) * Math.Exp((chance.Next() - .5) * 1.9) + .5), Lowest, Highest);
}
