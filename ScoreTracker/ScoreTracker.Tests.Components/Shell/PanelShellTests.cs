using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Bunit;
using Moq;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components.Shell;

public sealed class PanelShellTests : PanelTestBase
{
    private async Task<IRenderedComponent<PanelShell>> RenderAsync(MixEnum mix = MixEnum.Phoenix2, bool isSignedIn = true, string address = "/About")
    {
        GivenCommunities(("Example Crew", 12), ("Chile", 140));
        var model = await BuildAsync(mix, isSignedIn, address, tournaments: Tournament("Friday Bracket"));
        return RenderComponent<PanelShell>(p => p.Add(shell => shell.Model, model));
    }

    private static string Words(IElement element)
    {
        return string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static IElement EmptyRow(IRenderedComponent<PanelShell> shell, string kind)
    {
        return ((IHtmlTemplateElement)shell.Find($"template[data-empty='{kind}']")).Content.FirstElementChild!;
    }

    private static string[] KindsOfBalls(IRenderedComponent<PanelShell> shell)
    {
        return shell.FindAll("template[data-any-level]").Select(ball => ball.GetAttribute("data-empty")!["ball-".Length..]).ToArray();
    }

    [Theory]
    [Trait("Verifies", "HMLIST-010")]
    [Trait("Verifies", "HMLIST-011")]
    [InlineData(true, null, 1)]
    [InlineData(false, null, 1)]
    [InlineData(true, "True", 0)]
    public async Task TheSearchKnowsWhyABallGlowsUnlessThePlayerSwitchedItOff(bool isSignedIn, string? hides, int reasons)
    {
        UiSettings.Setup(settings => settings.GetSetting(DifficultyGlow.SettingKey, It.IsAny<CancellationToken>())).ReturnsAsync(hides);

        var shell = await RenderAsync(isSignedIn: isSignedIn);

        Assert.Equal(reasons, shell.FindAll("template[data-glows][data-rare][data-held]").Count);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, true, "Home /", "Tiers /TierLists", "Weekly /WeeklyCharts", "PUMBILITY /Pumbility")]
    [InlineData(MixEnum.Phoenix2, true, "Home /", "Tiers /TierLists", "Weekly /WeeklyCharts", "PUMBILITY /Pumbility")]
    [InlineData(MixEnum.Rise, true, "Home /", "Tiers /TierLists", "Weekly /WeeklyCharts", "PUMBILITY /Pumbility")]
    [InlineData(MixEnum.RiseArcade, true, "Home /", "Tiers /TierLists", "Weekly /WeeklyCharts", "PUMBILITY /Pumbility")]
    [InlineData(MixEnum.XX, true, "Home /", "Tiers /TierLists", "Charts /Charts")]
    [InlineData(MixEnum.Prime2, true, "Home /", "Tiers /TierLists", "Charts /Charts")]
    [InlineData(MixEnum.Phoenix, false, "Tiers /TierLists", "Weekly /WeeklyCharts", "Charts /Charts", "Sign in /Login")]
    [InlineData(MixEnum.Phoenix2, false, "Tiers /TierLists", "Weekly /WeeklyCharts", "Charts /Charts", "Sign in /Login")]
    [InlineData(MixEnum.Rise, false, "Tiers /TierLists", "Weekly /WeeklyCharts", "Charts /Charts", "Sign in /Login")]
    [InlineData(MixEnum.RiseArcade, false, "Tiers /TierLists", "Weekly /WeeklyCharts", "Charts /Charts", "Sign in /Login")]
    [InlineData(MixEnum.XX, false, "Tiers /TierLists", "Charts /Charts", "Sign in /Login")]
    [InlineData(MixEnum.Prime2, false, "Tiers /TierLists", "Charts /Charts", "Sign in /Login")]
    [Trait("Verifies", "NAV-028")]
    [Trait("Verifies", "NAV-004")]
    public async Task TheSlotsAreYoursAndTheMixsAndMenuIsLast(MixEnum mix, bool isSignedIn, params string[] slots)
    {
        var shell = await RenderAsync(mix, isSignedIn);
        var all = shell.Find("[data-panel=slots]").Children;

        Assert.Equal(slots, all.SkipLast(1).Select(slot => $"{Words(slot)} {slot.GetAttribute("href")}"));
        Assert.Equal(("Menu", "BUTTON", shell.Find("[data-panel=sheet]").Id), (Words(all.Last()), all.Last().TagName, all.Last().GetAttribute("popovertarget")));
        Assert.All(all, slot => Assert.NotEmpty(slot.QuerySelector("svg")!.Children));
    }

