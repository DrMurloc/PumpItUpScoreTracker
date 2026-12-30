using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Randomizer;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class PresetsTests : RandomizerTestBase
{
    private const string Window = ScoreTracker.Web.Components.Randomizer.Presets.Name;

    public PresetsTests()
    {
        SignIn();
        Mediator.Setup(m => m.Send(It.IsAny<SavePresetCommand>(), It.IsAny<CancellationToken>())).Returns((IRequest<bool> asked, CancellationToken _) =>
        {
            var save = (SavePresetCommand)asked;
            var wasThere = Presets.RemoveAll(preset => preset.SettingsName == save.Name && preset.Mix == save.Mix) > 0;
            Presets.Add(new SavedRandomizerSettings(save.Name, new RandomSettings(), save.Mix, save.Plan));
            return Task.FromResult(wasThere);
        });
    }

    [Fact]
    [Trait("Verifies", "PRESET-003")]
    public async Task TheWindowListsThoseOfTheMixInViewByNameAndSaysWhatEachDraws()
    {
        AddPreset("Warmup", MixEnum.Phoenix2, "1 level = S20", "4 level between S20-S22 and passed = false and songType = 'Arcade'");
        AddPreset("stamina", MixEnum.Phoenix2, "3 songType = 'Arcade'");
        AddPreset("One of each", MixEnum.Phoenix2, DrawPlan.From([DrawBucket.From(1, 3, "level between S20-S22", oneEach: true)]));
        AddPreset("Old", MixEnum.Phoenix, "3 level = S20");
        AddPreset("Rise", MixEnum.Rise, "3 level = S20");
        AddPreset("Older", MixEnum.Phoenix, "3 level = S20");
        var page = Page();

        await TurnAsync(page, Window, true);

        Assert.Equal(["One of each: 3 S20–S22 1 each", "stamina: 3 any level Arcade only", "Warmup: 1 S20 , 4 S20–S22 Not passed, Arcade only"], RowsIn(page));
        Assert.Equal("On other mixes: Phoenix (2), Rise (1)", page.Find("#rz-presets .elsewhere").TextContent);
        Assert.Empty(page.FindAll("#rz-presets .elsewhere a, #rz-presets .elsewhere button"));
    }

    [Theory]
    [InlineData(5, "On other mixes: Phoenix (5)")]
    [InlineData(0, null)]
    [Trait("Verifies", "PRESET-003")]
    public async Task WithNoneOnThisMixItSaysHowToGetOneAndWhereTheOthersAre(int elsewhere, string? foot)
    {
        for (var i = 0; i < elsewhere; i++) AddPreset($"Finals {i}", MixEnum.Phoenix, "3 level = S20");
        var page = Page();

        await TurnAsync(page, Window, true);

        Assert.Equal("No presets yet", page.Find("#rz-presets .piu-empty b").TextContent);
        Assert.Equal("Save one from the menu, and it waits here.", page.Find("#rz-presets .piu-empty p").TextContent);
        Assert.Equal(foot, page.FindAll("#rz-presets .elsewhere").SingleOrDefault()?.TextContent);
    }

    [Fact]
    [Trait("Verifies", "PRESET-003")]
    [Trait("Verifies", "PRESET-012")]
    public async Task APressDealsThePresetAtOnceAndMarksItAndTheArrowBringsBackTheDrawFromBefore()
    {
        AddPreset("Friday Pool", MixEnum.Phoenix2, "4 level between S20-S22", "3 level = D21");
        var page = await PageOfAsync("3 level = S15");
        var was = CardsOn(page);
        await StartAMatchAsync(page, "Finals");
        await PressInTheMatchAsync(page, "Back to the draw");

        await OpenAsync(page, "Friday Pool");

        Assert.False(page.Find("#rz-presets").GetAttribute("data-wish")!.StartsWith("open"));
        Assert.Equal((7, "Draw 7"), (CardsOn(page).Length, DrawSays(page)));
        Assert.Equal(["4 cards from S20–S22", "3 cards from D21"], RowsOn(page));
        Assert.DoesNotContain(CardsOn(page), was.Contains);
        await SavesAsync();
        Assert.Equal((7, 2, null), (Kept!.Cards.Count, Kept.Plan!.Buckets.Count, Kept.Name));
        await TurnAsync(page, Window, true);
        Assert.Contains("data-picked", page.Find("#rz-presets .piu-listrow").OuterHtml);

        await PressAsync(page, "Undo");
        Assert.Equal(was, CardsOn(page));
        Assert.Contains(page.FindAll(".piu-menu button"), row => row.TextContent.Trim() == "Back to the match");
    }

    [Fact]
    [Trait("Verifies", "PRESET-012")]
    [Trait("Verifies", "PRESET-007")]
    public async Task WhatIsChangedAfterwardsLeavesThePresetAsItWas()
    {
        AddPreset("Friday Pool", MixEnum.Phoenix2, "4 level between S20-S22");
        var page = Page();
        await OpenAsync(page, "Friday Pool");

        await page.Find(".rz-go .rz-number input").ChangeAsync(new ChangeEventArgs { Value = "6" });
        await DrawAsync(page);
        Assert.Equal(6, CardsOn(page).Length);
        await OpenAsync(page, "Friday Pool");

        Assert.Equal(4, CardsOn(page).Length);
        Mediator.Verify(m => m.Send(It.IsAny<SavePresetCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "PRESET-005")]
    public async Task DeletingAsksFirstAndTakesTheOneOnThisMix()
    {
        AddPreset("Old Pool", MixEnum.Phoenix2, "4 level = S20");
        AddPreset("Old Pool", MixEnum.Phoenix, "4 level = S20");
        var page = Page();
        await TurnAsync(page, Window, true);

        Assert.Equal("Delete Old Pool?", page.Find("#rz-presets .piu-confirm .ask b").TextContent);
        Assert.Equal(["No, keep it", "Delete"], [page.Find("#rz-presets [data-no]").TextContent.Trim(), page.Find("#rz-presets [data-yes] .yes").TextContent]);
        Mediator.Verify(m => m.Send(It.IsAny<DeleteRandomSettingsCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        await page.Find("#rz-presets [data-yes]").ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(new DeleteRandomSettingsCommand("Old Pool", MixEnum.Phoenix2), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Empty(RowsIn(page));
        Assert.Equal("On other mixes: Phoenix (1)", page.Find("#rz-presets .elsewhere").TextContent);
    }

    [Fact]
    [Trait("Verifies", "PRESET-006")]
    public async Task ALinkIsThereBeforeThePressAndStaysTheSame()
    {
        var shared = Guid.NewGuid();
        AddPreset("Finals", MixEnum.Phoenix2, "4 level = S20");
        Presets[0] = Presets[0] with { LinkId = shared };
        AddPreset("Pools", MixEnum.Phoenix2, "4 level = S20");
        var page = Page();
        await TurnAsync(page, Window, true);
        var links = page.FindAll("#rz-presets [data-copy]");
        Assert.Equal(($"http://localhost/Randomizer/Settings/{shared}", "Link copied", "Copy link"), (links[0].GetAttribute("data-copy"), links[0].GetAttribute("data-said"), links[0].GetAttribute("aria-label")));
        var fresh = Guid.Parse(links[1].GetAttribute("data-copy")!.Split('/')[^1]);

        await links[1].ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(new CreateSettingsShareLinkCommand("Pools", MixEnum.Phoenix2, fresh), It.IsAny<CancellationToken>()), Times.Once);
        Assert.EndsWith($"{fresh}", page.FindAll("#rz-presets [data-copy]")[1].GetAttribute("data-copy"));
    }

    [Theory]
    [InlineData("S20–S22, Not passed", "3 level between S20-S22 and passed = false")]
    [InlineData("S20–S22", "3 level between S20-S22")]
    [InlineData("", "3 level = S20", "2 level = D20")]
    [Trait("Verifies", "PRESET-002")]
    public async Task TheNameIsProposedFromWhatADrawWithOneBucketAsksFor(string name, params string[] buckets)
    {
        var page = await PageOfAsync(buckets);

        Assert.Equal(name, page.Find($"#{SaveAsPreset.Name} input").GetAttribute("value") ?? "");
    }

    [Fact]
    [Trait("Verifies", "PRESET-001")]
    [Trait("Verifies", "PRESET-002")]
    public async Task ThePlanOnThePageIsSavedDrawnOrNotUnderANewNameAndOverAnOldOne()
    {
        var page = await PageOfAsync("3 level between S20-S22");
        await StrokeAsync(page, "d20 d21");
        await WriteAsync(page, "level between D20-D21 and songt", isDone: false);

        await SaveAsync(page, " Finals ");
        Assert.Equal("Saved as preset: Finals", JSInterop.Messages().Last().Words);
        Assert.Equal((MixEnum.Phoenix2, "level between D20-D21"), (Presets.Single().Mix, Presets.Single().Plan!.Buckets.Single().Filter));

        await SaveAsync(page, "finals");
        Assert.Equal("The preset finals is this draw now", JSInterop.Messages().Last().Words);
        Assert.Single(Presets);
    }

    [Theory]
    [InlineData("  ", "Give it a name.")]
    [InlineData(101, null)]
    [Trait("Verifies", "PRESET-002")]
    public async Task ABlankNameOrOneThatIsTooLongSavesNothing(object name, string? says)
    {
        var page = await PageOfAsync("3 level between S20-S22");

        await SaveAsync(page, name is int letters ? new string('n', letters) : (string)name);

        Assert.Empty(Presets);
        Assert.False(page.Find($"#{SaveAsPreset.Name}").GetAttribute("data-wish")?.StartsWith("close") == true);
        if (says != null) Assert.Contains(says, page.Find($"#{SaveAsPreset.Name} .body").TextContent);
    }

    [Fact]
    [Trait("Verifies", "PRESET-002")]
    public async Task APresetThatWasNotSavedSaysSoAndIsTriedAgain()
    {
        var page = await PageOfAsync("3 level between S20-S22");
        Mediator.SetupSequence(m => m.Send(It.IsAny<SavePresetCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException()).ReturnsAsync(false);

        await SaveAsync(page, "Finals");
        var failed = JSInterop.Messages().Last();
        Assert.Equal("That didn’t save.", failed.Words);
        await JSInterop.PressInAMessage(page, "TryAgain", failed.Act);

        page.WaitForAssertion(() => Assert.Equal("Saved as preset: Finals", JSInterop.Messages().Last().Words));
    }

    [Fact]
    [Trait("Verifies", "PRESET-002")]
    public async Task APlayerWithAsManyPresetsAsThereCanBeReadsWhyNoneIsAdded()
    {
        var page = await PageOfAsync("3 level between S20-S22");
        Mediator.Setup(m => m.Send(It.IsAny<SavePresetCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new RandomizerException("A player has 100 presets at most."));

        await SaveAsync(page, "Finals");

        Assert.Equal("A player has 100 presets at most.", JSInterop.Messages().Last().Words);
    }

    private void AddPreset(string name, MixEnum mix, params string[] buckets) => AddPreset(name, mix, DrawPlan.From(buckets.Select((bucket, i) =>
        DrawBucket.From(i + 1, int.Parse(bucket[..bucket.IndexOf(' ')]), bucket[(bucket.IndexOf(' ') + 1)..]))));

    private void AddPreset(string name, MixEnum mix, DrawPlan plan) => Presets.Add(new SavedRandomizerSettings(name, new RandomSettings(), mix, plan));

    private async Task OpenAsync(IRenderedFragment page, string name)
    {
        await TurnAsync(page, Window, true);
        await page.FindAll("#rz-presets .piu-listrow .title").Single(title => title.TextContent.Trim() == name).ClickAsync(new MouseEventArgs());
        Clock.Goes(2);
        UntilThePageKnowsItIsKept(page);
    }

    private async Task SaveAsync(IRenderedFragment page, string name)
    {
        await TurnAsync(page, SaveAsPreset.Name, true);
        await page.Find($"#{SaveAsPreset.Name} input").ChangeAsync(new ChangeEventArgs { Value = name });
        await page.Find($"#{SaveAsPreset.Name} .foot button").ClickAsync(new MouseEventArgs());
    }

    private static string[] RowsIn(IRenderedFragment page) => page.FindAll("#rz-presets .piu-listrow").Select(row => $"{row.QuerySelector(".title")!.TextContent.Trim()}: " +
        string.Join(", ", row.QuerySelectorAll(".one").Select(one => $"{one.QuerySelector("b")!.TextContent} {one.QuerySelector(".piu-levelspan")!.GetAttribute("aria-label")} {one.QuerySelector("small")?.TextContent}"))).ToArray();
}
