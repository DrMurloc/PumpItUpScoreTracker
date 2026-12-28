using System;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Tests.TestHelpers;

internal sealed class Dice(int seed) : IRandomNumberGenerator
{
    private readonly Random _random = new(seed);

    public int Next(int maxValue)
    {
        return _random.Next(maxValue);
    }

    public double NextDouble()
    {
        return _random.NextDouble();
    }
}
