using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Storybook;

public static class SampleTrails
{
    private static readonly IReadOnlyDictionary<string, MixEnum> Mixes = Enum.GetValues<MixEnum>().ToDictionary(mix => mix.GetShortName());

    private static readonly IReadOnlyDictionary<string, PhoenixPlate?> Plates = new Dictionary<string, PhoenixPlate?> { ["FG"] = PhoenixPlate.FairGame, ["TG"] = PhoenixPlate.TalentedGame, ["MG"] = PhoenixPlate.MarvelousGame, ["SG"] = PhoenixPlate.SuperbGame };

    public static readonly IReadOnlyDictionary<MixEnum, int?> Years = new Dictionary<MixEnum, int?>
    {
        [MixEnum.PerfectCollection] = 2000, [MixEnum.Extra] = 2001, [MixEnum.Premiere] = 2001, [MixEnum.Prex] = 2001, [MixEnum.Rebirth] = 2002, [MixEnum.Premiere2] = 2002, [MixEnum.Prex2] = 2002, [MixEnum.Premiere3] = 2003, [MixEnum.Prex3] = 2003,
        [MixEnum.Exceed] = 2004, [MixEnum.Exceed2] = 2004, [MixEnum.Zero] = 2006, [MixEnum.Nx] = 2006, [MixEnum.Nx2] = 2007, [MixEnum.NxAbsolute] = 2008, [MixEnum.Fiesta] = 2010, [MixEnum.FiestaEx] = 2011, [MixEnum.Fiesta2] = 2012, [MixEnum.Prime] = 2014,
        [MixEnum.Prime2] = 2016, [MixEnum.XX] = 2019, [MixEnum.Phoenix] = 2023, [MixEnum.Phoenix2] = 2026, [MixEnum.Rise] = 2025, [MixEnum.RiseArcade] = 2026, [MixEnum.Infinity] = 2013
    };

    public static readonly IReadOnlyList<ChartTrail> Slam =
    [
        S("Slam", "ANDAMIRO", "Perfect..Prex, Premiere 2..Prex 3: Normal 4 | Exceed..XX, Infinity: 3 | Phoenix, Phoenix 2: 5"),
        S("Slam", "ANDAMIRO", "Perfect..Prex, Premiere 2..Prex 3: Hard 6 | Exceed..Zero: 5 | NX..XX, Infinity: 6 | Phoenix, Phoenix 2: 7", "Phoenix 2 996,412 SG"),
        S("Slam", "HP", "Fiesta EX..Phoenix 2, Infinity: 9", "Phoenix 997,305 SG"),
        S("Slam", "ANDAMIRO", "Extra: 4 | Premiere, Prex, Premiere 2..Premiere 3: 9 | Prex 3: Crazy 9 | Exceed: 12 | Exceed 2, Zero: 15 | NX: 16 | NX2: 18 | NXA..Prime 2, Infinity: 17 | XX..Phoenix 2: 18", "Exceed 2 B broken | NXA A | Prime 2 S | Phoenix 965,880 MG | Phoenix 2 978,340 MG"),
        S("Slam", "HP", "NXA..Prime 2, Infinity: 18 | XX: 19 | Phoenix, Phoenix 2: 20", "XX S | Phoenix 2 951,206 broken"),
        D("Slam", "ANDAMIRO", "Perfect..Prex, Premiere 2..Premiere 3: 6 | Prex 3: Freestyle 6 | Exceed: 5 | Exceed 2..XX, Infinity: 6 | Phoenix: 9 | Phoenix 2: 10"),
        D("Slam", "KANG2", "Exceed: 17 | Exceed 2, Zero: 19 | NX..Prime 2, Infinity: 20 | XX: 21 | Phoenix, Phoenix 2: 22", "XX SS | Phoenix 2 931,774 FG"),
        D("Slam", "HUGE", "Prime 2, XX: 23 | Phoenix, Phoenix 2: 24"),
        CoOp("Slam", "SUNNY", "Phoenix, Phoenix 2: 2"),
        D("Slam", "HP", "NXA, Infinity: 19"),
        S("Slam", "HARU-KAZE", "Infinity: 13"), S("Slam", "HARU-KAZE", "Infinity: 15"), D("Slam", "HARU-KAZE", "Infinity: 13"), D("Slam", "HARU-KAZE", "Infinity: 16"), CoOp("Slam", "HARU-KAZE", "Infinity: 17")
    ];

