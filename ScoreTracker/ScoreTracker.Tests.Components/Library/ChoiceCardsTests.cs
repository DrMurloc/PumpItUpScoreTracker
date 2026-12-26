using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ChoiceCardsTests : ComponentTestBase
{
    private static readonly Choice<string?>[] Ways =
    [
        new("public", "Public") { Note = "Anyone can look, and join with one press." }, new("invite", "Invite required"), new("private", "Private") { Disabled = true, Why = "Only for communities with members." }
    ];

    public ChoiceCardsTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void ACardIsNamedByItsWordsAndDescribedByItsSentenceAndByWhyItIsOff()
    {
        var cards = Draw(null);
        var inputs = cards.FindAll("input");

        Assert.Equal(["Public", "Invite required", "Private"], inputs.Select(input => cards.Find($"#{input.GetAttribute("aria-labelledby")}").TextContent));
        Assert.Equal("Anyone can look, and join with one press.", cards.Find($"#{inputs[0].GetAttribute("aria-describedby")}").TextContent);
        Assert.Null(inputs[1].GetAttribute("aria-describedby"));
        Assert.Equal(("Only for communities with members.", true), (cards.Find($"#{inputs[2].GetAttribute("aria-describedby")}").TextContent, inputs[2].HasAttribute("disabled")));
    }

    [Fact]
    public async Task NothingIsPickedUntilSomebodyDoes()
    {
        var heard = new List<string?>();
        var cards = Draw(null, p => p.Add(c => c.ValueChanged, EventCallback.Factory.Create<string?>(this, heard.Add)));
        Assert.Empty(cards.FindAll("input[data-on]"));

        await cards.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "Invite required" });

        Assert.Equal(["invite"], heard);
    }

    [Fact]
    public void WhatACardOpensIsBesideItsLabelSoAPressInThereDoesNotPick()
    {
        var cards = Draw("invite", p => p.Add(c => c.Detail, way => way == "invite" ? b => b.AddMarkupContent(0, "<button>Copy link</button>") : _ => { }));

        Assert.Equal("Copy link", cards.Find(".card > .more button").TextContent);
        Assert.Empty(cards.FindAll("label button"));
        Assert.Equal((1, 3), (cards.FindAll(".card").Count, cards.FindAll(".piu-card-choice").Count));
    }

    [Fact]
    public void WhatIsWrongIsSaidOverTheWholeQuestion()
    {
        var cards = Draw(null, p => p.Add(c => c.Error, "Pick one to go on."));
        var frame = cards.Find("[role=radiogroup]");

        Assert.Equal("Who can join", cards.Find($"#{frame.GetAttribute("aria-labelledby")}").TextContent);
        Assert.Equal("Pick one to go on.", cards.Find($"#{frame.GetAttribute("aria-describedby")}").TextContent);
        Assert.Equal("alert", cards.Find(".error").GetAttribute("role"));
    }

    private IRenderedComponent<ChoiceCards<string?>> Draw(string? value, Action<ComponentParameterCollectionBuilder<ChoiceCards<string?>>>? more = null) => RenderComponent<ChoiceCards<string?>>(p =>
    {
        p.Add(c => c.Label, "Who can join").Add(c => c.Items, Ways).Add(c => c.Value, value);
        more?.Invoke(p);
    });
}
