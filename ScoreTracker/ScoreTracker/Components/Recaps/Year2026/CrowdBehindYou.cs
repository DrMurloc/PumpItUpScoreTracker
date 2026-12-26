namespace ScoreTracker.Web.Components.Recaps.Year2026;

public sealed record CrowdBehindYou(string Screen, double High, IReadOnlyList<RowOfTheCrowd> Rows)
{
    private const double SmallestPerson = 1.6;
    private const double FilledWellEnough = .82;
    private const double FilledWell = .95;
    private const double SmallestStep = .97;

    private static readonly IReadOnlyList<(string Screen, int Wide, int High, int RoomForYou, int Biggest)> Screens =
        [("sq", 750, 260, 210, 74), ("up", 390, 280, 140, 64), ("tb", 560, 330, 195, 74), ("wd", 1316, 320, 300, 90), ("uw", 1700, 320, 400, 90)];

    public static IReadOnlyList<CrowdBehindYou> Of(int people)
    {
        return Screens.Select(screen => On(screen, people)).ToArray();
    }

    private static CrowdBehindYou On((string Screen, int Wide, int High, int RoomForYou, int Biggest) screen, int people)
    {
        var step = .8;
        var size = BiggestThatFits(screen, people, step);
        while (size == 0 && step < SmallestStep) size = BiggestThatFits(screen, people, step += .02);
        if (size == 0) return On(screen, people * 9 / 10);

        var best = size;
        if (Filled(size) < FilledWellEnough)
            for (var smaller = size; smaller > size * .7 && Filled(best) < FilledWell; smaller *= .985)
                if (Filled(smaller) > Filled(best) + .02) best = smaller;

        var rows = RowsOf(screen, people, best, step)!;
        var places = rows.Sum(row => row.Places);
        var standing = rows.Select(row => Math.Min(row.Places, row.Places * people / places)).ToArray();
        for (int left = people - standing.Sum(), i = 0; left > 0; i++)
            if (standing[i % rows.Count] < rows[i % rows.Count].Places)
            {
                standing[i % rows.Count]++;
                left--;
            }

        var far = rows[^1].Foot - 1;
        return new CrowdBehindYou(screen.Screen, screen.High - far, rows.Select((row, i) => new RowOfTheCrowd(standing[i], row.Size / 2,
            screen.High - row.Foot, (int)Math.Floor(100 * Math.Pow(row.Size / best, .72) + .5),
            1 - Math.Pow(1 - Math.Pow((row.Foot - far) / (screen.High - far + 1), .625), .588))).Reverse().ToArray());

        double Filled(double person)
        {
            return RowsOf(screen, people, person, step) is { } all ? (double)people / all.Sum(row => row.Places) : 0;
        }
    }

    private static double BiggestThatFits((string Screen, int Wide, int High, int RoomForYou, int Biggest) screen, int people, double step)
    {
        if (RowsOf(screen, people, screen.Biggest, step) != null) return screen.Biggest;

        double low = 0, high = screen.Biggest;
        for (var i = 0; i < 28; i++)
        {
            var middle = (low + high) / 2;
            if (RowsOf(screen, people, middle, step) != null) low = middle;
            else high = middle;
        }

        return low;
    }

    private static List<(double Size, double Foot, int Places)>? RowsOf(
        (string Screen, int Wide, int High, int RoomForYou, int Biggest) screen, int people, double size, double step)
    {
        var rows = new List<(double Size, double Foot, int Places)>();
        double foot = screen.High;
        var places = 0;
        while (foot - 1.55 * size > 0 && size > SmallestPerson && places < people)
        {
            var row = (int)Math.Floor((rows.Count > 0 ? screen.Wide : screen.Wide - screen.RoomForYou) / (1.06 * size));
            rows.Add((size, foot, row));
            places += row;
            foot -= 1.72 * size * (1 + step) / 2;
            size *= step;
        }

        return places >= people ? rows : null;
    }
}

public sealed record RowOfTheCrowd(int People, double HalfAPerson, double AboveTheFloor, int NearInPercent, double PassedAt);
