using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public static class SampleSongLines
{
    public const double NineteenFiftyLasts = 120;
    public const double ParadoxxLasts = 157;

    public static readonly IReadOnlyList<SongBar> NineteenFifty = Read(
        "11 33* 33* 39* 39* 33* 33* 89* 44* 56* 56* 72* 50* 39* 83* 61* 28 22 72 56 50 22 33 67 50 44 56 56 61 61 78 61 28 72 67 67 44 0 6 0 6 0 0 0 44 67 39 50 56 44 39 72* 100* 94* 11* 100* 61* 44* 67* 56 56 67 50 44 61 83 33 22 50 83* 72* 67* 17* 39* 56* 44* 67* 67* 39* 50* 89! 78! 89! 67! 100! 67! 83! 22! 0! 0");

    public static readonly IReadOnlyList<SongBar> Paradoxx = Read(
        "19 50 46 46 31 50 73 73 77 81* 100* 92* 96* 54 39 46 50 46 89! 96! 100! 96! 100! 54 39 62 69 77 73 85* 100* 96* 100* 65* 100* 100* 89* 100* 89* 100* 96* 39 39 46 42 50 50 42 42 23 81 69 77 73 100* 96* 92* 73* 42 42 50 50 62 100* 100* 96* 100* 73* 42 42 81 69 73 77 96* 100* 100* 73* 92* 96* 92* 96* 100* 92* 96* 69* 23 50 39 5");

    public static readonly HardestPart AnchorRun = new(106.9, 119.2) { Skill = "Anchor Run" };
    public static readonly HardestPart BracketRuns = new(31.6, 40.4) { Skill = "Bracket Runs" };

    public static readonly IReadOnlyList<RunEnd> WhereItIsHardest = [.. At(12, 15, 27, 36.5, 41, 58, 71, 74.5, 76, 90, 97, 101.5), .. At(107.6, 108.2, 108.9, 109.4, 110.1, 110.3, 111, 111.6, 112.4, 113, 113.7, 114.9, 115.5, 117.2)];
    public static readonly IReadOnlyList<RunEnd> SomewhereElse = [.. At(20, 34.7, 35.4, 36.2, 37, 38.1, 39.5, 41.2, 43.8, 46, 61, 74, 83, 97.5), .. At(108.3, 112, 113.5, 117.9)];
    public static readonly IReadOnlyList<RunEnd> AllOver = [.. At(34.2, 34.9, 35.4, 36.3, 36.5, 37.4, 38.7, 38.8, 47, 49.8, 54.3, 57.4, 61.7, 66.5, 69, 86.7, 92.9, 96.8, 111.5, 126.8, 127.5, 139.6, 140, 146.2, 148.7, 154.6), new(138.8) { Yours = true }];
    public static readonly IReadOnlyList<RunEnd> One = At(74);

    private static IReadOnlyList<RunEnd> At(params double[] seconds) => seconds.Select(at => new RunEnd(at)).ToArray();

    private static IReadOnlyList<SongBar> Read(string bars) => bars.Split(' ').Select(bar => new SongBar(int.Parse(bar.TrimEnd('*', '!')) / 100.0)
    {
        How = bar[^1] switch { '*' => Hardness.Hard, '!' => Hardness.Hardest, _ => Hardness.Usual }
    }).ToArray();
}
