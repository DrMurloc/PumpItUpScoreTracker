using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public static class SampleRanking
{
    private const int Everyone = 3018;
    private const int Seed = 20;
    private const int LastKnown = 19;
    private const int NewThisWeek = 90;
    private const int KoreanEvery = 131;
    private const int FirstKorean = 37;
    private const double LowestDrawn = 19390.02;

    private static readonly string[] Begins = "Mango Quiet Late Salty Paper Rusty Velvet Hollow Lucky Tiny Sleepy Static Plum Copper Wobbly Polar Crumbly Sunday Midnight Pixel Turbo Marble Gentle Crooked Humble Frozen Loud Minty Dusty Spare Double Sudden Wooden Amber Basil Breezy Cobalt Cozy Curly Dizzy Early Fuzzy Giant Ginger Grumpy Hazel Icy Jolly Lemon Lunar Mellow Misty Nimble Peppery Plain Rapid Silver Sticky Tangled Tropic".Split(' ');

    private static readonly string[] Ends = "Panda Heel Moth Comet Noodle Otter Kettle Socks Badger Cactus Lantern Pickle Walrus Biscuit Pigeon Turnip Marmot Teapot Ferret Bagel Gecko Radish Pretzel Waffle Toucan Donut Beetle Mitten Crumpet Sandal Arrow Bracket Twist Jump Toe Stair Acorn Barrel Bumble Candle Cobbler Dumpling Fiddle Harbor Jigsaw Ladder Magpie Muffin Pebble Puddle Raccoon Thimble".Split(' ');

    private static readonly string[] Korean = ["망고너구리", "졸린수달", "종이비행기", "월요일고양이", "반짝양말", "느린달팽이", "큰주전자", "작은번개", "초록우산"];

    private static readonly string[] Countries = "South Korea|South Korea|South Korea|South Korea|Brazil|Brazil|United States|United States|United States|Indonesia|Indonesia|Chile|Spain|France|Germany|Canada|New Zealand".Split('|');

    private static readonly RecapPlayerType[] Playstyles =
    [
        RecapPlayerType.PassPusher, RecapPlayerType.PassPusher, RecapPlayerType.PassRefiner, RecapPlayerType.PassRefiner, RecapPlayerType.BalancedPlayer, RecapPlayerType.BalancedPlayer,
        RecapPlayerType.BalancedPlayer, RecapPlayerType.Competitive, RecapPlayerType.Competitive, RecapPlayerType.Perfectionist
    ];

    private static readonly int[] LeastAverage = [962_000, 970_000, 975_000, 980_000, 985_000];

    private static readonly (double Singles, double Doubles)[] Best =
    [
        (21811.4, 21502.66), (21655.02, 20987.31), (20904.55, 21310.08), (21288.16, 20410.73), (20655.18, 20934.62), (20117.92, 20861.05), (20688.02, 19240.36), (20102.47, 20215.9), (20120.11, 16884.25), (18940.5, 19702.13)
    ];

    private static readonly Known[] Knowns =
    [
        new(SamplePlayers.Nightjar, RecapPlayerType.BalancedPlayer, 17737.55, 754, 809, PlayerMark.You), new(SamplePlayers.Zeromiss, RecapPlayerType.Perfectionist, 21904.18, 1, 1), new(SamplePlayers.Haneul, RecapPlayerType.Competitive, 21688.4, 2, 4),
        new(SamplePlayers.Twistr, RecapPlayerType.PassPusher, 21471.92, 3, 2, PlayerMark.Rival), new(SamplePlayers.Neonpad, RecapPlayerType.Competitive, 21390.05, 4, 3), new(SamplePlayers.Luzia, RecapPlayerType.BalancedPlayer, 21102.77, 5, 9, PlayerMark.Community),
        new(SamplePlayers.Kaiju7, RecapPlayerType.PassPusher, 20988.31, 6, 5), new(SamplePlayers.Brackets, RecapPlayerType.PassRefiner, 20711.6, 7, 7, PlayerMark.Both), new(SamplePlayers.Mateo, RecapPlayerType.BalancedPlayer, 20540.12, 8, 6),
        new(SamplePlayers.Solene, RecapPlayerType.Perfectionist, 20122.96, 9, 12), new(SamplePlayers.Wolfgait, RecapPlayerType.PassPusher, 19870.44, 10, 8), new(SamplePlayers.Pepperjack, RecapPlayerType.BalancedPlayer, 19811.09, 11, null, PlayerMark.Community),
        new(SamplePlayers.Kiri, RecapPlayerType.PassRefiner, 19744.7, 12, 11), new(SamplePlayers.Rocio, RecapPlayerType.Competitive, 19690.25, 13, 15, PlayerMark.Rival), new(SamplePlayers.Maplebar, RecapPlayerType.BalancedPlayer, 19612.33, 14, 13, PlayerMark.Community),
        new(SamplePlayers.Halfdouble, RecapPlayerType.PassPusher, 19602.18, 15, 14, PlayerMark.Community), new(SamplePlayers.Dewi, RecapPlayerType.BalancedPlayer, 19555.06, 16, 18), new(SamplePlayers.Sndboard, RecapPlayerType.PassRefiner, 19520.91, 17, 16),
        new(SamplePlayers.Narae, RecapPlayerType.Perfectionist, 19488.67, 18, 21, PlayerMark.Community), new(SamplePlayers.Quadrant, RecapPlayerType.PassPusher, 19420.4, 19, 19), new(SamplePlayers.LongestName, RecapPlayerType.BalancedPlayer, 19390.02, 20, 17),
        new(SamplePlayers.Padawan, RecapPlayerType.BalancedPlayer, 9420.55, 2904, null), new(SamplePlayers.Otterpop, RecapPlayerType.PassRefiner, 17861.2, 688, 702, PlayerMark.Community), new(SamplePlayers.Marisol, RecapPlayerType.Competitive, 17752.9, 741, 733, PlayerMark.Community),
        new(SamplePlayers.Holdtight, RecapPlayerType.PassPusher, 17702.18, 779, 760, PlayerMark.Community), new(SamplePlayers.Jonas, RecapPlayerType.PassRefiner, 16955.3, 1204, 1350, PlayerMark.Community)
    ];

    private static readonly Lazy<IReadOnlyList<SampleEntry>> Drawn = new(Draw);

    public static IReadOnlyList<SampleEntry> All => Drawn.Value;

    public static SampleEntry Nightjar => Of(SamplePlayers.Nightjar);

    public static string Gap => $"2.35 to #{Nightjar.Place - 1}";

    public static SampleEntry Of(PlayerCard player) => All.First(entry => entry.Player == player);

    private static SampleEntry[] Draw()
    {
        var chance = new Chance(Seed);
        var known = Knowns.ToDictionary(each => each.Place - 1);
        var values = ValuesOf(known, chance);
        var before = LastWeek(known, chance);
        var named = 0;
        return values.Select((value, at) =>
        {
            var who = known.GetValueOrDefault(at);
            var korean = who == null && at % KoreanEvery == FirstKorean ? Korean[at / KoreanEvery % Korean.Length] : null;
            var name = who?.Player.Name ?? korean ?? NameFrom(named++, chance);
            var playstyle = who?.Playstyle ?? chance.Pick(Playstyles);
            var (near, far) = (40 + chance.Next() * 260, 300 + chance.Next() * 1300);
            var (singles, doubles) = at < Best.Length ? Best[at] : who?.Player == SamplePlayers.Nightjar ? (17650.95, 17388.67) : chance.Next() < .55 ? (value - near, value - far) : (value - far, value - near);
            var country = who != null ? null : korean != null ? Countries[0] : chance.Pick(Countries);
            var face = who == null && chance.Next() < .68 ? SamplePlayers.Faces[(int)(chance.Next() * 16) % SamplePlayers.Faces.Count] : null;
            var average = who?.Player == SamplePlayers.Nightjar ? 979_496 : (int)Math.Floor(LeastAverage[(int)playstyle] + chance.Next() * 4999 + .5);
            return new SampleEntry(who?.Player ?? SamplePlayers.From(country!, name) with { Picture = face }, MixEnum.Phoenix2)
            {
                Place = at + 1, Was = before[at], Mark = who?.Mark ?? PlayerMark.None, Playstyle = playstyle, Pumbility = Lower(value), Singles = Lower(Cents(singles)), Doubles = Lower(Cents(doubles)), Average = average
            };
        }).ToArray();
    }

    private static double[] ValuesOf(IReadOnlyDictionary<int, Known> known, Chance chance)
    {
        var values = new double[Everyone];
        foreach (var (at, who) in known) values[at] = who.Pumbility;
        values[752] = 17739.9;
        values[Everyone - 1] = 8612.35;
        var given = Enumerable.Range(0, Everyone).Where(at => values[at] > 0).ToArray();
        foreach (var (from, to) in given.Zip(given.Skip(1)))
        {
            var (first, drop, length, bend) = (values[from], values[from] - values[to], (double)(to - from), to - from > 1000 ? .57 : 0);
            double Curve(int at) => from == LastKnown ? first - drop * Math.Log((at + 1) / 20.0) / Math.Log((to + 1) / 20.0) : first - drop * ((1 - bend) * (at - from) / length + bend * Math.Pow((at - from) / length, 2));
            for (var at = from + 1; at < to; at++) values[at] = Cents(Curve(at) + (chance.Next() - .5) * .7 * (Curve(at) - Curve(at + 1)));
        }

        return values;
    }

    private static int?[] LastWeek(IReadOnlyDictionary<int, Known> known, Chance chance)
    {
        var before = new int?[Everyone];
        foreach (var (at, who) in known) before[at] = who.Was;
        var taken = known.Values.Select(who => who.Was).OfType<int>().ToHashSet();
        var fresh = known.Where(each => each.Value.Was == null).Select(each => each.Key).ToHashSet();
        while (fresh.Count < NewThisWeek)
        {
            var at = 40 + (int)Math.Floor(chance.Next() * (Everyone - 41));
            if (!known.ContainsKey(at)) fresh.Add(at);
        }

        var gone = new HashSet<int>();
        while (gone.Count < NewThisWeek) gone.Add(30 + (int)Math.Floor(chance.Next() * (Everyone - 60)));
        var place = 0;
        foreach (var at in Enumerable.Range(0, Everyone).Select(at => (At: at, Key: at + (chance.Next() - .5) * (1 + at * .09))).ToArray().OrderBy(each => each.Key).Select(each => each.At).Where(at => before[at] == null && !fresh.Contains(at)))
        {
            do place++;
            while (taken.Contains(place) || gone.Contains(place));
            before[at] = place;
        }

        return before;
    }

    private static string NameFrom(int number, Chance chance)
    {
        var at = number * 1787 % (Begins.Length * Ends.Length);
        var name = Begins[at / Ends.Length] + Ends[at % Ends.Length];
        return chance.Next() switch
        {
            < .42 => name.ToUpperInvariant(),
            < .8 => name,
            < .92 => name.ToLowerInvariant(),
            _ => $"{name}{10 + (int)Math.Floor(chance.Next() * 90)}"
        };
    }

    private static double Lower(double value) => value > LowestDrawn ? Cents(LowestDrawn + (value - LowestDrawn) * .52) : value;

    private static double Cents(double value) => Math.Floor(value * 100 + .5) / 100;

    private sealed record Known(PlayerCard Player, RecapPlayerType Playstyle, double Pumbility, int Place, int? Was, PlayerMark Mark = PlayerMark.None);
}

internal sealed class Chance(int seed)
{
    private int _seed = seed;

    public double Next()
    {
        unchecked
        {
            _seed += 0x6D2B79F5;
            var mixed = (_seed ^ (int)((uint)_seed >> 15)) * (1 | _seed);
            mixed = (mixed + (mixed ^ (int)((uint)mixed >> 7)) * (61 | mixed)) ^ mixed;
            return (uint)(mixed ^ (int)((uint)mixed >> 14)) / 4294967296.0;
        }
    }

    public T Pick<T>(IReadOnlyList<T> from) => from[(int)Math.Floor(Next() * from.Count)];
}
