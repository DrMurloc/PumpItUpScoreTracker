using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

internal static class MixStops
{
    private const int Usual = 32;
    private const double Gap = .7;
    private const double WideGap = 14;

    public static readonly IReadOnlyList<MixEnum> All = [.. Mixes.MainLine, .. Mixes.Beside];

    public static readonly IReadOnlyList<(string Name, int First, int Last)> Families =
    [
        .. Mixes.Collections.Reverse().Append(("Modern", Mixes.Primary.ToArray())).Select(family => Of(family, Mixes.MainLine)).Where(family => family.First >= 0),
        .. Mixes.Collections.Reverse().Prepend(("Rise", Mixes.Primary.ToArray())).Select(family => Of(family, Mixes.Beside)).Where(family => family.First >= 0)
    ];

    public static readonly IReadOnlyList<(int First, int Last)> Grounds = [(0, Mixes.MainLine.Count - 1), .. Families.Where(family => family.First >= Mixes.MainLine.Count).Select(family => (family.First, family.Last))];

    private static readonly IReadOnlyDictionary<MixEnum, int> Widths = new Dictionary<MixEnum, int>
    {
        [MixEnum.FirstDanceFloor] = 27, [MixEnum.SecondUltimateRemix] = 27, [MixEnum.ThirdObg] = 27, [MixEnum.ObgSeasonEvolution] = 27, [MixEnum.Collection] = 29, [MixEnum.PerfectCollection] = 29, [MixEnum.Extra] = 30,
        [MixEnum.Premiere] = 32, [MixEnum.Prex] = 30, [MixEnum.Rebirth] = 28, [MixEnum.Premiere2] = 39, [MixEnum.Prex2] = 37, [MixEnum.Premiere3] = 39, [MixEnum.Prex3] = 37, [MixEnum.Exceed] = 36, [MixEnum.Exceed2] = 42, [MixEnum.Zero] = 29,
        [MixEnum.Nx] = 26, [MixEnum.Nx2] = 29, [MixEnum.NxAbsolute] = 30, [MixEnum.Fiesta] = 34, [MixEnum.FiestaEx] = 27, [MixEnum.Fiesta2] = 40, [MixEnum.Prime] = 34, [MixEnum.Prime2] = 39, [MixEnum.XX] = 32, [MixEnum.Phoenix] = 42, [MixEnum.Phoenix2] = 54,
        [MixEnum.Rise] = 30, [MixEnum.RiseArcade] = 38, [MixEnum.Pro] = 26, [MixEnum.Pro2] = 32, [MixEnum.Infinity] = 40
    };

    private static readonly IReadOnlyList<(double Start, double End)> Narrow = Laid(_ => 1, Gap);

    private static readonly IReadOnlyList<(double Start, double End)> Wide = Laid(mix => Widths.GetValueOrDefault(mix, Usual), WideGap);

    public static string Place(int first, int last) => $"--x:{Narrow[first].Start.Percent()};--w:{(Narrow[last].End - Narrow[first].Start).Percent()};--wide-x:{Wide[first].Start.Percent()};--wide-w:{(Wide[last].End - Wide[first].Start).Percent()}";

    private static (string Name, int First, int Last) Of((string Name, MixEnum[] Mixes) family, IReadOnlyList<MixEnum> line)
    {
        var places = All.Select((mix, at) => (mix, at)).Where(each => line.Contains(each.mix) && family.Mixes.Contains(each.mix)).Select(each => each.at).DefaultIfEmpty(-1).ToArray();
        return (family.Name, places[0], places[^1]);
    }

    private static IReadOnlyList<(double Start, double End)> Laid(Func<MixEnum, double> widthOf, double gap)
    {
        var (places, at) = (new List<(double Start, double End)>(), 0d);
        foreach (var (mix, place) in All.Select((mix, place) => (mix, place)))
        {
            if (place > 0 && Grounds.Any(ground => ground.First == place)) at += gap;
            places.Add((at, at + widthOf(mix)));
            at += widthOf(mix);
        }

        return places.Select(place => (place.Start / at * 100, place.End / at * 100)).ToArray();
    }
}
