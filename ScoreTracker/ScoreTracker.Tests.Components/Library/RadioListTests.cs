using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class RadioListTests : ComponentTestBase
{
    private static readonly Choice<string?>[] Rules =
    [
        new("percent", "Top {0} %") { Note = "Of your peers." }, new("places", "Top {0} places"), new("off", "Nothing glows") { Disabled = true, Why = "Pick your peers first." }
    ];

    private readonly List<string?> _heard = [];

    public RadioListTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-028")]
    public async Task OneLineIsPickedAtMost()
    {
        var list = Draw(null);
        Assert.Empty(list.FindAll("input[data-on]"));

        await list.FindAll("input[type=radio]")[1].ChangeAsync(new ChangeEventArgs { Value = "1" });
        Assert.Equal(["places"], _heard);

        Assert.Equal(["Top {0} places"], Draw("places").FindAll(".piu-check:has([data-on]) > .text").Select(words => words.TextContent));
    }

    [Fact]
    [Trait("Verifies", "LIB-028")]
    public void ABoxStandsAmongTheWordsOfItsLine()
    {
        var line = Draw("percent", p => p.Add(l => l.Box, rule => builder => builder.AddContent(0, $"[{rule}]"))).FindAll(".piu-check > .text");

        Assert.Equal(["Top [percent] %Of your peers.", "Top [places] places", "Nothing glows"], line.Select(words => words.TextContent));
        Assert.Equal("Of your peers.", line[0].QuerySelector("small")!.TextContent);
    }

    [Fact]
    [Trait("Verifies", "LIB-028")]
    public void ALongerWordInALineLeavesItsBoxAsItIs()
    {
        var list = Draw("places", p => p.Add(l => l.Box, _ => Places(3)));
        var box = list.FindComponents<NumberField<int>>()[1].Instance;

        list.SetParametersAndRender(p => p.Add(l => l.Items, [Rules[0], new Choice<string?>("places", "Top {0} place"), Rules[2]]));

        Assert.Same(box, list.FindComponents<NumberField<int>>()[1].Instance);
        Assert.Equal("Top  place", list.FindAll(".text")[1].TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public void WhatIsWrongInABoxIsSaidInItsOwnLine()
    {
        var list = Draw("places", p => p.Add(l => l.Box, rule => Places(rule == "places" ? 60 : 3)));
        var wrong = list.Find(".error");

        Assert.Equal(("Pick 50 or fewer.", "alert"), (wrong.TextContent, wrong.GetAttribute("role")));
        Assert.Equal("Top  places", wrong.ParentElement!.QuerySelector(".text")!.TextContent.Trim());
        Assert.All(wrong.ParentElement.QuerySelectorAll("input"), input => Assert.Equal(wrong.Id, input.GetAttribute("aria-describedby")));

        list.SetParametersAndRender(p => p.Add(l => l.Box, _ => Places(3)));
        list.WaitForAssertion(() => Assert.Empty(list.FindAll(".error")));
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void OneThatIsOffSaysWhyInPlaceOfItsNote()
    {
        var off = Draw("percent").Find("input[disabled]");

        Assert.Equal("Pick your peers first.", off.ParentElement!.QuerySelector($"#{off.GetAttribute("aria-describedby")}")!.TextContent);
    }

    [Fact]
    public void WhatALineOpensIsBesideItsLabelSoAPressInThereDoesNotPick()
    {
        var list = Draw("percent", p => p.Add(l => l.Detail, rule => rule == "places" ? b => b.AddMarkupContent(0, "<button>5</button>") : _ => { }));

        Assert.Equal("5", list.Find(".line > .more button").TextContent);
        Assert.Empty(list.FindAll("label button"));
    }

    private static RenderFragment Places(int value) => builder =>
    {
        builder.OpenComponent<NumberField<int>>(0);
        builder.AddComponentParameter(1, "Label", "places");
        builder.AddComponentParameter(2, "Inline", true);
        builder.AddComponentParameter(3, "Max", 50);
        builder.AddComponentParameter(4, "Value", value);
        builder.CloseComponent();
    };

    private IRenderedComponent<RadioList<string?>> Draw(string? value, Action<ComponentParameterCollectionBuilder<RadioList<string?>>>? more = null) => RenderComponent<RadioList<string?>>(p =>
    {
        p.Add(l => l.Label, "Glow").Add(l => l.Items, Rules).Add(l => l.Value, value).Add(l => l.ValueChanged, EventCallback.Factory.Create<string?>(this, _heard.Add));
        more?.Invoke(p);
    });
}
