using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SettingRowTests : ComponentTestBase
{
    private static readonly RenderFragment ASwitch = builder =>
    {
        builder.OpenComponent<Switch>(0);
        builder.AddComponentParameter(1, "Value", true);
        builder.CloseComponent();
    };

    private static readonly RenderFragment AList = builder =>
    {
        builder.OpenComponent<Select<string>>(0);
        builder.AddComponentParameter(1, "Items", new Choice<string>[] { new("fr", "Français"), new("auto", "Automatique") });
        builder.AddComponentParameter(2, "Value", "fr");
        builder.CloseComponent();
    };

    public SettingRowTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void ItsNameIsTheControlsNameAndAPressOnItTurnsASwitch()
    {
        var flips = Draw(ASwitch);
        Assert.Equal(flips.Find("input").Id, flips.Find(".name > label").GetAttribute("for"));
        Assert.Empty(flips.FindAll(".text"));

        var picks = Draw(AList);
        Assert.Equal("Site theme", picks.Find($"#{picks.Find("select").GetAttribute("aria-labelledby")}").TextContent);
        Assert.Empty(picks.FindAll(".name > label, .label"));
        Assert.Contains("--longest:11", picks.Find(".control > .piu-field").GetAttribute("style"));
    }

    [Theory]
    [InlineData(SaveState.None, "", "none")]
    [InlineData(SaveState.Saving, "Saving", "saving")]
    [InlineData(SaveState.Saved, "Saved", "saved")]
    public void WhatItSaysAboutSavingComesAfterItsNameAndItsRoomIsThereFromTheStart(SaveState saved, string says, string look)
    {
        var row = Draw(ASwitch, p => p.Add(r => r.Saved, saved));

        Assert.Equal((says, look), (row.Find("[role=status]").TextContent, row.Find(".piu-setting").GetAttribute("data-saved")));
        Assert.Empty(row.FindAll(".error"));
        Assert.Empty(Draw(ASwitch).FindAll("[role=status]"));
    }

    [Theory]
    [InlineData(null, "That didn’t save.")]
    [InlineData("Phoenix 2 is closed for the night.", "Phoenix 2 is closed for the night.")]
    [Trait("Verifies", "LIB-016")]
    public void ASaveThatFailedSaysSoAndOffersToTryAgain(string? error, string says)
    {
        var row = Draw(ASwitch, p => p.Add(r => r.Saved, SaveState.Failed).Add(r => r.Error, error).Add(r => r.Note, "Changes the colors, not your mix."));

        Assert.Equal(($"{says} Try again", "alert"), (row.Find(".error").TextContent.Trim(), row.Find(".error").GetAttribute("role")));
        Assert.Equal("Try again", row.Find("button[data-resend]").TextContent);
    }

    private IRenderedComponent<SettingRow> Draw(RenderFragment control, Action<ComponentParameterCollectionBuilder<SettingRow>>? more = null) => RenderComponent<SettingRow>(p =>
    {
        p.Add(r => r.Label, "Site theme").Add(r => r.ChildContent, control);
        more?.Invoke(p);
    });
}