    [Theory]
    [InlineData("/", "Home")]
    [InlineData("/weeklycharts", "Weekly")]
    [InlineData("/WeeklyCharts/", "Weekly")]
    [InlineData("/TierLists/Double/22", "Tiers")]
    [InlineData("/Pumbility/Breakdown", "PUMBILITY")]
    [InlineData("/PumbilityCalculator", null)]
    [InlineData("/Titles", null)]
    [Trait("Verifies", "NAV-012")]
    public async Task ThePagesOwnSlotIsMarkedAndTheOnesUnderIt(string address, string? marked)
    {
        var slots = (await RenderAsync(address: address)).FindAll("[data-panel=slot][aria-current=page]");

        Assert.Equal(marked == null ? Array.Empty<string>() : new[] { marked }, slots.Select(Words));
    }

    [Fact]
    [Trait("Verifies", "NAV-029")]
    [Trait("Verifies", "NAV-023")]
    public async Task TheSheetIsTheSearchThenEveryPageOfTheMenuInItsOwnOrder()
    {
        var shell = await RenderAsync();
        var sheet = shell.Find("[data-panel=sheet]");

        Assert.Equal(new[] { "Back", "box" }, sheet.FirstElementChild!.Children.Select(c => c.GetAttribute("aria-label") ?? c.GetAttribute("data-panel")));
        Assert.Equal(new[] { "import", "answers", "pages" }, sheet.QuerySelector("[data-panel=scroll]")!.Children.Select(c => c.GetAttribute("data-panel")));
        Assert.Equal(new[] { "My Progress", "Songs & Charts", "Compete", "Leaderboards", "Calculators", "Community" },
            sheet.QuerySelectorAll("[data-panel=pages] h3").Select(Words));
        Assert.Equal(new[] { "Weekly Charts", "Communities", "Chile", "Example Crew", "March of Murlocs", "Rivals", "Friday Bracket" },
            sheet.QuerySelectorAll("[data-panel=pages] > section:nth-child(3) a").Select(Words));
        Assert.Equal(new[] { "community-tools", "discord", "about" },
            sheet.QuerySelectorAll("[data-panel=pages] > section:last-child a").Select(a => a.GetAttribute("data-entry")));

        string[] Pages(string panel) => shell.FindAll($"[data-panel={panel}] [data-entry]").Select(a => $"{Words(a)} {a.GetAttribute("href")}").Order().ToArray();
        Assert.Equal(Pages("panel"), Pages("sheet"));
        Assert.All(sheet.QuerySelectorAll("[data-entry]"), a => Assert.Equal("svg", a.FirstElementChild!.LocalName));
        Assert.Empty(shell.FindAll("[data-panel=panel] [data-entry] > svg:first-child"));
    }

    [Fact]
    [Trait("Verifies", "NAV-029")]
    [Trait("Verifies", "NAV-023")]
    public async Task AVisitorsSheetSaysWhatSigningInIsFor()
    {
        var sheet = (await RenderAsync(isSignedIn: false)).Find("[data-panel=sheet]");

        var signIn = sheet.QuerySelector("[data-entry=login]")!;
        Assert.Equal(("Sign inFor PUMBILITY, sessions and imports", "/Login"), (Words(signIn), signIn.GetAttribute("href")));
        Assert.Null(signIn.QuerySelector("svg"));
    }

