using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class JudgementsTests : ComponentTestBase
{
    private static readonly JudgementCounts Counts = new(1159, 13, 0, 1, 2, 781);

    [Theory]
    [InlineData(Size.Medium)]
    [InlineData(Size.Small)]
    public void WhateverIsDrawnItIsReadWithItsNames(Size size)
    {
        var row = RenderComponent<Judgements>(p => p.Add(j => j.Counts, Counts).Add(j => j.Mix, MixEnum.Phoenix2).Add(j => j.Size, size));

        Assert.Equal(("img", "1,159 Perfect, 13 Greats, 0 Goods, 1 Bad, 2 Misses, longest combo 781"), (row.Find(".piu-judge").GetAttribute("role"), row.Find(".piu-judge").GetAttribute("aria-label")));
        Assert.Equal("1,159", row.Find("[data-judge=perfect] > b").TextContent);
        Assert.Equal(["good"], row.FindAll("[data-none]").Select(none => none.GetAttribute("data-judge")));
    }

    [Fact]
    public void SmallItHasFirstLettersForTheWordsAndACrossForTheCombo()
    {
        var row = RenderComponent<Judgements>(p => p.Add(j => j.Counts, Counts).Add(j => j.Mix, MixEnum.Phoenix2).Add(j => j.Size, Size.Small));

        Assert.Equal(["P1,159", "Gr13", "Go0", "B1", "M2", "×781"], row.FindAll(".j").Select(part => part.TextContent));
    }

    [Fact]
    public async Task ItIsAButtonOnlyWhereItOpensSomething()
    {
        var opened = 0;
        var row = RenderComponent<Judgements>(p => p.Add(j => j.Counts, Counts with { MaxCombo = null }).Add(j => j.Mix, MixEnum.Phoenix2).Add(j => j.OnOpen, EventCallback.Factory.Create(this, () => opened++)));

        await row.Find("button.piu-judge").ClickAsync(new MouseEventArgs());

        Assert.Equal(1, opened);
        Assert.StartsWith("What this score lost: 1,159 Perfect", row.Find("button").GetAttribute("aria-label"));
        Assert.Empty(row.FindAll("[data-judge=combo]"));
    }
}
