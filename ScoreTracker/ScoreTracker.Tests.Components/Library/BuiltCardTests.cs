using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class BuiltCardTests : ComponentTestBase
{
    [Fact]
    public async Task AllOfItIsOnePress()
    {
        var pressed = 0;
        var card = Card(p => p.Add(c => c.OnOpen, () => { pressed++; }));

        Assert.Equal("BUTTON", Assert.Single(card.Nodes.OfType<IElement>()).NodeName);
        Assert.Single(card.FindAll("button, a, [tabindex]"));
        await card.Find("button").ClickAsync(new MouseEventArgs());
        Assert.Equal(1, pressed);
    }

    [Fact]
    public void AScreenReaderHearsItsWordsThenItsHistoryAndNothingTwice()
    {
        Assert.Equal("S19 is 20% passed Folder Lamp 13 more on top of 42 55 of 55 passed Session by session since 30 August", Heard(Card().Find("button")));
        Assert.Equal(["30 Aug", "Tue 24 Nov"], Card().FindAll(".ends > span").Select(day => day.TextContent));
    }

    [Fact]
    public void WhatItDoesNotHaveTakesNoRoom()
    {
        var card = RenderComponent<BuiltCard>(p => p.Add(c => c.Title, "3 better scores").Add(c => c.Line, "On charts passed as long ago as 6 Sep"));

        Assert.Empty(card.FindAll(".art, .piu-tag, .value, .pic, .ends"));
        Assert.Equal("--c:var(--mix-primary)", card.Find("button").GetAttribute("style"));
    }

    private IRenderedComponent<BuiltCard> Card(Action<ComponentParameterCollectionBuilder<BuiltCard>>? more = null) => RenderComponent<BuiltCard>(p =>
    {
        p.Add(c => c.Title, "S19 is 20% passed").Add(c => c.Tag, "Folder Lamp").Add(c => c.Line, "13 more on top of 42").Add(c => c.Value, "55 of 55").Add(c => c.Unit, "passed").Add(c => c.From, "30 Aug").Add(c => c.To, "Tue 24 Nov")
            .Add<DifficultyBubble>(c => c.Art!, bubble => bubble.Add(b => b.Type, ChartType.Single).Add(b => b.Level, 19).Add(b => b.Mix, MixEnum.Phoenix2))
            .Add<Climb>(c => c.Picture!, climb => climb.Add(c => c.Steps, SampleSessions.InAFolder).Add(c => c.High, 57).Add(c => c.Marks, SampleSessions.EveryTier).Add(c => c.Label, "Session by session since 30 August"));
        more?.Invoke(p);
    });

    private static string Heard(INode node) => node switch
    {
        IElement element when element.GetAttribute("aria-hidden") == "true" => "",
        IElement element when element.GetAttribute("aria-label") is { } label => label,
        IElement element => string.Join(' ', element.ChildNodes.Select(Heard).Where(words => words.Length > 0)),
        _ => node.TextContent.Trim()
    };
}