    [Fact]
    [Trait("Verifies", "NAV-001")]
    [Trait("Verifies", "SEARCH-013")]
    public async Task TheShellHasOneOfEachId()
    {
        var shell = await RenderAsync();

        var ids = shell.FindAll("[id]").Select(element => element.Id).ToArray();
        Assert.Equal(ids.Distinct(), ids);
        Assert.All(shell.FindAll("input"), box => Assert.Contains(box.GetAttribute("aria-controls"), ids));
        Assert.Equal(2, shell.FindAll("input").Count);
        Assert.Equal(shell.FindAll("template").Select(row => row.GetAttribute("data-empty")).Distinct().Count(), shell.FindAll("template").Count);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [Trait("Verifies", "MENUIMP-001")]
    [Trait("Verifies", "MENUIMP-013")]
    [Trait("Verifies", "PAGE-003")]
    public async Task ThePageItselfDrawsTheImportSwitchedOffInBothPanels(MixEnum mix)
    {
        var shell = await RenderAsync(mix);

        Assert.Equal(new[] { "answers", "import" }, shell.Find(".sh-left").Children.Select(c => c.GetAttribute("data-panel")));
        var places = shell.FindAll("[data-panel=import]");
        Assert.Equal(new[] { "import-scores", "import-scores" }, places.Select(place => place.GetAttribute("data-importer")));
        Assert.All(places, place =>
        {
            Assert.Equal("Import Scores Importing needs a connection.", Words(place));
            Assert.True(place.QuerySelector("button")!.HasAttribute("disabled"));
        });
        Assert.Single(shell.FindComponents<PanelImportLive>());
        Assert.Empty(shell.FindAll("[data-panel=import] input"));
    }

    [Theory]
    [InlineData(MixEnum.Rise, "PIU Scores Watcher records your RISE plays as you play. How it works", "import-scores", "/UploadPhoenixScores")]
    [InlineData(MixEnum.RiseArcade, "PIU Scores Watcher records your RISE plays as you play. How it works", "import-scores", "/UploadPhoenixScores")]
    [InlineData(MixEnum.XX, "XX scores import from a spreadsheet. Upload file", "upload-xx-scores", "/UploadXXScores")]
    [InlineData(MixEnum.Prime2, "Prime 2 scores import from a spreadsheet. Upload file", "upload-xx-scores", "/UploadXXScores")]
    [Trait("Verifies", "MENUIMP-002")]
    [Trait("Verifies", "XXUP-001")]
    public async Task AMixWithoutALoginSaysWhatItDoesInsteadAndNeedsNoConnection(MixEnum mix, string words, string importer, string address)
    {
        var shell = await RenderAsync(mix);

        Assert.All(shell.FindAll("[data-panel=import]"), place =>
        {
            Assert.Equal((words, importer), (Words(place), place.GetAttribute("data-importer")));
            Assert.Equal(address, Assert.Single(place.QuerySelectorAll("a, button")).GetAttribute("href"));
        });
        Assert.Equal(2, shell.FindAll("[data-panel=import]").Count);
        Assert.Empty(shell.FindComponents<PanelImportLive>());
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.XX)]
    [Trait("Verifies", "MENUIMP-001")]
    public async Task AVisitorHasNoImport(MixEnum mix)
    {
        var shell = await RenderAsync(mix, isSignedIn: false);

        Assert.Empty(shell.FindAll("[data-panel^=import]:not([data-panel=importing])"));
        Assert.Empty(shell.FindComponents<PanelImportLive>());
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "s d hd sp dp coop folder-s folder-d folder-c")]
    [InlineData(MixEnum.Rise, "s d hd sp dp coop folder-s folder-d folder-c")]
    [InlineData(MixEnum.RiseArcade, "s d hd sp dp coop folder-s folder-d folder-c")]
    [InlineData(MixEnum.Phoenix, "s d sp dp coop folder-s folder-d folder-c")]
    [InlineData(MixEnum.XX, "s d sp dp coop folder-s folder-d folder-c")]
    [Trait("Verifies", "SEARCH-018")]
    [Trait("Verifies", "SEARCH-019")]
    public async Task EveryBallTheScriptFillsIsTheMixsOwnAndSaysItsLevelInEveryWord(MixEnum mix, string kinds)
    {
        var shell = await RenderAsync(mix);

        Assert.Equal(kinds.Split(' ').Order(), KindsOfBalls(shell).Order());
        Assert.All(KindsOfBalls(shell), kind =>
        {
            var anyLevel = shell.Find($"template[data-empty='ball-{kind}']").GetAttribute("data-any-level")!;
            var ball = EmptyRow(shell, $"ball-{kind}");
            var (picture, words) = (ball.QuerySelector("a > img.piu-bubble")!, ball.QuerySelector("a > img.piu-bubble + [data-instead]")!);
            Assert.Equal(2, ball.Children.Length);
            Assert.All(new[] { picture.GetAttribute("src"), picture.GetAttribute("alt"), words.GetAttribute("aria-label"), words.QuerySelector("b")!.TextContent },
                text => Assert.Contains(anyLevel, text));
            Assert.Equal(picture.GetAttribute("alt"), words.GetAttribute("aria-label"));
        });
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "hd", "Half-Double 9999", "/difficulty/Phoenix2/hdb9999.png")]
    [InlineData(MixEnum.Phoenix2, "folder-d", "Double 9999", "/difficulty/Phoenix2/d9999.png")]
    [InlineData(MixEnum.Rise, "folder-d", "Half-Double 9999", "/difficulty/Phoenix2/hdb9999.png")]
    [InlineData(MixEnum.Phoenix, "s", "Single 9999", "/difficulty/Phoenix/s9999.png")]
    [InlineData(MixEnum.XX, "d", "Double 9999", "/difficulty/d9999.png")]
    [InlineData(MixEnum.XX, "coop", "Co-op, 9999 players", "/difficulty/coop9999.png")]
    [Trait("Verifies", "SEARCH-018")]
    [Trait("Verifies", "SEARCH-019")]
    public async Task ABallIsReadAloudAndHasThePictureOfItsMix(MixEnum mix, string kind, string aloud, string picture)
    {
        var ball = EmptyRow(await RenderAsync(mix), $"ball-{kind}").QuerySelector("img")!;

        Assert.Equal(aloud, ball.GetAttribute("alt"));
        Assert.EndsWith(picture, ball.GetAttribute("src"));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-019")]
    [Trait("Verifies", "SEARCH-022")]
    public async Task TheJacketTheFaceAndTheNameTheScriptFillsStandWhereItLooksForThem()
    {
        var shell = await RenderAsync();
        var jacket = EmptyRow(shell, "song").QuerySelector("[data-part=jacket]")!;
        var person = EmptyRow(shell, "person");
        var (face, player) = (person.QuerySelector("[data-part=face]")!, person.QuerySelector("[data-part=link] > [data-part=player]")!);

        Assert.Equal(("IMG", "eager"), (jacket.TagName, jacket.GetAttribute("loading")));
        Assert.True(jacket.NextElementSibling!.HasAttribute("data-first"));
        Assert.True(face.HasAttribute("data-letter"));
        Assert.Equal("IMG", face.FirstElementChild!.TagName);
        Assert.Equal(new[] { "flag", "name", "piu-hide" }, player.Children.Select(part => part.ClassName));
        Assert.Equal(("SPAN", ", {0}"), (player.TagName, player.LastElementChild!.TextContent));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task WhatIsTypedAndFoundAndYourOwnCommunitiesAreMaskedFromTheAnalyticsOnAPhoneToo()
    {
        var shell = await RenderAsync(address: "/Community/Leaderboard?CommunityName=Chile");
        var sheet = shell.Find("[data-panel=sheet]");

        Assert.Equal("true", sheet.QuerySelector("input")!.GetAttribute("data-clarity-mask"));
        Assert.Equal("true", sheet.QuerySelector("[data-panel=answers]")!.GetAttribute("data-clarity-mask"));
        var naming = shell.FindAll("*").Where(element => element.Closest("[data-panel=mixes]") == null)
            .Where(element => element.ChildNodes.OfType<IText>().Any(text => text.Data.Contains("Chile")) ||
                              element.Attributes.Any(attribute => attribute.Value.Contains("Chile"))).ToArray();
        Assert.Contains(naming, element => sheet.Contains(element));
        Assert.All(naming, element => Assert.NotNull(element.Closest("[data-clarity-mask=true]")));
    }
}
