using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ChangeTests : ComponentTestBase
{
    [Theory]
    [InlineData(3.29, "+3.2", "up")]
    [InlineData(-.4, "−0.40", "down")]
    [InlineData(.139, "+0.13", "up")]
    [InlineData(512.9, "+512", "up")]
    [InlineData(3, "+3", "up")]
    [InlineData(9.99, "+9.9", "up")]
    [InlineData(4.2, "+4.2", "up")]
    [InlineData(1204, "+1,204", "up")]
    [InlineData(9.9999999999, "+10", "up")]
    [InlineData(0.3999999999999773, "+0.40", "up")]
    [InlineData(429.99999999999994, "+430", "up")]
    [InlineData(.004, "–", "same")]
    [InlineData(-.004, "–", "same")]
    [InlineData(0, "–", "same")]
    public void AnAmountIsCutAndNeverRoundedUp(double by, string words, string way)
    {
        var change = Draw(by, ChangeKind.Amount);

        Assert.Equal((words, way), (change.TextContent, change.GetAttribute("data-way")));
    }

    [Theory]
    [InlineData(55, ChangeKind.Places, null, "Up 55 places", "up")]
    [InlineData(-1, ChangeKind.Places, null, "Down 1 place", "down")]
    [InlineData(55, ChangeKind.Places, "last week", "Up 55 places, since last week", "up")]
    [InlineData(1, ChangeKind.Difficulty, null, "1 harder", "harder")]
    [InlineData(-1, ChangeKind.Difficulty, null, "1 easier", "easier")]
    [InlineData(0, ChangeKind.Places, "July", "No change, since July", "same")]
    [InlineData(512, ChangeKind.Amount, "July", "Up 512, since July", "up")]
    [InlineData(512, ChangeKind.Amount, null, null, "up")]
    public void AnArrowIsReadAloudAndASignIsWords(double by, ChangeKind of, string? since, string? aloud, string way)
    {
        var change = Draw(by, of, since);

        Assert.Equal((aloud, aloud == null ? null : "img", way), (change.GetAttribute("aria-label"), change.GetAttribute("role"), change.GetAttribute("data-way")));
        Assert.Equal(by != 0 && of != ChangeKind.Amount ? 1 : 0, change.QuerySelectorAll("svg.tri").Length);
        Assert.Equal(by < 0, change.QuerySelector("svg.tri[data-down]") != null);
    }

    [Fact]
    public void BothEndsStandWithAnArrowBetweenThemAndByHowMuchBehind()
    {
        var change = RenderComponent<Change>(p => p.Add(c => c.From, "#809").Add(c => c.To, "#754").Add(c => c.By, 55).Add(c => c.Of, ChangeKind.Places));

        Assert.Equal(("#809", "#754", "55", "Up 55 places"), (change.Find(".from").TextContent, change.Find(".to").TextContent, change.Find(".by").TextContent, change.Find(".by").GetAttribute("aria-label")));
        Assert.Equal("up", change.Find(".piu-delta").GetAttribute("data-way"));
        Assert.Equal("ends", RenderComponent<Change>(p => p.Add(c => c.From, "22.00").Add(c => c.To, "22.13")).Find(".piu-delta").GetAttribute("data-way"));
    }

    [Fact]
    public void WhatWasNotThereBeforeIsNew()
    {
        var change = RenderComponent<Change>(p => p.Add(c => c.Size, Size.Large)).Find(".piu-delta");

        Assert.Equal(("New", "new", "large"), (change.TextContent, change.GetAttribute("data-way"), change.GetAttribute("data-size")));
    }

    private AngleSharp.Dom.IElement Draw(double by, ChangeKind of, string? since = null) => RenderComponent<Change>(p => p.Add(c => c.By, by).Add(c => c.Of, of).Add(c => c.Since, since)).Find(".piu-delta");
}
