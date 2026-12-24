using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Parts;
using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Types;

public sealed record LogoLine(IReadOnlyList<string> Words, double X, double Foot, double Size);

public sealed record Placed(double X, double Y, double Width);

public sealed record TypeLogo(IReadOnlyList<LogoLine> Lines, Placed Emblem, Placed Player, double SignFrom, double SignTo,
    double SignTop, double PlayerTop, double FlattenedTo, double High)
{
    private const double Left = 3.7;
    private const double Right = 97.5;
    private const double BetweenWords = .2;
    private const double Lean = .2126;
    private const double BiggestLetters = 31;
    private const double SmallestInOneLine = 22;
    private const double ShortLetters = .518;
    private const double ClearOfTheEdges = 97;

    public static TypeLogo Of(PlayerType2026 type, string name, Room room, bool isEnglish)
    {
        var parts = name.Split([' ', '\u00a0', RecapWords.LineMayEnd], StringSplitOptions.RemoveEmptyEntries);
        var isOneWord = name.Contains(RecapWords.LineMayEnd);
        var inOneLine = Glued(parts, isOneWord);
        var size = Math.Min(BiggestLetters, (Right - Left) / WidthOf(inOneLine));
        var isSquare = TitleFace.IsInSquareLetters(name);
        var inTwo = Enumerable.Range(1, parts.Length - 1)
            .Select(first => InTwoLines(SignArt.Types[type], Glued(parts[..first], isOneWord), Glued(parts[first..], isOneWord), isSquare, isEnglish))
            .OrderByDescending(two => two.Size).FirstOrDefault();
        return size < SmallestInOneLine && inTwo.Size > size
            ? StandingInTwoLines(type, inTwo.First, inTwo.Second, inTwo.Size, isSquare)
            : StandingInOneLine(type, inOneLine, size, room, isEnglish);
    }

    public string ClearBefore(double low)
    {
        var clear = new[] { (From: SignFrom, Top: SignTop), (From: Player.X, Top: PlayerTop) }
            .Where(thing => thing.Top < low).Select(thing => thing.From).Append(ClearOfTheEdges).Min();
        return FormattableString.Invariant($"{clear:0.0}");
    }

    public string? StyleOf(int line, int letter)
    {
        if (line != Lines.Count - 1) return null;

        var standing = Standing(Lines[line].Words, Lines[line].X, Lines[line].Size)[letter];
        var middle = (standing.From + standing.To) / 2;
        if (middle < SignFrom - 1 || middle > SignTo + 4) return null;

        return FlattenedTo > 0
            ? FormattableString.Invariant($"--sy:{Math.Min(1, FlattenedTo / standing.Up):0.000}")
            : "--hit:1";
    }

    private static (string[] First, string[] Second, double Size) InTwoLines(Sign sign, string[] first, string[] second,
        bool isSquare, bool isEnglish)
    {
        var leansOver = isSquare ? .17 : 0;
        var beside = (Right + (isEnglish ? 1.5 : -.8) - Left - sign.Width * SignInTwoLines(sign)) / (WidthOf(first) + leansOver);
        var under = (Right - Left - 14) / (WidthOf(second) + leansOver);
        return (first, second, Math.Min(isSquare ? 25.4 : 29.9, Math.Min(beside, under)));
    }

    private static TypeLogo StandingInTwoLines(PlayerType2026 type, string[] first, string[] second, double size,
        bool isSquare)
    {
        const double foot = 62.1;
        var sign = SignArt.Types[type];
        var step = isSquare ? .98 : .77;
        var x = Right - (WidthOf(second) + (isSquare ? .17 : 0)) * size;
        var flat = type == PlayerType2026.PumpMashter ? .47 : 0;
        var up = foot - (flat > 0 ? flat : isSquare ? .82 : .72) * size;
        var signSize = SignInTwoLines(sign);
        var signFrom = Right - .8 - sign.Width * signSize;
        var tall = TallnessOf(type);
        var player = Math.Min((step * size - 1.2) / tall, x - Left + 2);
        return new TypeLogo([new LogoLine(first, Left, foot - step * size, size), new LogoLine(second, x, foot, size)],
            new Placed(signFrom - sign.Reach.Left * signSize, up - sign.Reach.Bottom * signSize, Sign.Side * signSize),
            new Placed(Left, foot + .3, player), signFrom, signFrom + sign.Width * signSize,
            up - sign.Height * signSize, foot - tall * player, flat, foot + DepthOf(second) * size);
    }

    private static TypeLogo StandingInOneLine(PlayerType2026 type, string[] words, double size, Room room, bool isEnglish)
    {
        const double from = 15;
        var sign = SignArt.Types[type];
        var foot = room.Low - DepthOf(words) * size;
        var letters = Standing(words, Left, size);
        var end = Left + WidthOf(words) * size;
        var (side, sinks) = isEnglish ? (.15, 0d) : (.05, 1.3);
        var signSize = room.BiggestSign / sign.LongerSide;
        var (x, up) = (0d, 0d);
        for (var i = 0; i < 3; i++)
        {
            var width = sign.Width * signSize;
            x = Math.Min(Right - width, Math.Max(ClearOfTheEdges - room.BiggestSign, end - width + 9));
            up = foot - HighestBetween(letters, x + width * side, x + width * (1 - side)) * size - sinks
                 - 2.4 * signSize * (1 - size / BiggestLetters);
            signSize = Math.Min(signSize, (up + .5 - room.Roof) / sign.Height);
        }

        var tall = TallnessOf(type);
        var feet = FeetOf(type);
        var to = x + 1;
        var player = Math.Min(room.BiggestPlayer, Math.Min((foot - ShortLetters * size - room.Head) / tall, to - from));
        var (left, height) = WhereToStand(letters, feet, player, from, to);
        var fits = Math.Min(player, (foot - height * size - room.Head) / tall);
        return new TypeLogo([new LogoLine(words, Left, foot, size)],
            new Placed(x - sign.Reach.Left * signSize, up + .5 - sign.Reach.Bottom * signSize, Sign.Side * signSize),
            new Placed(left + (player - fits) * (feet.From + feet.To) / 2, foot - height * size + .4, fits),
            x, x + sign.Width * signSize, up + .5 - sign.Height * signSize, foot - height * size - tall * fits, 0,
            room.Low);
    }

    private static (double Left, double Height) WhereToStand(IReadOnlyList<Letter> letters, (double From, double To) feet,
        double player, double from, double to)
    {
        var best = (Left: from, Height: .69);
        var least = double.MaxValue;
        for (var left = from; left <= to - player; left += .25)
        {
            var under = letters.Where(l => l.To > left + feet.From * player && l.From < left + feet.To * player)
                .Select(l => l.Up).ToArray();
            var wobbles = (under.Distinct().Count() > 1 ? 30 : 0) + Math.Abs(left + player / 2 - (from + to) / 2);
            if (wobbles >= least) continue;

            least = wobbles;
            best = (left, under.DefaultIfEmpty(0).Max());
        }

        return best;
    }

    private static double SignInTwoLines(Sign sign)
    {
        return 40 / sign.LongerSide;
    }

    private static string[] Glued(string[] words, bool isOneWord)
    {
        return isOneWord ? [string.Concat(words)] : words;
    }

    private static double WidthOf(IEnumerable<string> words)
    {
        return TitleFace.WidthOf(words, BetweenWords);
    }

    private static double HighestBetween(IEnumerable<Letter> letters, double from, double to)
    {
        return letters.Where(l => l.To > from && l.From < to).Select(l => l.Up).Append(ShortLetters).Max();
    }

    private static double DepthOf(IEnumerable<string> words)
    {
        var letters = string.Concat(words);
        if (letters.Any("fgjpqyQç,;".Contains)) return .22;

        return TitleFace.IsInSquareLetters(letters) ? .17 : .03;
    }

    private static double HeightOf(string letter)
    {
        if (TitleFace.IsInSquareLetters(letter)) return .8;

        if (letter.Any("bdfhijkl".Contains)) return .743;

        if (letter == "t") return .658;

        return letter.Any(c => c is (>= 'a' and <= 'z')) ? ShortLetters : .69;
    }

    private static List<Letter> Standing(IEnumerable<string> words, double x, double size)
    {
        var standing = new List<Letter>();
        var along = 0d;
        foreach (var word in words)
        {
            foreach (var letter in TitleFace.LettersOf(word))
            {
                var up = HeightOf(letter.Text);
                var from = x + (along + letter.X / 100 + Lean * up * .8) * size;
                standing.Add(new Letter(up, from, from + letter.Width / 100 * size));
            }

            along += TitleFace.WidthOf(word) / 100 + BetweenWords;
        }

        return standing;
    }

    private static double TallnessOf(PlayerType2026 type)
    {
        return (Pose.Ground + .4 - Poses.Of(type).HighestPoint) / Pose.Width;
    }

    private static (double From, double To) FeetOf(PlayerType2026 type)
    {
        var pose = Poses.Of(type);
        var steps = pose.Legs.Select(leg => leg[^1]).Concat(pose.Boots.SelectMany(boot => boot)).Where(spot => spot.Y > 31)
            .Select(spot => spot.X).ToList();
        if (type == PlayerType2026.Explorer) steps.Add(22);
        return ((steps.Min() - 2 + 4) / Pose.Width, (steps.Max() + 2 + 4) / Pose.Width);
    }

    public sealed record Room(double Low, double Roof, double Head, double BiggestSign, double BiggestPlayer);

    private sealed record Letter(double Up, double From, double To);
}
