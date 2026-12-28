using System;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class LifeOfAMatchTests
{
    private static readonly DateTimeOffset Friday = new(2026, 12, 25, 22, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null, 11, null)]
    [InlineData(null, 23.99, null)]
    [InlineData(null, 24, 24.0)]
    [InlineData(null, 25, 24.0)]
    [InlineData(2.0, 3, 2.0)]
    [InlineData(2.0, 900, 2.0)]
    [Trait("Verifies", "TDRAW-018")]
    public void AMatchEndsWhenStaffEndItOrADayAfterItsLastChange(double? endedAfter, double hours, double? expected)
    {
        var match = new DrawDto(Guid.NewGuid(), Guid.NewGuid(), MixEnum.Phoenix2, Guid.NewGuid(), [], "Pools #3",
            DoneAt: endedAfter is { } after ? Friday.AddHours(after) : null, CreatedAt: Friday.AddHours(-9), UpdatedAt: Friday);

        Assert.Equal(expected is { } end ? Friday.AddHours(end) : (DateTimeOffset?)null, match.EndedAt(Friday.AddHours(hours)));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-023")]
    public void ALongPresetLeavesRoomForItsNumber()
    {
        var name = NamesOfDraws.NextFor(new string('p', 100), []);

        Assert.True(name.Length <= NamesOfDraws.MostLetters);
        Assert.EndsWith("p #1", name);
        Assert.EndsWith("p #2", NamesOfDraws.NextFor(new string('p', 100), [name, null]));
    }
}
