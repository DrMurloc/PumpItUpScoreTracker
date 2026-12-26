using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ScoreTracker.Web.Components.Recaps.Words;

public static partial class TitleFace
{
    private const char HoldsTwoWordsTogether = '\u00a0';
    private const double GapBetweenSquareLetters = 22;
    private const double BetweenWordsOfAName = .22;
    private const string MarksOfAName = "_-.~|";

    private static readonly IReadOnlyDictionary<double, string> LettersByWidth = new Dictionary<double, string>
    {
        [14] = " ", [20.4] = "ijlíìîïı", [21.1] = "ł", [21.5] = "'", [22.2] = "IÍÌÎÏİ", [23.8] = "’", [24.3] = ".,:;",
        [25.3] = "!¡", [26.2] = "-", [27] = "J", [27.3] = "t", [27.9] = "f", [28] = "()", [28.5] = "r", [28.7] = "1",
        [28.8] = "cç", [28.9] = "[]", [31] = "/", [31.1] = "LŁº", [31.2] = "F", [31.3] = "sš", [32.1] = "CÇ",
        [32.2] = "ª", [33.7] = "¿", [33.8] = "EÉÈÊË", [34.7] = "zž", [35.2] = "T", [35.3] = "?", [36.2] = "7",
        [36.7] = "v_", [36.8] = "eéèêë", [36.9] = "SŠ", [37] = "3ZŽ", [37.5] = "x", [38] = "oóòôõöø", [38.2] = "k",
        [38.5] = "\"", [38.6] = "25", [38.8] = "aáàâãäå", [38.9] = "69bdgpq", [39.1] = "*", [39.2] = "hnuyßñúùûüýÿ",
        [39.3] = "4", [39.8] = "0", [40.2] = "8", [40.4] = "YÝ", [40.7] = "P", [40.8] = "B", [41] = "G", [41.5] = "D",
        [41.6] = "KOQÓÒÔÕÖØ", [41.8] = "V", [41.9] = "R", [42.2] = "UÚÙÛÜ", [42.7] = "AÁÀÂÃÄÅ", [42.8] = "×",
        [43.1] = "X", [43.2] = "H", [43.7] = "NÑ", [44] = "+=", [44.1] = "–", [47.1] = "&", [51.8] = "#",
        [54.5] = "æ", [55.4] = "Æ", [56.1] = "œ", [57.5] = "w", [58] = "m", [58.1] = "Œ", [61.5] = "@", [63.4] = "M",
        [67.9] = "W", [70.6] = "%"
    };

    private static readonly IReadOnlyDictionary<double, string> PairsByKerning = new Dictionary<double, string>
    {
        [-6] = "LY TT", [-5] = "AY Ta Tc Td Te Tg To Tq YA", [-4.5] = "FA Ys",
        [-4] = "Ja Jc Jd Je Jg Jo Jq LT Ua Uc Ud Ue Ug Uo Uq Ya Yc Yd Ye Yg Yo Yq", [-3.5] = "LV LW PJ",
        [-3] = "AT FJ Lt PA TA Ts Yi Ym Yn Yp Yr Yu Yy", [-2.6] = "Vs Ws ff",
        [-2.5] = "AV AW Ku Ky VA Va Vc Vd Ve Vg Vo Vq WA Wa Wc Wd We Wg Wo Wq Xu Xy",
        [-2] = "BX Ka Kc Ko Kt Tu Tv Tw Ty Xa Xc Xo Xt", [-1.7] = "RY",
        [-1.5] = "Av Aw BY YS ka kc kd ke kg ko kq xa xc xd xe xg xo xq",
        [-1] = "BV BW Kd Ke Kg Kq St Xd Xe Xg Xq Yx fb fh fk fl sx", [1] = "Rj", [1.9] = "rt"
    };

    private static readonly IReadOnlyDictionary<Rune, double> Widths = LettersByWidth
        .SelectMany(w => w.Value.EnumerateRunes().Select(letter => (letter, w.Key)))
        .ToDictionary(w => w.letter, w => w.Key);

    private static readonly IReadOnlyDictionary<string, double> Kerning = PairsByKerning
        .SelectMany(k => k.Value.Split(' ').Select(pair => (pair, k.Key))).ToDictionary(k => k.pair, k => k.Key);

    public static bool IsInSquareLetters(string text)
    {
        return text.Any(letter => letter is (>= '\u1100' and <= '\u11ff') or (>= '\u2e80' and <= '\ua4cf')
            or (>= '\uac00' and <= '\ud7af') or (>= '\uff00' and <= '\uffef'));
    }

    public static IReadOnlyList<string> WordsOf(string text)
    {
        return BetweenWords().Split(text).Where(word => word.Length > 0).ToArray();
    }

