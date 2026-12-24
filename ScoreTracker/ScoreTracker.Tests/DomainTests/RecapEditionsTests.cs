using System;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class RecapEditionsTests
{
    [Theory]
    [Trait("Verifies", "DECK-001")]
    [InlineData("2026-01-01T04:59:59Z", false)]
    [InlineData("2026-01-01T05:00:00Z", true)]
    [InlineData("2027-01-01T04:30:00Z", true)]
    [InlineData("2027-01-01T05:00:00Z", false)]
    [InlineData("2027-01-01T05:10:00Z", false)]
    public void TheYearHoldsItsFirstMomentAndNotItsLast(string moment, bool isInIt)
    {
        Assert.Equal(isInIt, RecapEditions.Year2026.Covers(DateTimeOffset.Parse(moment)));
    }

    [Theory]
    [Trait("Verifies", "DECK-001")]
    [InlineData("2027-02-01T11:59:59Z", false)]
    [InlineData("2027-02-01T12:00:00Z", true)]
    public void TheYearIsFinalFromNoonOnTheFirstOfFebruary(string moment, bool isFinal)
    {
        Assert.Equal(isFinal, RecapEditions.Year2026.IsFinalAt(DateTimeOffset.Parse(moment)));
    }

    [Fact]
    [Trait("Verifies", "DECK-001")]
    public void TheYearIsToldOnTheMixesOfIt()
    {
        Assert.Equal(new[] { MixEnum.Phoenix2, MixEnum.Phoenix, MixEnum.Rise, MixEnum.RiseArcade },
            RecapEditions.Year2026.Mixes);
        Assert.Equal("2026", RecapEditions.Year2026.Key);
    }
}
