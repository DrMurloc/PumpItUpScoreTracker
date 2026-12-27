using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Numbers;

public sealed record CellOnTheBoard(string Says, PhoenixPlate? Plate, int Count, string Metal, double Share, int Places, int Row, int Column);

public sealed record BoardOfPasses(IReadOnlyList<CellOnTheBoard> Grades, IReadOnlyList<CellOnTheBoard> Plates, int Rows, bool HasPluses)
{
    private const int FewestPlaces = 2;
    private const int MostPlaces = 3;

    private static readonly IReadOnlyList<(PhoenixLetterGrade Plus, PhoenixLetterGrade Plain, string Metal)> Letters =
    [
        (PhoenixLetterGrade.SSSPlus, PhoenixLetterGrade.SSS, "ice"), (PhoenixLetterGrade.SSPlus, PhoenixLetterGrade.SS, "gld"),
        (PhoenixLetterGrade.SPlus, PhoenixLetterGrade.S, "gld"), (PhoenixLetterGrade.AAAPlus, PhoenixLetterGrade.AAA, "slv"),
        (PhoenixLetterGrade.AAPlus, PhoenixLetterGrade.AA, "cop"), (PhoenixLetterGrade.APlus, PhoenixLetterGrade.A, "org")
    ];

    private static readonly IReadOnlyList<PhoenixLetterGrade> LowLetters =
        [PhoenixLetterGrade.B, PhoenixLetterGrade.C, PhoenixLetterGrade.D, PhoenixLetterGrade.F];

    private static readonly IReadOnlyList<(PhoenixPlate Plate, string Metal)> Metals =
    [
        (PhoenixPlate.PerfectGame, "ice"), (PhoenixPlate.UltimateGame, "ice"), (PhoenixPlate.ExtremeGame, "gld"), (PhoenixPlate.SuperbGame, "gld"),
        (PhoenixPlate.MarvelousGame, "slv"), (PhoenixPlate.TalentedGame, "slv"), (PhoenixPlate.FairGame, "cop"), (PhoenixPlate.RoughGame, "org")
    ];

    public static BoardOfPasses? Of(NumbersSlide slide)
    {
        if (slide.Grades.Count + slide.Plates.Count == 0) return null;

        var hasPluses = Letters.Any(letter => slide.Grades.ContainsKey(letter.Plus));
        var rows = Letters.Select(letter => hasPluses ? new[] { letter.Plus, letter.Plain } : [letter.Plain])
            .Concat(LowLetters.Where(slide.Grades.ContainsKey).Chunk(hasPluses ? 2 : 1))
            .Where(row => row.Any(slide.Grades.ContainsKey)).ToArray();
        var plates = Metals.Where(plate => slide.Plates.ContainsKey(plate.Plate)).ToArray();
        var (mostOfAGrade, mostOfAPlate) = (MostOf(slide.Grades.Values), MostOf(slide.Plates.Values));
        return new BoardOfPasses(
            rows.SelectMany((row, i) => row.Select((grade, column) => (Grade: grade, Row: i + 1, Column: column * 2 + 1)))
                .Where(cell => slide.Grades.ContainsKey(cell.Grade))
                .Select(cell => new CellOnTheBoard(cell.Grade.GetName(), null, slide.Grades[cell.Grade], MetalOf(cell.Grade),
                    slide.Grades[cell.Grade] / (double)mostOfAGrade, PlacesFor(mostOfAGrade), cell.Row, cell.Column)).ToArray(),
            plates.Select((plate, i) => new CellOnTheBoard(plate.Plate.GetShorthand(slide.PlatesOf), plate.Plate, slide.Plates[plate.Plate], plate.Metal,
                slide.Plates[plate.Plate] / (double)mostOfAPlate, PlacesFor(mostOfAPlate), i + 1, hasPluses ? 5 : 3)).ToArray(),
            Math.Max(rows.Length, plates.Length), hasPluses);
    }

    public double TurnOf(CellOnTheBoard cell)
    {
        return (cell.Row - 1) / (double)Math.Max(1, Rows - 1);
    }

    private static string MetalOf(PhoenixLetterGrade grade)
    {
        return Letters.Where(letter => letter.Plus == grade || letter.Plain == grade).Select(letter => letter.Metal).FirstOrDefault() ?? "low";
    }

    private static int MostOf(IEnumerable<int> counts)
    {
        return counts.DefaultIfEmpty(1).Max();
    }

    private static int PlacesFor(int most)
    {
        return Math.Clamp(most.ToString().Length, FewestPlaces, MostPlaces);
    }
}