    public static IReadOnlyList<TitleLetter> LettersOf(string word)
    {
        var letters = RecapWords.WithoutMarks(word).EnumerateRunes().ToArray();
        var isKnown = letters.All(Widths.ContainsKey);
        if (!isKnown && !IsInSquareLetters(word))
            return new[] { new TitleLetter(RecapWords.WithoutMarks(word), 0, letters.Sum(WidthOf), true) };

        var x = 0d;
        var placed = new List<TitleLetter>();
        foreach (var (letter, i) in letters.Select((letter, i) => (letter, i)))
        {
            if (isKnown && i > 0) x += Kerned(letters[i - 1], letter);
            var width = letter.Value == HoldsTwoWordsTogether ? GapBetweenSquareLetters : WidthOf(letter);
            placed.Add(new TitleLetter(letter.ToString(), x, width, !Widths.ContainsKey(letter)));
            x += width;
        }

        return placed;
    }

    public static double WidthOf(string word)
    {
        return LettersOf(word) is [.., var last] ? last.X + last.Width : 0;
    }

    public static double WidthOf(IEnumerable<string> words, double gap)
    {
        return words.Sum(word => WidthOf(word) / 100 + gap) - gap;
    }

    public static IReadOnlyList<string> InOneLineOrTwo(string words, Func<IReadOnlyList<string>, double> sizeOf,
        double twoLinesWinBy = 1.02)
    {
        var gap = words.Contains(RecapWords.LineMayEnd) ? RecapWords.LineMayEnd : ' ';
        var between = gap == ' ' ? " " : string.Empty;
        var apart = words.Split(gap);
        IReadOnlyList<string> best = new[] { string.Join(between, apart) };
        for (var first = 1; first < apart.Length; first++)
        {
            var two = new[] { string.Join(between, apart[..first]), string.Join(between, apart[first..]) };
            if (sizeOf(two) > sizeOf(best) * twoLinesWinBy) best = two;
        }

        return best;
    }

    public static double WidthOfAName(string name)
    {
        return WidthOf(name.Split(' ', StringSplitOptions.RemoveEmptyEntries), BetweenWordsOfAName);
    }

    public static (string First, bool AreTwoWords, string Second)? InTwoRows(string name)
    {
        var letters = name.EnumerateRunes().Select(letter => letter.ToString()).ToArray();
        (string First, bool AreTwoWords, string Second)? best = null;
        var least = double.MaxValue;
        for (var i = 2; i < letters.Length - 1; i++)
        {
            var isASpace = letters[i] == " ";
            if (!isASpace && !MayBreakBetween(letters[i - 1], letters[i])) continue;

            var first = string.Concat(letters[..i]).Trim();
            var second = string.Concat(letters[(i + (isASpace ? 1 : 0))..]).Trim();
            if (first.Length == 0 || second.Length == 0) continue;

            var widest = Math.Max(WidthOfAName(first), WidthOfAName(second));
            if (widest >= least) continue;

            least = widest;
            best = (first, isASpace, second);
        }

        return best;
    }

    private static bool MayBreakBetween(string letter, string next)
    {
        return (KindOf(letter), KindOf(next)) switch
        {
            _ when IsInSquareLetters(letter) && IsInSquareLetters(next) => true,
            (LetterKind.Mark, not LetterKind.Mark) => MarksOfAName.Contains(letter),
            (LetterKind.Small, LetterKind.Digit or LetterKind.Capital) => true,
            (LetterKind.Digit, LetterKind.Capital or LetterKind.Small) => true,
            _ => false
        };
    }

    private static LetterKind KindOf(string letter)
    {
        var rune = letter.EnumerateRunes().First();
        return Rune.IsDigit(rune) ? LetterKind.Digit
            : Rune.IsUpper(rune) ? LetterKind.Capital
            : Rune.IsLetter(rune) ? LetterKind.Small
            : LetterKind.Mark;
    }

    private enum LetterKind
    {
        Digit,
        Capital,
        Small,
        Mark
    }

    private static double WidthOf(Rune letter)
    {
        return Widths.TryGetValue(letter, out var width) ? width : Guess(letter);
    }

    private static double Kerned(Rune first, Rune second)
    {
        return Kerning.GetValueOrDefault($"{first}{second}");
    }

    private static double Guess(Rune letter)
    {
        return letter.Value switch
        {
            >= '\uac00' and <= '\ud7af' => 80,
            (>= '\u3040' and <= '\u30ff') or (>= '\u3400' and <= '\u9fff') or (>= '\uff00' and <= '\uffef') => 86,
            (>= '\u0410' and <= '\u042f') or (>= '\u0391' and <= '\u03a9') => 50,
            (>= '\u0430' and <= '\u045f') or (>= '\u03b1' and <= '\u03c9') => 42,
            >= '\u200b' and <= '\u200f' => 0,
            _ => IsAnAccent(letter) ? 0 : 44
        };
    }

    private static bool IsAnAccent(Rune letter)
    {
        return Rune.GetUnicodeCategory(letter) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.EnclosingMark;
    }

    [GeneratedRegex(@"[^\S\u00a0]+|(?<=\u200b)", RegexOptions.None, 1_000)]
    private static partial Regex BetweenWords();
}

public sealed record TitleLetter(string Text, double X, double Width, bool IsForeign);