    public static readonly IReadOnlyList<ChartTrail> Passacaglia =
    [
        S("Passacaglia", "HP", "Fiesta 2..Phoenix 2, Rise, Rise Arcade: 4"), S("Passacaglia", "HP", "Fiesta 2..XX, Rise: 7 | Phoenix, Phoenix 2, Rise Arcade: 8"),
        S("Passacaglia", "HP", "Fiesta 2..Prime 2: 10 | XX: 11 | Phoenix, Phoenix 2, Rise, Rise Arcade: 12", "Phoenix 2 997,164 SG"), S("Passacaglia", "SANDSTORM", "Fiesta 2..Prime 2: 16 | XX..Phoenix 2, Rise, Rise Arcade: 17", "Phoenix 981,290 MG | Phoenix 2 986,035 MG"),
        S("Passacaglia", "BPM", "Fiesta 2..Prime 2: 20 | XX..Phoenix 2, Rise, Rise Arcade: 19"), D("Passacaglia", "HP", "Fiesta 2..Prime 2: 12 | XX: 13 | Phoenix: 14 | Phoenix 2, Rise Arcade: 15"),
        D("Passacaglia", "SANDSTORM", "Fiesta 2..Prime 2: 17 | XX..Phoenix 2, Rise Arcade: 18", "Phoenix 980,118 TG | Phoenix 2 990,452 MG"), D("Passacaglia", "WINDFORCE", "Fiesta 2..Phoenix 2, Rise Arcade: 22", "XX A | Phoenix 2 948,903 TG"),
        D("Passacaglia", "EXC", "Fiesta 2..Prime 2: 24 | XX..Phoenix 2, Rise Arcade: 23"), D("Passacaglia", "AbySS", "Phoenix, Phoenix 2, Rise Arcade: 25"),
        .. new[] { 6, 8, 10, 15, 20, 22 }.Select(level => S("Passacaglia", "DOOM", $"Infinity: {level}")), .. new[] { 6, 14, 19, 24 }.Select(level => D("Passacaglia", "H. FELKER", $"Infinity: {level}")), CoOp("Passacaglia", "H. FELKER", "Infinity: 17", players: 3),
        S("Passacaglia", "HP", "Fiesta 2: 19"), .. new[] { 15, 18, 22, 23 }.Select(level => Of("Passacaglia", ChartType.HalfDouble, null, $"Rise: {level}"))
    ];

    public static readonly ChartTrail SlamS18 = Slam[3];

    public static readonly ChartTrail ExtravaganzaS13 = S("Extravaganza", "ANDAMIRO", "2nd, 3rd, Collection..Prex, Premiere 2..Prex 3: Crazy 5 | Exceed: 10 | Exceed 2, Zero: 11 | NX, NX2: 12 | NXA..Prime 2, Infinity: 11 | XX: 12 | Phoenix, Phoenix 2, Rise, Rise Arcade: 13");

    public static readonly ChartTrail ExtravaganzaS11 = S("Extravaganza", "ANDAMIRO", "3rd, Collection..Prex, Premiere 2..Prex 3: Hard 8 | Exceed: 6 | Exceed 2: 7 | Zero: 8 | NX..NXA: 10 | Fiesta..Prime 2, Infinity: 9 | XX: 10 | Phoenix, Phoenix 2, Rise, Rise Arcade: 11", "Exceed 2 SS");

    public static readonly ChartTrail BeeS19 = S("Bee", "BPM", "NX, NX2: 18 | NXA..Phoenix 2, Infinity, Rise, Rise Arcade: 19");

    public static readonly ChartTrail StormS2 = S("Storm", null, "Zero..NX2: 2 | NXA..Fiesta 2: 3 | Phoenix, Phoenix 2: 2");

    public static readonly ChartTrail NineteenFiftyS16 = S("1950", "IMBA", "Prime: 16");

    public static readonly ChartTrail NineteenFortyEight = Of("1948", ChartType.HalfDouble, null, "Rise: 28");

    public static readonly ChartTrail BeatOfTheWar = Of("Beat of The War", ChartType.HalfDouble, "ANDAMIRO", "Premiere 3, Prex 3: 9 | Infinity: 9");

    public static readonly ChartTrail NewOne = D("1948", "EXC", "Phoenix 2: 24");

    public static readonly ChartTrail NeoCatharsis = D("Neo Catharsis", "FEFEMZ & EXC", "Phoenix, Phoenix 2: 28");

    public static readonly ChartTrail Nobody = new(SampleCharts.Digitalis with { Song = SampleCharts.Digitalis.Song with { Artist = "Unknown" } }, [new TrailStop(MixEnum.Phoenix2, SampleCharts.Digitalis.Level)]);

    public static readonly IReadOnlyList<ChartTrail> AllOf1948 =
    [
        S("1948", "EXC", "Phoenix, Phoenix 2, Rise, Rise Arcade: 18"), S("1948", "EXC", "Phoenix, Phoenix 2, Rise, Rise Arcade: 21", "Phoenix 2 961,480 TG"), S("1948", "EXC", "Phoenix, Phoenix 2, Rise, Rise Arcade: 24"),
        S("1948", "EXC", "Phoenix, Phoenix 2, Rise, Rise Arcade: 26"), D("1948", "EXC", "Phoenix, Phoenix 2, Rise Arcade: 24", "Phoenix 940,233 TG"), D("1948", "EXC", "Phoenix, Phoenix 2, Rise Arcade: 27", "Phoenix 2 861,904 broken"),
        D("1948", "EXC", "Phoenix, Phoenix 2, Rise Arcade: 29"), .. new[] { 24, 26, 28 }.Select(level => Of("1948", ChartType.HalfDouble, null, $"Rise: {level}"))
    ];

