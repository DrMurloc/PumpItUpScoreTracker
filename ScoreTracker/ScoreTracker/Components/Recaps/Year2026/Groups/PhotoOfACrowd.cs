namespace ScoreTracker.Web.Components.Recaps.Year2026.Groups;

public sealed record PhotoOfACrowd(double Letters, double Face, IReadOnlyList<IReadOnlyList<InAGroup>> Named,
    IReadOnlyList<IReadOnlyList<InAGroup>> InTheBack, IReadOnlyList<InAGroup> BesideYou)
{
    private const double AroundAName = .7;
    private const double BetweenRows = .25;
    private const double FaceAboveTheCloth = .84;
    private const double ClothForAName = 1.16;
    private const double YouTakeInFront = 6;
    private const double UnderYou = 2.4;
    private const int RowsInTheBackSeenAtLeast = 2;
    private const int NamedAtLeast = 3;

    public static PhotoOfACrowd On(PhotoScreen screen, double room, InAGroup you, IReadOnlyList<InAGroup> seen,
        IReadOnlyList<InAGroup> unseen, IEnumerable<InAGroup> closest, double doorWide)
    {
        var beside = Abreast(closest, screen);
        var named = seen.Except(beside).ToArray();
        var left = room - screen.You * you.High - UnderYou;
        var heads = (int)Math.Floor((screen.Wide + 1) / screen.HeadInTheBack);
        var door = (int)Math.Ceiling((doorWide * 2.1 + 5.6) / screen.HeadInTheBack);
        var back = Back(unseen, heads, door);
        foreach (var (letters, face) in screen.Sizes)
        {
            var rows = RowsOf(named, letters, face, screen);
            if (Fits(rows, back, letters, face)) return new PhotoOfACrowd(letters, face, rows, back, beside);
        }

        var smallest = screen.Sizes[^1];
        for (var count = named.Length - 1; count > NamedAtLeast; count--)
        {
            var photo = With(count);
            if (Fits(photo.Named, photo.InTheBack, photo.Letters, photo.Face)) return photo;
        }

        return With(NamedAtLeast);

        bool Fits(IReadOnlyCollection<IReadOnlyList<InAGroup>> rows, IReadOnlyCollection<IReadOnlyList<InAGroup>> behind,
            double letters, double face)
        {
            return rows.Count * (face * FaceAboveTheCloth + letters * ClothForAName + BetweenRows)
                + Math.Min(behind.Count, RowsInTheBackSeenAtLeast) * screen.HeadInTheBack * FaceAboveTheCloth <= left;
        }

        PhotoOfACrowd With(int count)
        {
            return new PhotoOfACrowd(smallest.Letters, smallest.Face, RowsOf(named.Take(count).ToArray(), smallest.Letters, smallest.Face, screen),
                Back(named.Skip(count).Concat(unseen).ToArray(), heads, door), beside);
        }
    }

    private static IReadOnlyList<InAGroup> Abreast(IEnumerable<InAGroup> closest, PhotoScreen screen)
    {
        var used = YouTakeInFront;
        var (smallest, biggest, wide) = screen.NameInFront;
        return closest.Take(screen.BesideYou).TakeWhile(person =>
        {
            used += person.NameWidth * Math.Max(smallest, Math.Min(biggest, wide / person.NameWidth)) + AroundAName;
            return used <= screen.Wide;
        }).ToArray();
    }

    private static IReadOnlyList<IReadOnlyList<InAGroup>> RowsOf(IReadOnlyList<InAGroup> people, double letters,
        double face, PhotoScreen screen)
    {
        var fewest = Cut(screen.Wide).Count;
        var (tooNarrow, wideEnough) = (screen.Wide * .3, screen.Wide);
        while (wideEnough - tooNarrow > .3)
        {
            var middle = (tooNarrow + wideEnough) / 2;
            if (Cut(middle).Count > fewest) tooNarrow = middle;
            else wideEnough = middle;
        }

        return Cut(wideEnough);

        List<IReadOnlyList<InAGroup>> Cut(double wide)
        {
            var rows = new List<IReadOnlyList<InAGroup>>();
            var left = people.ToList();
            while (left.Count > 0)
            {
                var row = new List<InAGroup>();
                var used = 0d;
                foreach (var person in left)
                {
                    var width = Math.Max(person.NameWidth * letters + AroundAName, Math.Max(face, screen.NarrowestPerson));
                    if (row.Count > 0 && used + width > wide) continue;

                    used += width;
                    row.Add(person);
                }

                left.RemoveAll(row.Contains);
                rows.Add(row);
            }

            return rows;
        }
    }

    private static List<IReadOnlyList<InAGroup>> Back(IReadOnlyCollection<InAGroup> people, int heads, int door)
    {
        var rows = new List<IReadOnlyList<InAGroup>>();
        for (var from = 0; from < people.Count; from += rows[^1].Count)
            rows.Add(people.Skip(from).Take(rows.Count == 0 ? heads - door : heads - rows.Count % 2).ToArray());

        return rows;
    }
}
