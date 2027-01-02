using System;
using System.Globalization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class VersionStampTextTests
{
    [Fact]
    [Trait("Verifies", "VERSION-011")]
    public void ANumberedPatchWithADatePrintsBoth()
    {
        var stamp = new VersionStamp(MixEnum.Phoenix, "2.06.0", new DateOnly(2024, 12, 26), 160);

        Assert.Equal("v2.06.0", VersionStampText.Patch(stamp));
        Assert.Equal("v2.06.0 · Dec 26, 2024", VersionStampText.Short(stamp));
    }

    [Fact]
    [Trait("Verifies", "VERSION-011")]
    public void ANumberedPatchWithoutADatePrintsTheVersionAlone()
    {
        Assert.Equal("v1.06.0", VersionStampText.Short(new VersionStamp(MixEnum.Prime, "1.06.0", null, 60)));
    }

    [Theory]
    [InlineData("Release")]
    [InlineData("Pre-v1.10")]
    [Trait("Verifies", "VERSION-011")]
    public void ANamedVersionIsNoPatchAndLeavesTheDayAlone(string name)
    {
        var stamp = new VersionStamp(MixEnum.ObgSeasonEvolution, name, new DateOnly(2000, 9, 3), 1);

        Assert.Null(VersionStampText.Patch(stamp));
        Assert.Equal("Sep 3, 2000", VersionStampText.Short(stamp));
    }

    [Theory]
    [InlineData("en-US", "Apr 2, 2004")]
    [InlineData("en-ZW", "Apr 2, 2004")]
    [InlineData("es-ES", "2 abr 2004")]
    [InlineData("es-MX", "2 abr 2004")]
    [InlineData("fr-FR", "2 avr. 2004")]
    [InlineData("it-IT", "2 apr 2004")]
    [InlineData("ja-JP", "2004年4月2日")]
    [InlineData("ko-KR", "2004년 4월 2일")]
    [InlineData("pt-BR", "2 de abr. de 2004")]
    [Trait("Verifies", "LANG-010")]
    public void ADayStandsTheWayItsLanguageWritesIt(string culture, string day)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            Assert.Equal(day, VersionStampText.Day(new DateOnly(2004, 4, 2)));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    [Trait("Verifies", "VERSION-011")]
    public void ANamedVersionWithNoDayNamesItselfRatherThanNothing()
    {
        Assert.Equal("Release", VersionStampText.Short(new VersionStamp(MixEnum.Extra, "Release", null, 1)));
    }
}
