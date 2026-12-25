using Microsoft.Playwright;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

public sealed class ImportTests(StorybookFixture storybook) : PanelTestBase(storybook), IDisposable
{
    private const string Connected = $"{Here}&connects";
    private const int Phone = 390;
    private const int Desktop = 1280;

    private readonly Relay _line = new(storybook.Http.BaseAddress!);

    private ILocator Import => Panel.Locator("[data-panel=import]");

    private ILocator Button => Import.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Import Scores", Exact = true });

    private ILocator Tag => Import.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "PLAYERONE Saved on this device" });

    private ILocator Offline => Import.GetByText("Importing needs a connection.");

    public void Dispose()
    {
        _line.Cut();
    }

    private Task OpenWithAsync(ImportStartOutcome? saved, Engine engine = Engine.Chrome, int width = Desktop, string address = Connected,
        Func<IPage, Task>? before = null)
    {
        return OpenAsync(address, engine, width, through: _line.Address, before: async page =>
        {
            await page.AddInitScriptAsync($$"""
                window.reads = 0;
                const read = Storage.prototype.getItem;
                Storage.prototype.getItem = function (key) {
                    if (key === 'piu.importCredential.v1') window.reads += 1;
                    return read.call(this, key);
                };
                if ('{{saved}}' && !localStorage.getItem('saved-once')) {
                    localStorage.setItem('saved-once', 'yes');
                    localStorage.setItem('piu.importCredential.v1', '{"KeyId":"11111111-2222-3333-4444-555555555555","Ciphertext":"{{saved}}","Generation":0}');
                }
                """);
            if (before != null) await before(page);
        });
    }

    private static Task<string[]> OrderAsync(ILocator parts)
    {
        return parts.EvaluateAllAsync<string[]>("parts => parts.filter(part => part.checkVisibility()).map(part => part.dataset.panel)");
    }

    private Task OpenThePanelAsync()
    {
        return Page.EvaluateAsync("shell.openSearch()");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "MENUIMP-001")]
    [Trait("Verifies", "MENUIMP-004")]
    [Trait("Verifies", "MENUIMP-011")]
    [Trait("Verifies", "MENUIMP-012")]
    public async Task OnePressImportsAndThePanelShowsItAgainOnceItIsOpenedAgain(Engine engine)
    {
        await OpenWithAsync(ImportStartOutcome.Started, engine);
        await Menu.ClickAsync();
        await Expect(Tag).ToBeVisibleAsync();
        await Expect(Offline).ToBeHiddenAsync();
        Assert.Equal(["answers", "import"], await OrderAsync(Panel.Locator(".sh-left > *")));

        await Button.ClickAsync();
        await Expect(Import).ToHaveTextAsync("Starting import… You can leave this page.", new LocatorAssertionsToHaveTextOptions { UseInnerText = true });
        await ExpectOpenAsync();
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync();
        await MadeUpSite.ReportAsync("Saving chart result 40 of 120", 14);
        await OpenThePanelAsync();

        await Expect(Import.GetByRole(AriaRole.Status)).ToContainTextAsync("Saving chart result 40 of 120");
        await MadeUpSite.ReportAsync("Charts finished saving");
        await Expect(Import).ToContainTextAsync("Imported 14 new scores");
        await Expect(Import.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "View your session" }))
            .ToHaveAttributeAsync("href", "/Player/11111111-1111-1111-1111-111111111111/Sessions");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "MENUIMP-001")]
    [Trait("Verifies", "NAV-029")]
    public async Task OnAPhoneItStandsFirstAndAfterTheRowsThatFoundIt(Engine engine)
    {
        await OpenWithAsync(ImportStartOutcome.Started, engine, Phone);
        var parts = Panel.Locator("[data-panel=scroll] > *");
        await Menu.TapAsync();
        await Expect(Tag).ToBeVisibleAsync();
        Assert.Equal(["import", "answers", "pages"], await OrderAsync(parts));

        await TypeAsync("upload");
        await Expect(Marked).ToHaveAttributeAsync("data-id", "import-scores");
        Assert.Equal(["answers", "import"], await OrderAsync(parts));
        await TypeAsync("gargoyle");
        await Expect(Import).ToBeHiddenAsync();
        await Box.FillAsync("");
        Assert.Equal(["import", "answers", "pages"], await OrderAsync(parts));

        await Button.TapAsync();
        await Expect(Import.GetByRole(AriaRole.Status)).ToBeVisibleAsync();
        await Page.EvaluateAsync("history.back()");
        await ExpectClosedAsync();
        await Expect(Page.Locator("h1")).ToHaveTextAsync("/TierLists/Single/21");
    }

    [Theory]
    [InlineData("", "Phoenix 2")]
    [InlineData("xx", "XX")]
    [InlineData("rise", "Rise")]
    [Trait("Verifies", "MENUIMP-001")]
    [Trait("Verifies", "MENUIMP-002")]
    public async Task ItIsThereAsLongAsTheMixsImporterIsMarked(string mix, string name)
    {
        await OpenWithAsync(null, address: mix.Length == 0 ? Connected : $"/Titles?mix={mix}&connects");
        await Menu.ClickAsync();
        await Expect(Import).ToBeVisibleAsync();

        await TypeAsync("gargoyle");
        await Expect(Import).ToBeHiddenAsync();
        await TypeAsync(name == "XX" ? "upload xx" : "import scores");
        await Expect(Import).ToBeVisibleAsync();
        if (await Rows.CountAsync() > 1)
        {
            await Rows.Nth(1).HoverAsync();
            await Expect(Rows.Nth(1)).ToHaveAttributeAsync("aria-selected", "true");
            await Expect(Import).ToBeVisibleAsync();
            await Page.Keyboard.PressAsync("ArrowUp");
            await Expect(Import).ToBeVisibleAsync();
            await Page.Keyboard.PressAsync("ArrowDown");
            await Expect(Import).ToBeHiddenAsync();
        }

        await Page.Keyboard.PressAsync("Escape");
        await Expect(Import).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "MENUIMP-013")]
    [Trait("Verifies", "PAGE-003")]
    public async Task UntilThePageIsConnectedItIsOffAndTheSearchIsNot(Engine engine)
    {
        var connected = new TaskCompletionSource();
        await OpenWithAsync(ImportStartOutcome.Started, engine, before: page => page.RouteAsync("**/_blazor/negotiate**", async route =>
        {
            await connected.Task;
            await route.ContinueAsync();
        }));

        await Menu.ClickAsync();
        await Expect(Button).ToBeDisabledAsync();
        Assert.False(await Offline.IsVisibleAsync());
        await Expect(Offline).ToBeVisibleAsync();
        await TypeAsync("gargoyle");
        await Expect(Rows.First).ToContainTextAsync("Gargoyle");
        await Page.Keyboard.PressAsync("Escape");
        connected.SetResult();

        await Expect(Tag).ToBeVisibleAsync();
        await Expect(Button).ToBeEnabledAsync();
        await Expect(Offline).ToBeHiddenAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "MENUIMP-013")]
    [Trait("Verifies", "PAGE-003")]
    public async Task WhileTheLineIsLostItIsOffAndThePanelWorks(Engine engine)
    {
        await OpenWithAsync(ImportStartOutcome.Started, engine);
        await Menu.ClickAsync();
        await Expect(Button).ToBeEnabledAsync();
        await TypeAsync("gargoyle");
        await Expect(Marked).ToContainTextAsync("Gargoyle");

        _line.Cut();
        await Expect(Import).ToHaveAttributeAsync("data-offline", "");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Button).ToBeDisabledAsync();
        await Expect(Tag).ToBeDisabledAsync();
        await Expect(Offline).ToBeVisibleAsync();
        await TypeAsync("pumb");
        await Expect(Marked).ToContainTextAsync("PUMBILITY");
        await Page.Keyboard.PressAsync("Escape");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync();
        await Menu.ClickAsync();
        await ExpectOpenAsync();

        _line.Restore();
        await Expect(Button).ToBeEnabledAsync();
        await Expect(Offline).ToBeHiddenAsync();
        await Button.ClickAsync();
        await Expect(Import.GetByRole(AriaRole.Status)).ToContainTextAsync("Starting import…");
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-013")]
    public async Task APageNobodyOpensThePanelOnReadsNothing()
    {
        await OpenWithAsync(ImportStartOutcome.Started);
        await Expect(Page.Locator("[data-panel=import-now]")).ToBeAttachedAsync();
        await Page.WaitForTimeoutAsync(500);
        Assert.Equal(0, await Page.EvaluateAsync<int>("reads"));

        await Menu.ClickAsync();
        await Expect(Tag).ToBeVisibleAsync();
        Assert.Equal(1, await Page.EvaluateAsync<int>("reads"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "MENUIMP-005")]
    [Trait("Verifies", "NAV-025")]
    public async Task TheKeysStayThePanelsWhileTheImportIsPressed(Engine engine)
    {
        await OpenWithAsync(ImportStartOutcome.CoolingDown, engine);
        await Page.Keyboard.PressAsync("Control+K");
        await Expect(Tag).ToBeVisibleAsync();

        await Tag.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Import.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Forget everywhere" })).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("/");
        await Expect(Box).ToBeFocusedAsync();
        await Button.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Import.GetByRole(AriaRole.Alert)).ToHaveTextAsync("You can import again in 4 min.");
        await Expect(Box).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(Marked).ToHaveCountAsync(1);
        await Tag.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Import.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Forget here" }).ClickAsync();
        await Expect(Tag).ToHaveCountAsync(0);
        Assert.Null(await Page.EvaluateAsync<string?>("localStorage.getItem('piu.importCredential.v1')"));

        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync();
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-001")]
    public async Task TurningATabletBringsItAlongAsItStood()
    {
        await OpenWithAsync(ImportStartOutcome.CoolingDown, width: 900);
        await Menu.TapAsync();
        await Tag.TapAsync();
        await Expect(Import).ToContainTextAsync("Forget everywhere");

        await Page.SetViewportSizeAsync(1200, 800);

        var desktop = Page.Locator("[data-panel=panel] [data-panel=import]");
        await Expect(desktop).ToContainTextAsync("Forget everywhere");
        await Expect(desktop.GetByText("Import Scores", new LocatorGetByTextOptions { Exact = true }).Locator("visible=true")).ToHaveCountAsync(1);
    }

    [Theory]
    [InlineData("en-US", Phone)]
    [InlineData("ja-JP", Phone)]
    [InlineData("ko-KR", Phone)]
    [InlineData("pt-BR", Phone)]
    [InlineData("fr-FR", Phone)]
    [InlineData("fr-FR", 320)]
    [InlineData("ja-JP", 980)]
    [InlineData("ko-KR", Desktop)]
    [InlineData("pt-BR", Desktop)]
    [InlineData("fr-FR", Desktop)]
    [Trait("Verifies", "MENUIMP-002")]
    [Trait("Verifies", "MENUIMP-010")]
    public async Task NothingIsCutOffInAnyLanguage(string language, int width)
    {
        await OpenWithAsync(null, width: width);
        foreach (var mix in new[] { "xx", "rise" })
        {
            await Page.GotoAsync(Address(mix));
            await OpenThePanelAsync();
            await Expect(Import).ToBeVisibleAsync();
            await ExpectNothingCutOffAsync();
        }

        foreach (var saved in new[] { ImportStartOutcome.CoolingDown, ImportStartOutcome.CredentialUnlockFailed, ImportStartOutcome.InvalidCredentials })
        {
            await Page.EvaluateAsync($$"""localStorage.setItem('piu.importCredential.v1', '{"KeyId":"11111111-2222-3333-4444-555555555555","Ciphertext":"{{saved}}","Generation":0}')""");
            await Page.GotoAsync(Address("phoenix-2"));
            await OpenThePanelAsync();
            await Import.Locator(".sh-who").ClickAsync();
            await Expect(Import.Locator(".sh-forgets")).ToBeVisibleAsync();
            await ExpectNothingCutOffAsync();
            await Import.Locator(".piu-btn[data-kind=primary]").ClickAsync();
            await Expect(Import.Locator(saved == ImportStartOutcome.CredentialUnlockFailed ? ".sh-note" : ".sh-wrong").First).ToBeVisibleAsync();
            await ExpectNothingCutOffAsync();
        }

        string Address(string mix) => $"/Titles?mix={mix}&language={language}&connects";
    }
}
