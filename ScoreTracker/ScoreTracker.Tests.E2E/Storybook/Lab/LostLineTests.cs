using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class LostLineTests(StorybookFixture storybook) : LabTest(storybook)
{
    private ILocator Lost => Page.Locator("#components-reconnect-modal.components-reconnect-show, #components-reconnect-modal.components-reconnect-retrying");

    [Theory]
    [Trait("Verifies", "LIB-006")]
    [InlineData(Engine.Chrome)]
    public async Task EverythingStillOpensAndThePageHearsOfItOnceTheLineIsBack(Engine engine)
    {
        await OpenAsync("Live", engine);
        await PressAsync("load");
        await ExpectOpenAsync("loaded");

        Line.Cut();
        await Expect(Lost).ToHaveCountAsync(1);
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("loaded");
        await OpenDialogAsync("words");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("words");
        await Button("Your comment").ClickAsync();
        await Expect(Page.Locator(".piu-menu:popover-open")).ToHaveCountAsync(1);
        await PressAsync("more");
        await Expect(Page.Locator(".piu-pop:popover-open")).ToHaveCountAsync(1);
        await Expect(Box("heard")).ToHaveTextAsync("");

        Line.Restore();
        await Expect(Lost).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 20_000 });
        await Expect(Box("heard")).ToHaveTextAsync("loaded closed.");
        await Expect(Box("done")).ToHaveTextAsync("1 filled, 0 done");
        await PressAsync("load");
        await ExpectOpenAsync("loaded");
    }

    [Theory]
    [Trait("Verifies", "PAGE-006")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheSitesCardStandsOverAnOpenDialogAndLeavesItAsItWas(Engine engine)
    {
        await OpenAsync("LiveDropped", engine, phone: true);
        var (over, number) = (Page.Locator("dialog:modal .reconnect-over:popover-open"), Page.Locator("#form .digits > input"));
        await OpenDialogAsync("chart");
        await number.FillAsync("986540");

        for (var drop = 0; drop < 2; drop++)
        {
            Line.Cut();
            await over.GetByText("Reconnecting…").ClickAsync(new LocatorClickOptions { Timeout = 60_000 });

            Line.Restore();
            await Expect(Page.Locator(".reconnect-over")).ToHaveCountAsync(0, Patiently);
            await Expect(number).ToHaveValueAsync("986,540");
            await RedrawAsync();
        }

        await Page.Locator("#chart [data-saves]").ClickAsync();
        await Expect(Page.Locator("#form [role=alert]")).ToHaveTextAsync("It didn’t save.");
    }

    [Theory]
    [Trait("Verifies", "PAGE-006")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheSitesCardGoesWithTheDialogAndTryAgainCanBePressedOverIt(Engine engine)
    {
        await OpenAsync("LiveDropped", engine);
        Line.Cut();
        await Expect(Lost).ToHaveCountAsync(1, Patiently);
        await Expect(Page.Locator(".reconnect-over")).ToHaveCountAsync(0);

        await OpenDialogAsync("chart");
        await Expect(Page.Locator("dialog:modal .reconnect-over:popover-open")).ToHaveCountAsync(1);
        await Page.EvaluateAsync("""
            () => {
              Blazor.reconnect = () => { window.pressed = true; return Promise.resolve(true); }; const card = document.getElementById('components-reconnect-modal');
              card.className = 'components-reconnect-failed'; card.dispatchEvent(new CustomEvent('components-reconnect-state-changed', { detail: { state: 'failed' } }));
            }
            """);
        await Page.Locator(".reconnect-over").GetByText("Try again").ClickAsync();
        Assert.True(await Page.EvaluateAsync<bool>("pressed"));

        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("chart");
        await Expect(Page.Locator(".reconnect-over")).ToHaveCountAsync(0);
        await Expect(Page.Locator("#components-reconnect-modal")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task WhatWaitsInADialogOfTheSameNameComesOnceTheLineIsBack(Engine engine)
    {
        await OpenAsync("Rows", engine);
        await Expect(Page.Locator(".piu-ondemand")).ToHaveCountAsync(1);
        await Button("Details of odin").ClickAsync();
        await Expect(Page.Locator("[data-slot=odin] .piece")).ToHaveCountAsync(1);

        Line.Cut();
        await Expect(Lost).ToHaveCountAsync(1);
        await Button("Details of odin").ClickAsync();
        await Button("Open paradoxx").ClickAsync();
        await ExpectOpenAsync("paradoxx");
        await Expect(Page.Locator("[data-slot=paradoxx] .wait")).ToBeVisibleAsync();

        Line.Restore();
        await Expect(Page.Locator("[data-slot=paradoxx] .piece")).ToHaveTextAsync("paradoxx, pressed 0", new LocatorAssertionsToHaveTextOptions { Timeout = 20_000 });
        await Expect(Page.Locator(".piece")).ToHaveCountAsync(1);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task WhatTheBrowserDoesAloneIsNotTurnedOffWithTheRest(Engine engine)
    {
        await OpenAsync("Live", engine, before: page => page.Clock.InstallAsync());
        await Page.EvaluateAsync("document.documentElement.toggleAttribute('data-offline', true)");
        await Expect(Box("press")).ToHaveAttributeAsync("aria-disabled", "true");

        await OpenDialogAsync("words");
        await Page.Locator("#words > .foot > .piu-btn").ClickAsync();
        await ExpectClosedAsync("words");
        await OpenDialogAsync("asks");
        await Page.Keyboard.TypeAsync("half");
        await Page.Keyboard.PressAsync("Escape");
        await Button("Discard").ClickAsync();
        await ExpectClosedAsync("asks");
        await StopTheClockAsync();
        await Button("Your comment").ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Menuitem, new PageGetByRoleOptions { Name = "Edit" })).ToBeDisabledAsync();
        await Page.GetByRole(AriaRole.Menuitem, new PageGetByRoleOptions { Name = "Copy link" }).ClickAsync();
        await Expect(Page.Locator(".piu-tip[data-said]")).ToHaveTextAsync("Copied");
    }
}
