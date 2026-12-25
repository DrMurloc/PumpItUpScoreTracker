using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SkillTagTests : ComponentTestBase
{
    [Theory]
    [InlineData(SkillKind.Brackets, "--kind:var(--badgecat-brackets)", false)]
    [InlineData(SkillKind.StaminaAndRuns, "--kind:var(--badgecat-staminaandruns)", false)]
    [InlineData(SkillKind.DoublesTech, "--kind:var(--badgecat-doublestech)", false)]
    [InlineData(SkillKind.None, null, true)]
    public void ItsColorIsItsKindAndWhatHasNoKindIsPlain(SkillKind kind, string? color, bool plain)
    {
        var tag = RenderComponent<SkillTag>(p => p.Add(t => t.Name, "Runs").Add(t => t.Category, kind)).Find("span.piu-skill");

        Assert.Equal((color, plain, false), (tag.GetAttribute("style"), tag.HasAttribute("data-plain"), tag.HasAttribute("data-core")));
    }

    [Fact]
    public void ARareOneIsSaidAndItsAmountComesLast()
    {
        var tag = RenderComponent<SkillTag>(p => p.Add(t => t.Name, "Hands").Add(t => t.Category, SkillKind.Tech).Add(t => t.Core, true).Add(t => t.Rare, true).Add(t => t.Amount, "12%"));

        Assert.Equal("✦Rare: Hands 12%", tag.Find("[data-core]").TextContent);
        Assert.Equal("true", tag.Find("i").GetAttribute("aria-hidden"));
    }

    [Fact]
    public void WhatTheHardestPartIsMadeOfHasTheColorsOfItsOwnKinds()
    {
        var tag = RenderComponent<SkillTag>(p => p.Add(t => t.Name, "Hardest 23s:").Add(t => t.Category, SkillKind.None)
            .Add(t => t.Parts, [new SkillPart("Runs", SkillKind.StaminaAndRuns), new SkillPart("Bracket Runs", SkillKind.Brackets)]));

        Assert.Equal("Hardest 23s: Runs, Bracket Runs", tag.Find(".piu-skill").TextContent);
        Assert.Equal(["--kind:var(--badgecat-staminaandruns)", "--kind:var(--badgecat-brackets)"], tag.FindAll(".piu-skill > span").Select(part => part.GetAttribute("style")));
    }

    [Fact]
    public void WithAnAddressItIsALink()
    {
        Assert.Equal("/Charts?Badge=Runs", RenderComponent<SkillTag>(p => p.Add(t => t.Name, "Runs").Add(t => t.Category, SkillKind.StaminaAndRuns).Add(t => t.Href, "/Charts?Badge=Runs")).Find("a.piu-skill").GetAttribute("href"));
    }
}
