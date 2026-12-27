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
            if (holds(i)) set._words[i / Bits] |= 1UL << (i % Bits);
        return set;
    }

    public int Count => _words.Sum(BitOperations.PopCount);

    public bool IsEmpty => _words.All(word => word == 0);

    public bool Holds(int chart)
    {
        return (_words[chart / Bits] >> (chart % Bits) & 1) == 1;
    }

    public PqlChartSet And(PqlChartSet other)
    {
        return Each(other, (one, two) => one & two);
    }

    public PqlChartSet Or(PqlChartSet other)
    {
        return Each(other, (one, two) => one | two);
    }

    public PqlChartSet Not()
    {
        var turned = new PqlChartSet(_size);
        for (var i = 0; i < _words.Length; i++) turned._words[i] = ~_words[i];
        if (_size % Bits != 0) turned._words[^1] &= (1UL << (_size % Bits)) - 1;
        return turned;
    }

    private PqlChartSet Each(PqlChartSet other, Func<ulong, ulong, ulong> join)
    {
        var joined = new PqlChartSet(_size);
        for (var i = 0; i < _words.Length; i++) joined._words[i] = join(_words[i], other._words[i]);
        return joined;
    }
}
