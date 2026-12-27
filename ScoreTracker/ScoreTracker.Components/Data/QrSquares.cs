using System.Text;

namespace ScoreTracker.Components;

internal sealed class QrSquares
{
    private const int LowestCorrectionAndFirstMask = 0b111011111000100;
    private const int BitsAroundTheLetters = 12;
    private const int Rest = 0x11D;

    private static readonly Size[] Sizes = [new(3, 55, 15, 1), new(4, 80, 20, 1), new(5, 108, 26, 1), new(6, 136, 18, 2)];

    private readonly bool?[,] _squares;

    private QrSquares(int wide)
    {
        Wide = wide;
        _squares = new bool?[wide, wide];
    }

    public int Wide { get; }

    public string Path => string.Concat(Enumerable.Range(0, Wide).SelectMany(Runs).Select(run => $"M{run.From} {run.Row}h{run.Many}v1h-{run.Many}z"));

    public static QrSquares? Of(string address)
    {
        var letters = Encoding.UTF8.GetBytes(address);
        if (letters.Length == 0 || Sizes.FirstOrDefault(size => letters.Length * 8 + BitsAroundTheLetters <= size.Data * 8) is not { } size) return null;
        var code = new QrSquares(17 + 4 * size.Version);
        code.DrawTheMarks();
        code.DrawTheData(InTurns(Words(letters, size), size));
        return code;
    }

    private IEnumerable<(int Row, int From, int Many)> Runs(int row)
    {
        for (var from = 0; from < Wide; from++)
        {
            var many = Enumerable.Range(from, Wide - from).TakeWhile(column => _squares[row, column] == true).Count();
            if (many == 0) continue;
            yield return (row, from, many);
            from += many;
        }
    }

    private static int[] Words(byte[] letters, Size size)
    {
        var bits = new List<int>();
        Push(4, 4);
        Push(letters.Length, 8);
        foreach (var letter in letters) Push(letter, 8);
        Push(0, Math.Min(4, size.Data * 8 - bits.Count));
        while (bits.Count % 8 > 0) bits.Add(0);
        var words = bits.Chunk(8).Select(each => each.Aggregate(0, (sum, bit) => sum * 2 + bit)).ToList();
        for (var fill = 0; words.Count < size.Data; fill++) words.Add(fill % 2 == 0 ? 0xEC : 0x11);
        return words.ToArray();

        void Push(int value, int many)
        {
            for (var at = many - 1; at >= 0; at--) bits.Add((value >> at) & 1);
        }
    }

    private static IEnumerable<bool> InTurns(int[] words, Size size)
    {
        var blocks = words.Chunk(size.Data / size.Blocks).ToArray();
        return new[] { blocks, blocks.Select(block => ChecksOf(block, size.Checks)).ToArray() }
            .SelectMany(rows => Enumerable.Range(0, rows[0].Length).SelectMany(at => rows.Select(row => row[at])))
            .SelectMany(word => Enumerable.Range(0, 8).Select(at => ((word >> (7 - at)) & 1) == 1));
    }

    private static int[] ChecksOf(int[] block, int many)
    {
        int[] by = [1];
        for (int at = 0, power = 1; at < many; at++, power = Times(power, 2))
            by = by.Append(0).Select((part, place) => part ^ (place > 0 ? Times(by[place - 1], power) : 0)).ToArray();
        var rest = block.Concat(new int[many]).ToArray();
        for (var at = 0; at < block.Length; at++)
        {
            var lead = rest[at];
            for (var place = 0; place < by.Length; place++) rest[at + place] ^= Times(by[place], lead);
        }

        return rest[block.Length..];
    }

    private static int Times(int one, int other)
    {
        var product = 0;
        for (; other > 0; other >>= 1)
        {
            if ((other & 1) == 1) product ^= one;
            one <<= 1;
            if (one > byte.MaxValue) one ^= Rest;
        }

        return product;
    }

    private void DrawTheMarks()
    {
        foreach (var (row, column) in new[] { (3, 3), (3, Wide - 4), (Wide - 4, 3) }) DrawRings(row, column, 4, far => far is not (2 or 4));
        DrawRings(Wide - 7, Wide - 7, 2, far => far != 1);
        for (var at = 8; at < Wide - 8; at++) _squares[6, at] = _squares[at, 6] = at % 2 == 0;
        for (var at = 0; at < 15; at++)
        {
            var isDark = ((LowestCorrectionAndFirstMask >> at) & 1) == 1;
            _squares[at < 6 ? at : at < 8 ? at + 1 : Wide - 15 + at, 8] = isDark;
            _squares[8, at < 8 ? Wide - 1 - at : at < 9 ? 7 : 14 - at] = isDark;
        }

        _squares[Wide - 8, 8] = true;
    }

    private void DrawRings(int row, int column, int reach, Func<int, bool> isDark)
    {
        for (var down = Math.Max(-reach, -row); down <= Math.Min(reach, Wide - 1 - row); down++)
        for (var across = Math.Max(-reach, -column); across <= Math.Min(reach, Wide - 1 - column); across++)
            _squares[row + down, column + across] = isDark(Math.Max(Math.Abs(down), Math.Abs(across)));
    }

    private void DrawTheData(IEnumerable<bool> bits)
    {
        using var next = bits.GetEnumerator();
        var goesUp = true;
        for (var right = Wide - 1; right > 0; right -= 2)
        {
            if (right == 6) right--;
            for (var step = 0; step < Wide; step++)
            for (var column = right; column >= right - 1; column--)
            {
                var row = goesUp ? Wide - 1 - step : step;
                if (_squares[row, column] != null) continue;
                _squares[row, column] = (next.MoveNext() && next.Current) ^ ((row + column) % 2 == 0);
            }

            goesUp = !goesUp;
        }
    }

    private sealed record Size(int Version, int Data, int Checks, int Blocks);
}