    public static readonly IReadOnlyList<ChartTrail> FortyFiveRpm =
    [
        S("45RPM & Eun Ji Won Mix", "ANDAMIRO", "NXA..Fiesta 2: 11"), D("45RPM & Eun Ji Won Mix", "BPM", "NXA..Fiesta 2: 14"), Of("45RPM & Eun Ji Won Mix", ChartType.DoublePerformance, "ANDAMIRO", "NXA..Fiesta 2: 5")
    ];

    public static ChartTrail Visited(this ChartTrail trail) => trail with { Stops = trail.Stops.Select(stop => stop with { Best = null }).ToArray() };

    public static ChartItem In(this ChartTrail trail, MixEnum mix)
    {
        var stop = trail.Stops.First(stop => stop.Mix == mix);
        return new ChartItem(trail.Chart with { Mix = mix, Level = stop.Level, Slot = stop.Slot, PlayerCountOverride = trail.Chart.PlayerCount }, mix)
        {
            Score = stop.Best, Trail = trail.Stops, SongHref = "#", ShowCredits = true,
            Yours = stop.Best is { } best ? [best.Result.IsBroken ? trail.Stops.Any(other => other.Best is { Result.IsBroken: false }) ? ChartState.PassedElsewhere : ChartState.Played : ChartState.Passed] : trail.Stops.Any(other => other.Best is { Result.IsBroken: false }) ? [ChartState.PassedElsewhere] : []
        };
    }

    private static ChartTrail S(string song, string? steps, string life, string bests = "") => Of(song, ChartType.Single, steps, life, bests);

    private static ChartTrail D(string song, string? steps, string life, string bests = "") => Of(song, ChartType.Double, steps, life, bests);

    private static ChartTrail CoOp(string song, string? steps, string life, int players = 2) => Of(song, ChartType.CoOp, steps, life, "", players);

    private static ChartTrail Of(string song, ChartType type, string? steps, string life, string bests = "", int? players = null)
    {
        var best = bests.Split(" | ", StringSplitOptions.RemoveEmptyEntries).Select(BestFrom).ToDictionary(each => each.Mix, each => each.Best);
        var stops = life.Split(" | ").SelectMany(part => StopsFrom(part)).Select(stop => stop with { Best = best.GetValueOrDefault(stop.Mix) }).OrderBy(stop => stop.Mix.DisplayOrder()).ToArray();
        var newest = stops.LastOrDefault(stop => !stop.Mix.IsBesideTheMainLine()) ?? stops[^1];
        var known = SampleSongs.FromOlderMixes.First(each => each.Name == song);
        return new ChartTrail(SampleCharts.New(known, type, newest.Level) with { Mix = newest.Mix, OriginalMix = stops[0].Mix, Slot = newest.Slot, StepArtist = steps, PlayerCountOverride = players }, stops);
    }

    private static IEnumerable<TrailStop> StopsFrom(string part)
    {
        var (mixes, level) = (part[..part.LastIndexOf(':')], part[(part.LastIndexOf(':') + 2)..].Split(' '));
        var slot = level.Length > 1 ? Enum.Parse<LegacySlot>(level[0]) : (LegacySlot?)null;
        return mixes.Split(", ").SelectMany(Stretch).Select(mix => new TrailStop(mix, int.Parse(level[^1])) { Slot = slot });
    }

    private static IEnumerable<MixEnum> Stretch(string words)
    {
        var ends = words.Split("..").Select(name => Mixes[name]).ToArray();
        return ends.Length == 1 ? ends : Components.Mixes.MainLine.SkipWhile(mix => mix != ends[0]).TakeWhile(mix => mix.DisplayOrder() <= ends[1].DisplayOrder());
    }

    private static (MixEnum Mix, ScoreEntry Best) BestFrom(string words)
    {
        var mix = Mixes.Keys.Where(name => words.StartsWith($"{name} ", StringComparison.Ordinal)).MaxBy(name => name.Length)!;
        var rest = words[(mix.Length + 1)..].Split(' ');
        var isBroken = rest[^1] == "broken";
        return (Mixes[mix], int.TryParse(rest[0].Replace(",", ""), out var number)
            ? new ScoreEntry(number, isBroken ? ScoreResult.Broken : Plates[rest[1]])
            : new ScoreEntry(Enum.Parse<XXLetterGrade>(rest[0]), isBroken: isBroken));
    }
}
