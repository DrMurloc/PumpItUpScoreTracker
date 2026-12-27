using System.Globalization;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public sealed record SampleSessions(IReadOnlyList<SkylineStreet> Streets, int Count)
{
    private static readonly DateOnly First = new(2026, 8, 23);

    private static readonly int[] Sizes = [31, 12, 27, 22, 6, 19, 30, 24, 14, 33, 18, 15, 21, 13, 17, 6, 12, 23, 24, 11, 3, 22, 8, 15, 21, 16, 19, 9, 14, 15, 25, 23, 27, 26, 19, 21, 11, 1, 10, 38];

    public static readonly SampleSessions Forty = Of(Sizes,
        Singles((10, 1), (11, 2), (12, 7), (13, 8), (14, 11), (15, 26), (16, 43), (17, 31), (18, 42), (19, 32), (20, 39), (21, 18), (22, 1), (23, 0)),
        Doubles((13, 6), (14, 12), (15, 18), (16, 27), (17, 38), (18, 78), (19, 58), (20, 74), (21, 65), (22, 37), (23, 29), (24, 4)).Prepend(Low("Doubles", ChartType.Double, 12, 5)).Append(CoOps(9)));

    public static readonly SampleSessions Begun = Of([6, 3], Singles((4, 2), (5, 1), (6, 2), (7, 1), (9, 0)), Doubles((5, 1), (6, 2), (8, 0)));

    public static readonly SampleSessions AllAtOnce = Of([768],
        Singles((13, 11), (14, 14), (15, 47), (16, 66), (17, 83), (18, 69), (19, 58), (20, 54), (21, 40), (22, 33), (23, 8), (24, 2), (25, 0)).Prepend(Low("Singles", ChartType.Single, 12, 61)),
        Doubles((13, 9), (14, 21), (15, 27), (16, 25), (17, 18), (18, 28), (19, 16), (20, 24), (21, 13), (22, 8), (23, 4), (24, 3)).Prepend(Low("Doubles", ChartType.Double, 12, 15)).Append(CoOps(11)));

    public static readonly SampleSessions TheMost = Of([.. Enumerable.Range(0, 111).Select(at => Sizes[at * 7 % Sizes.Length] + 3)],
        Singles((14, 98), (15, 131), (16, 147), (17, 154), (18, 152), (19, 146), (20, 139), (21, 121), (22, 96), (23, 58), (24, 21), (25, 6)).Prepend(Low("Singles", ChartType.Single, 13, 236)),
        Doubles((14, 54), (15, 83), (16, 97), (17, 112), (18, 141), (19, 134), (20, 138), (21, 127), (22, 118), (23, 89), (24, 63), (25, 30), (26, 9)).Prepend(Low("Doubles", ChartType.Double, 13, 142)).Append(CoOps(88)));

    public static readonly SampleSessions MostlyDoubles = Of([31, 2, 19, 24, 5, 9, 8, 11, 3],
        [], Doubles((14, 1), (16, 4), (17, 10), (18, 38), (19, 24), (20, 27), (21, 9), (22, 5), (23, 1), (24, 0)).Prepend(new Tower(ChartType.Single, null, "Singles", null, 6)).Append(CoOps(3)));

    public int Last => Count - 1;

    public IReadOnlyList<SessionBar> Bars { get; } = BarsOf(Streets.SelectMany(street => street.Towers).SelectMany(tower => tower.Lights).ToArray(), Count);

    public int NewIn(int session) => Bars[session].New;

    public IReadOnlyList<NightColumn> Night(int session) => Streets.SelectMany(street => street.Towers).Select(tower => new NightColumn(tower.Type, tower.Lights.Count(light => light.Session == session), tower.Lights.Count(light => light.Better.Contains(session)))).ToArray();

    public static IReadOnlyList<NightColumn> OneNight(string singles, string doubles, string betterSingles = "", string betterDoubles = "") => [.. Columns(ChartType.Single, singles, betterSingles), .. Columns(ChartType.Double, doubles, betterDoubles)];

    public static string DayOf(int session) => First.AddDays(session * 7 / 3).ToString("d MMM", CultureInfo.InvariantCulture);

    public IReadOnlyList<SkylineStreet> WithOnly(int many, int session) => Streets.Select(street => street with { Towers = street.Towers.Select(tower => tower with { Lights = tower.Lights.Where(light => light.Session < session || light.Session == session && light.Turn < many).ToArray() }).ToArray() }).ToArray();

    private static SampleSessions Of(int[] sizes, IEnumerable<Tower> singles, IEnumerable<Tower> doubles)
    {
        var towers = singles.Select(tower => (Street: "Singles", Tower: tower)).Concat(doubles.Select(tower => (Street: "Doubles", Tower: tower))).ToArray();
        var lights = towers.Select(_ => new List<TowerLight>()).ToArray();
        double all = towers.Sum(each => each.Tower.Many), sized = sizes.Sum();
        for (int session = 0, until = 0, pass = 0; session < sizes.Length; session++)
        {
            until += sizes[session];
            for (var turn = 0; pass < Math.Round(until / sized * all); pass++, turn++)
            {
                var next = Enumerable.Range(0, towers.Length).Where(at => lights[at].Count < towers[at].Tower.Many).MaxBy(at => Behind(towers[at].Tower, lights[at].Count, (pass + 1) / all));
                lights[next].Add(new TowerLight(session, turn) { Better = BetterAfter(session, sizes.Length, pass * 31 % 97) });
            }
        }

        return new SampleSessions(towers.Select((each, at) => (each.Street, Tower: new FolderTower(each.Tower.Name, each.Tower.Type, lights[at]) { Level = each.Tower.Level, Sign = each.Tower.Sign })).GroupBy(each => each.Street, each => each.Tower)
            .Select(street => new SkylineStreet(street.Key, street.ToArray())).ToArray(), sizes.Length);
    }

    private static SessionBar[] BarsOf(TowerLight[] lights, int count)
    {
        var (fresh, better) = (lights.CountBy(light => light.Session).ToDictionary(), lights.SelectMany(light => light.Better).CountBy(session => session).ToDictionary());
        return Enumerable.Range(0, count).Select(session => new SessionBar(fresh.GetValueOrDefault(session), better.GetValueOrDefault(session), $"Session {session + 1}, {DayOf(session)}: {(fresh.GetValueOrDefault(session) == 1 ? "1 new pass" : $"{fresh.GetValueOrDefault(session):N0} new passes")}")).ToArray();
    }

    private static IEnumerable<NightColumn> Columns(ChartType type, string fresh, string better) => fresh.Zip(better.PadRight(fresh.Length, '0'), (many, improved) => new NightColumn(type, many - '0', improved - '0'));

    private static double Behind(Tower tower, int passed, double part) => tower.Many * Math.Pow(part, tower.Level is > 20 ? 1.6 : 1) - passed;

    private static int[] BetterAfter(int session, int sessions, int mixed) => mixed % 7 > 1 ? [] : new[] { session + 1 + mixed % 11, session + 9 + mixed % 17 }.Where(later => later < sessions).ToArray();

    private static IEnumerable<Tower> Singles(params (int Level, int Many)[] folders) => folders.Select(folder => new Tower(ChartType.Single, folder.Level, $"Single {folder.Level}", null, folder.Many));

    private static IEnumerable<Tower> Doubles(params (int Level, int Many)[] folders) => folders.Select(folder => new Tower(ChartType.Double, folder.Level, $"Double {folder.Level}", null, folder.Many));

    private static Tower Low(string type, ChartType of, int level, int many) => new(of, null, $"{type} up to {level}", $"to {level}", many);

    private static Tower CoOps(int many) => new(ChartType.CoOp, null, "Co-op", "Co-op", many);

    private sealed record Tower(ChartType Type, int? Level, string Name, string? Sign, int Many);
}
