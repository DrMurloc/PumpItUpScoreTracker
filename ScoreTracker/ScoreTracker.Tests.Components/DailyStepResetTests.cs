using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ScoreTracker.Web;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class DailyStepResetTests : ComponentTestBase
{
    [Theory]
    [InlineData(26 * 60 + 5, "1d 2h")]
    [InlineData(24 * 60, "1d 0h")]
    [InlineData(3 * 60 + 15, "3h 15m")]
    [InlineData(4, "4m")]
    [InlineData(0.4, "1m")]
    [InlineData(0, null)]
    [InlineData(-5, null)]
    [Trait("Verifies", "DAILY-009")]
    [Trait("Verifies", "BOARDS-018")]
    public void WhatIsLeftReadsInItsTwoLargestParts(double minutesLeft, string? expected)
    {
        var now = new DateTimeOffset(2026, 12, 22, 20, 0, 0, TimeSpan.Zero);

        Assert.Equal(expected, DailyStepReset.In(now.AddMinutes(minutesLeft), now,
            Services.GetRequiredService<IStringLocalizer<App>>()));
    }
}
