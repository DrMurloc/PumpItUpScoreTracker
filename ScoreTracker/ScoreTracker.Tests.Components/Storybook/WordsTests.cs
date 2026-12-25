using System.Text.RegularExpressions;
using Bunit;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Storybook;

public sealed class WordsTests : StorybookTestBase
{
    private static readonly Regex CodeInAValue = new(@"^\w*\.[A-Z]\w*\(\)$|^(?:System|Microsoft|ScoreTracker)\.[A-Z][\w.`]*(?:\[.*)?$", RegexOptions.None, TimeSpan.FromSeconds(1));

    private static readonly Regex NotForReaders = new(
        @"\bMud(?:Blazor|[A-Z]\w+)|\bApexCharts\b|\b[Tt]oday[’']s (?:site|page|app|code)\b|\bToday (?:it|there|the site|we)\b|" +
        @"\bnew to the site\b|\b[Tt]akes over from\b|\b[Dd]ecisions?\b|\bADR\b|\bmock\b");

    [Theory]
    [MemberData(nameof(Pages))]
    public void NoPageTalksAboutTodaysSiteMudBlazorOrADecision(string page)
    {
        Assert.Empty(NotForReaders.Matches(Open(page).Markup).Select(m => m.Value));
    }

    [Theory]
    [InlineData("In place of a MudButton")]
    [InlineData("Today it’s 14 px")]
    [InlineData("today’s site has 27")]
    [InlineData("17 decisions, each drawn both ways")]
    public void WhatTheySaidInTheMockIsFound(string words)
    {
        Assert.Matches(NotForReaders, words);
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public void NothingOnAPageHasCodeWhereItsValueShouldBe(string page)
    {
        Assert.Empty(Open(page).FindAll("*").SelectMany(part => part.Attributes).Where(each => CodeInAValue.IsMatch(each.Value)).Select(each => $"{each.Name}={each.Value}").Distinct());
    }

    [Theory]
    [InlineData("False.When()")]
    [InlineData("System.Func`2[System.Int32,System.String]")]
    [InlineData("ScoreTracker.Components.ChartItem")]
    public void CodeInAValueIsFound(string value)
    {
        Assert.Matches(CodeInAValue, value);
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public void EveryLinkToAnotherPageLeadsToOne(string page)
    {
        var addresses = Open(page).FindAll("a[href]").Select(a => a.GetAttribute("href")!.Split('#', '?')[0])
            .Where(href => href.StartsWith("/Components", StringComparison.Ordinal)).Distinct();

        Assert.All(addresses, href => Assert.Contains(Stories.All, story => story.Href == href));
    }
}
