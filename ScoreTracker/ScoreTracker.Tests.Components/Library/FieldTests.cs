using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class FieldTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void WhatStandsInItIsAGroupWithTheLabelForAName()
    {
        var field = Draw(p => p.Add(f => f.Note, "Discord asks you to confirm.").AddChildContent("<button>Link Discord</button>"));
        var frame = field.Find(".piu-field");

        Assert.Equal("group", frame.GetAttribute("role"));
        Assert.Equal("Discord", field.Find($"#{frame.GetAttribute("aria-labelledby")}").TextContent);
        Assert.Equal("Discord asks you to confirm.", field.Find($"#{frame.GetAttribute("aria-describedby")}").TextContent);
        Assert.Equal("Link Discord", field.Find(".slot > button").TextContent);
    }

    [Theory]
    [InlineData(false, null, null, "The note.", ".help")]
    [InlineData(false, null, "Why not.", "The note.", ".help")]
    [InlineData(true, null, "Why not.", "Why not.", ".help")]
    [InlineData(true, null, null, "The note.", ".help")]
    [InlineData(true, "It’s wrong.", "Why not.", "It’s wrong.", ".error")]
    public void WhatIsWrongComesBeforeWhyItIsOffAndBothBeforeTheNote(bool disabled, string? error, string? why, string says, string look)
    {
        var field = Draw(p => p.Add(f => f.Note, "The note.").Add(f => f.Disabled, disabled).Add(f => f.Error, error).Add(f => f.Why, why));

        Assert.Equal((says, field.Find(look).Id), (field.Find(look).TextContent.Trim(), field.Find(".piu-field").GetAttribute("aria-describedby")));
        Assert.Equal((error != null, disabled), (field.Find(".piu-field").HasAttribute("data-error"), field.Find(".piu-field").HasAttribute("data-off")));
    }

    [Fact]
    public void OptionalIsAWordAfterTheNameAndHelpAMarkBesideIt()
    {
        var field = Draw(p => p.Add(f => f.Optional, true).Add(f => f.Help, "For your roles."));

        Assert.Equal("Discord optional", field.Find(".label > span").TextContent);
        Assert.Equal("About Discord", field.Find(".label > .piu-info").GetAttribute("aria-label"));
        Assert.Empty(Draw(_ => { }).FindAll(".label > i, .piu-info, .help, .error"));
    }

    private IRenderedComponent<Field> Draw(Action<ComponentParameterCollectionBuilder<Field>> more) => RenderComponent<Field>(p =>
    {
        p.Add(f => f.Label, "Discord");
        more(p);
    });
}
