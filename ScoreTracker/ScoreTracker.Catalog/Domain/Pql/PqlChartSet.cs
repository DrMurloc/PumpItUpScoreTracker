using System.Numerics;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlChartSet
{
    private const int Bits = 64;

    private readonly int _size;
    private readonly ulong[] _words;

    private PqlChartSet(int size)
    {
        _size = size;
        _words = new ulong[(size + Bits - 1) / Bits];
    }

    public static PqlChartSet Of(int size, Func<int, bool> holds)
    {
        var set = new PqlChartSet(size);
        for (var i = 0; i < size; i++)
            if (holds(i)) set.Add(i);
        return set;
    }

    public static PqlChartSet Of(int size, IEnumerable<int[]> charts)
    {
        var set = new PqlChartSet(size);
        foreach (var some in charts)
        foreach (var chart in some)
            set.Add(chart);
        return set;
    }

    public static PqlChartSet Any(int size, IEnumerable<PqlChartSet> sets)
    {
        var any = new PqlChartSet(size);
        foreach (var set in sets)
            for (var i = 0; i < any._words.Length; i++) any._words[i] |= set._words[i];
        return any;
    }

    public int Count => _words.Sum(BitOperations.PopCount);

    public int CountTheirs(IReadOnlyList<int> entryOfEach)
    {
        var entries = new PqlChartSet(entryOfEach.Count);
        for (var i = 0; i < _words.Length; i++)
            for (var left = _words[i]; left != 0; left &= left - 1)
                entries.Add(entryOfEach[i * Bits + BitOperations.TrailingZeroCount(left)]);
        return entries.Count;
    }

    public bool Holds(int chart)
    {
        return (_words[chart / Bits] >> (chart % Bits) & 1) == 1;
    }

    public bool IsTheSameAs(PqlChartSet other)
    {
        return _words.AsSpan().SequenceEqual(other._words);
    }

    public int CountWith(PqlChartSet other)
    {
        var count = 0;
        for (var i = 0; i < _words.Length; i++) count += BitOperations.PopCount(_words[i] & other._words[i]);
        return count;
    }

    public int CountBetween(PqlChartSet whereItHolds, PqlChartSet whereItDoesNot)
    {
        var count = 0;
        for (var i = 0; i < _words.Length; i++)
            count += BitOperations.PopCount((_words[i] & whereItHolds._words[i]) |
                                            (~_words[i] & whereItDoesNot._words[i]));
        return count;
    }

    public PqlChartSet Where(Func<int, bool> holds)
    {
        return Of(_size, chart => Holds(chart) && holds(chart));
    }

    public PqlChartSet And(PqlChartSet other)
    {
        return Each(other, (one, two) => one & two);
    }

    public PqlChartSet Or(PqlChartSet other)
    {
        return Each(other, (one, two) => one | two);
    }

    public PqlChartSet Without(PqlChartSet other)
    {
        return Each(other, (one, two) => one & ~two);
    }

    private void Add(int chart)
    {
        _words[chart / Bits] |= 1UL << (chart % Bits);
    }

    private PqlChartSet Each(PqlChartSet other, Func<ulong, ulong, ulong> join)
    {
        var joined = new PqlChartSet(_size);
        for (var i = 0; i < _words.Length; i++) joined._words[i] = join(_words[i], other._words[i]);
        return joined;
    }
}
