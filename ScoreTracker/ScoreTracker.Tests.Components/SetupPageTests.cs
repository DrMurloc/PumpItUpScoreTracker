using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Services.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class SetupPageTests : ComponentTestBase
{
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IUiSettingsAccessor> _uiSettings = new();
    private readonly Mock<IUserRepository> _users = new();

    public SetupPageTests()
    {
        CurrentUser.Setup(c => c.IsLoggedIn).Returns(true);
        CurrentUser.Setup(c => c.User).Returns(new User(UserId, Name.From("Jordan Alvarez"), false, null,
            new Uri("https://example.invalid/a.png"), null));

        _users.Setup(u => u.GetCountries(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CountryRecord(Name.From("Chile"), new Uri("https://example.invalid/cl.png")),
                new CountryRecord(Name.From("Peru"), new Uri("https://example.invalid/pe.png")),
                new CountryRecord(Places.UnitedStates, new Uri("https://example.invalid/us.png"))
            });

        Services.AddSingleton(_mediator.Object);
        Services.AddSingleton(_uiSettings.Object);
        Services.AddSingleton(_users.Object);
    }

    private IRenderedComponent<Setup> Render() => RenderComponent<Setup>();

    private IRenderedComponent<Setup> RenderCarryingGameTag(string tag,
        params User[] tagIsAlsoCarriedBy)
    {
        CurrentUser.Setup(c => c.User).Returns(new User(UserId, Name.From("Jordan Alvarez"), false,
            Name.From(tag), new Uri("https://example.invalid/a.png"), null));
        _mediator.Setup(m => m.Send(It.IsAny<GetUsersByGameTagQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(tagIsAlsoCarriedBy);
        return Render();
    }

    private static User AccountNamed(string name) =>
        new(Guid.NewGuid(), Name.From(name), true, Name.From(name),
            new Uri("https://example.invalid/b.png"), null);

    private IRenderedComponent<Setup> RenderArrivingFrom(string from)
    {
        Services.GetRequiredService<FakeNavigationManager>()
            .NavigateTo($"/Setup?from={Uri.EscapeDataString(from)}");
        return RenderComponent<Setup>();
    }

    private int NavigationCount => Services.GetRequiredService<FakeNavigationManager>().History.Count;

    private bool NavigatedTo(string fragment) =>
        Services.GetRequiredService<FakeNavigationManager>().History
            .Any(h => h.Uri.Contains(fragment, StringComparison.Ordinal));

    private string Navigations =>
        string.Join(" | ", Services.GetRequiredService<FakeNavigationManager>().History.Select(h => h.Uri));

    private string QueryValueOf(string path, string key)
    {
        var uri = Services.GetRequiredService<FakeNavigationManager>().History
            .Select(h => h.Uri).Single(u => u.Contains(path + "?", StringComparison.Ordinal));
        var pair = uri[(uri.IndexOf('?') + 1)..].Split('&')
            .Single(p => p.StartsWith(key + "=", StringComparison.Ordinal));
        return Uri.UnescapeDataString(pair[(key.Length + 1)..]);
    }

    private IRenderedComponent<Setup> RenderReturningTo(string returnUrl, string from = "Discord")
    {
        Services.GetRequiredService<FakeNavigationManager>()
            .NavigateTo($"/Setup?from={from}&returnUrl={Uri.EscapeDataString(returnUrl)}");
        return RenderComponent<Setup>();
    }

    [Fact]
    [Trait("Verifies", "SETUP-003")]
    public void PrefillsTheUsernameFromTheAccount()
    {
        var page = Render();

        Assert.Equal("Jordan Alvarez", page.Find("#setup-username").GetAttribute("value"));
    }

    [Theory]
    [InlineData("Google", "filled in from Google")]
    [InlineData("Discord", "filled in from Discord")]
    [InlineData("PiuGame", "filled in from PIUGAME")]
    [Trait("Verifies", "SETUP-003")]
    public void NamesTheProviderThatFilledTheUsernameIn(string from, string expected)
    {
        var page = RenderArrivingFrom(from);

        Assert.Contains(expected, page.Markup);
    }

    [Theory]
    [InlineData("Myspace")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("")]
    [Trait("Verifies", "SETUP-003")]
    public void ShowsNoProviderChipForAnythingUnrecognised(string from)
    {
        var page = RenderArrivingFrom(from);

        Assert.DoesNotContain("filled in from", page.Markup);
        Assert.DoesNotContain("Myspace", page.Markup);
        Assert.DoesNotContain("<script>alert", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "SETUP-006")]
    public void PreselectsPhoenix2ForAnAccountThatHasNeverChosenAMix()
    {
        var page = Render();

        var pressed = page.FindAll("button.setup-gbtn")
            .Single(b => b.GetAttribute("aria-pressed") == "true");
        Assert.Equal("Phoenix 2", pressed.TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "SETUP-006")]
    public void KeepsAMixTheAccountAlreadyChose()
    {
        _uiSettings.Setup(u => u.GetSetting(IUiSettingsAccessor.MixSettingKey, It.IsAny<CancellationToken>(), null))
            .ReturnsAsync(MixEnum.XX.ToString());

        var pressed = Render().FindAll("button.setup-gbtn")
            .Single(b => b.GetAttribute("aria-pressed") == "true");
        Assert.Equal("XX", pressed.TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "SETUP-007")]
    public void StartsPrivate()
    {
        var page = Render();

        Assert.Equal("false", page.Find("button.setup-switch").GetAttribute("aria-checked"));
    }

    [Fact]
    [Trait("Verifies", "SETUP-004")]
    public async Task SavesTheUsernameOnChange()
    {
        var page = Render();

        await page.Find("#setup-username").ChangeAsync(new() { Value = "  MURLOCSLAYER  " });

        _mediator.Verify(m => m.Send(
            It.Is<UpdateUserCommand>(c => c.newName == Name.From("MURLOCSLAYER")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [Trait("Verifies", "SETUP-004")]
    public async Task RefusesAnEmptyUsernameAndRestoresTheLastGoodOne(string entered)
    {
        var page = Render();

        await page.Find("#setup-username").ChangeAsync(new() { Value = entered });

        _mediator.Verify(m => m.Send(It.IsAny<UpdateUserCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.Equal("Jordan Alvarez", page.Find("#setup-username").GetAttribute("value"));
    }

    [Fact]
    [Trait("Verifies", "SETUP-002")]
    [Trait("Verifies", "SETUP-005")]
    public async Task SavesTheCountryOnChange()
    {
        var page = Render();

        await page.Find("#setup-country").ChangeAsync(new() { Value = "Peru" });

        _mediator.Verify(m => m.Send(
            It.Is<UpdateUserCommand>(c => c.newCountry == Name.From("Peru")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SETUP-005")]
    public async Task ClearingTheCountrySendsNull()
    {
        CurrentUser.Setup(c => c.User).Returns(new User(UserId, Name.From("Jordan Alvarez"), false, null,
            new Uri("https://example.invalid/a.png"), Name.From("Chile")));
        var page = Render();

        await page.Find("#setup-country").ChangeAsync(new() { Value = "" });

        _mediator.Verify(m => m.Send(
            It.Is<UpdateUserCommand>(c => c.newCountry == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private void IPlayIn(string? country, string? state)
    {
        CurrentUser.Setup(c => c.User).Returns(new User(UserId, Name.From("Jordan Alvarez"), false, null,
            new Uri("https://example.invalid/a.png"), country, State: state == null ? null : UsState.From(state)));
    }

    private UpdateUserCommand LastSave =>
        _mediator.Invocations.Select(call => call.Arguments[0]).OfType<UpdateUserCommand>().Last();

    private bool Says(string words) =>
        Services.GetRequiredService<ISnackbar>().ShownSnackbars.Any(snackbar => snackbar.Message == words);

    [Fact]
    [Trait("Verifies", "SETUP-011")]
    public async Task TheStateIsAskedRightUnderTheUnitedStatesAndSavedAtOnce()
    {
        Toggles.Set(FeatureToggle.CommunityMap, FeatureState.Live);
        var page = Render();
        Assert.Empty(page.FindAll("#setup-state"));

        await page.Find("#setup-country").ChangeAsync(new() { Value = Places.UnitedStates });

        Assert.Equal(new[] { "setup-username", "setup-language", "setup-country", "setup-state" },
            page.FindAll("label.setup-label").Select(label => label.GetAttribute("for")));
        Assert.Equal("State — optional", Regex.Replace(page.Find("label[for=setup-state]").TextContent.Trim(), @"\s+", " ",
            RegexOptions.None, TimeSpan.FromSeconds(1)));
        Assert.Equal(Places.States.Select(state => state.Name).Prepend("Not set"),
            page.FindAll("#setup-state option").Select(option => option.TextContent));

        await page.Find("#setup-state").ChangeAsync(new() { Value = "OR" });

        Assert.Equal(new UpdateUserCommand("Jordan Alvarez", false, Places.UnitedStates, new StatePick(UsState.From("OR"))),
            LastSave);
        Assert.True(Says("State saved"));

        await page.Find("#setup-state").ChangeAsync(new() { Value = "" });

        Assert.Equal(new UpdateUserCommand("Jordan Alvarez", false, Places.UnitedStates, new StatePick(null)), LastSave);
        Assert.True(Says("State cleared"));
    }

    [Theory]
    [InlineData("Peru")]
    [InlineData("")]
    [Trait("Verifies", "SETUP-011")]
    public async Task AnotherCountryOnSetupTakesTheStateAlong(string country)
    {
        Toggles.Set(FeatureToggle.CommunityMap, FeatureState.Live);
        IPlayIn(Places.UnitedStates, "OR");
        var page = Render();
        Assert.Equal("OR", page.Find("#setup-state").GetAttribute("value"));

        await page.Find("#setup-country").ChangeAsync(new() { Value = country });
        Assert.Empty(page.FindAll("#setup-state"));

        await page.Find("#setup-country").ChangeAsync(new() { Value = Places.UnitedStates });
        Assert.Equal("", page.Find("#setup-state").GetAttribute("value"));
    }

    [Theory]
    [InlineData(FeatureState.Live)]
    [InlineData(FeatureState.Dark)]
    [Trait("Verifies", "SETUP-011")]
    public async Task SavingTheNameOrPublicOnSetupLeavesTheStateAlone(FeatureState map)
    {
        Toggles.Set(FeatureToggle.CommunityMap, map);
        IPlayIn(Places.UnitedStates, null);
        var page = Render();

        await page.Find("#setup-username").ChangeAsync(new() { Value = "MURLOCSLAYER" });
        await page.Find("button.setup-switch").ClickAsync(new());

        Assert.Equal(new UpdateUserCommand("MURLOCSLAYER", true, Places.UnitedStates), LastSave);
        Assert.All(_mediator.Invocations.Select(call => call.Arguments[0]).OfType<UpdateUserCommand>(),
            save => Assert.Null(save.newState));
    }

    [Theory]
    [InlineData(FeatureState.Live, "Peru")]
    [InlineData(FeatureState.Dark, "Chile")]
    [Trait("Verifies", "SETUP-002")]
    public async Task ASaveOfTheNameOrOfPublicLeavesTheCountryAsItIsStored(FeatureState map, string saved)
    {
        Toggles.Set(FeatureToggle.CommunityMap, map);
        IPlayIn("Chile", null);
        _mediator.Setup(m => m.Send(new GetUserByIdQuery(UserId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CurrentUser.Object.User with { Country = "Peru" });
        var page = Render();

        await page.Find("#setup-username").ChangeAsync(new() { Value = "MURLOCSLAYER" });
        Assert.Equal(new UpdateUserCommand("MURLOCSLAYER", false, saved), LastSave);

        await page.Find("button.setup-switch").ClickAsync(new());
        Assert.Equal(new UpdateUserCommand("MURLOCSLAYER", true, saved), LastSave);
        Assert.Equal(saved, page.Find("#setup-country").GetAttribute("value"));
    }

    [Fact]
    public void WhileTheMapIsHiddenSetupIsAsItIsWithoutAState()
    {
        IPlayIn(Places.UnitedStates, "OR");
        var with = Render();
        IPlayIn(Places.UnitedStates, null);

        with.MarkupMatches(Render());
        Assert.DoesNotContain("setup-state", with.Markup);
    }

    [Fact]
    [Trait("Verifies", "SETUP-002")]
    [Trait("Verifies", "SETUP-007")]
    public async Task TogglingPublicSavesImmediately()
    {
        var page = Render();

        await page.Find("button.setup-switch").ClickAsync(new());

        _mediator.Verify(m => m.Send(
            It.Is<UpdateUserCommand>(c => c.newIsPublic),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("true", page.Find("button.setup-switch").GetAttribute("aria-checked"));
    }

    [Fact]
    [Trait("Verifies", "SETUP-006")]
    public async Task PickingAMixPersistsItAndRepaintsTheTokensWithoutNavigating()
    {
        var page = Render();
        var before = NavigationCount;

        await page.FindAll("button.setup-gbtn")
            .Single(b => b.TextContent.Trim() == "XX")
            .ClickAsync(new());

        _uiSettings.Verify(u => u.SetSelectedMix(MixEnum.XX, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Contains("--mix-primary: #FF2FA0", page.Markup);
        Assert.DoesNotContain("--mix-primary: #4FE33F", page.Markup);
        Assert.Equal(before, NavigationCount);
    }

    [Fact]
    [Trait("Verifies", "SETUP-006")]
    public async Task AMixPickedWhileThePageStillLoadsStaysPicked()
    {
        var saved = new TaskCompletionSource<string?>();
        _uiSettings.Setup(u => u.GetSetting(IUiSettingsAccessor.MixSettingKey, It.IsAny<CancellationToken>(), null))
            .Returns(saved.Task);
        var page = Render();

        await page.FindAll("button.setup-gbtn")
            .Single(b => b.TextContent.Trim() == "Phoenix")
            .ClickAsync(new());
        await page.InvokeAsync(() => saved.SetResult(null));

        page.WaitForAssertion(() => _users.Verify(u => u.GetCountries(It.IsAny<CancellationToken>()), Times.Once));
        Assert.Equal("Phoenix",
            page.Find("button.setup-gbtn[aria-pressed='true']").TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "SETUP-008")]
    public void AGameTagAnotherAccountCarriesOffersTheMerge()
    {
        var other = AccountNamed("Cassandra Vex");

        var page = RenderCarryingGameTag("ERRLENA", other);

        var href = page.Find(".setup-merge-link").GetAttribute("href")!;
        Assert.Contains($"with={other.Id}", href);
        Assert.Contains("returnUrl=%2FSetup", href);
    }

    [Fact]
    [Trait("Verifies", "SETUP-008")]
    public void TheInvitationNeverNamesTheMatchedAccount()
    {
        var page = RenderCarryingGameTag("ERRLENA", AccountNamed("Cassandra Vex"));

        Assert.Contains("ERRLENA", page.Markup);
        Assert.DoesNotContain("Cassandra Vex", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "SETUP-008")]
    public void TheWayBackFromTheWizardKeepsTheProvider()
    {
        Services.GetRequiredService<FakeNavigationManager>().NavigateTo("/Setup?from=PiuGame");
        var page = RenderCarryingGameTag("ERRLENA", AccountNamed("Cassandra Vex"));

        var href = page.Find(".setup-merge-link").GetAttribute("href")!;
        Assert.Contains("returnUrl=%2FSetup%3Ffrom%3DPiuGame", href);
    }

    [Fact]
    [Trait("Verifies", "SETUP-008")]
    public void AFailingLookupCostsTheInvitationAndNothingElse()
    {
        CurrentUser.Setup(c => c.User).Returns(new User(UserId, Name.From("Jordan Alvarez"), false,
            Name.From("ERRLENA"), new Uri("https://example.invalid/a.png"), null));
        _mediator.Setup(m => m.Send(It.IsAny<GetUsersByGameTagQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidNameException("A name cannot be empty."));

        var page = Render();

        Assert.Empty(page.FindAll(".setup-merge"));
        Assert.NotNull(page.Find("button.setup-continue"));
    }

    [Fact]
    [Trait("Verifies", "SETUP-008")]
    public void TheSameTagOffersTheSameAccountEveryRender()
    {
        var accounts = new[]
        {
            AccountNamed("Cassandra Vex"), AccountNamed("Bo Ryu"), AccountNamed("Ada Quill")
        };
        var first = RenderCarryingGameTag("ERRLENA", accounts)
            .Find(".setup-merge-link").GetAttribute("href");

        var second = RenderCarryingGameTag("ERRLENA", accounts.Reverse().ToArray())
            .Find(".setup-merge-link").GetAttribute("href");

        Assert.Equal(first, second);
    }

    [Fact]
    [Trait("Verifies", "SETUP-008")]
    public void AGameTagNobodyElseCarriesAsksNothing()
    {
        var page = RenderCarryingGameTag("ERRLENA");

        Assert.Empty(page.FindAll(".setup-merge"));
    }

    [Fact]
    [Trait("Verifies", "SETUP-008")]
    public void AnAccountWithNoGameTagIsNeverAsked()
    {
        var page = Render();

        Assert.Empty(page.FindAll(".setup-merge"));
        _mediator.Verify(m => m.Send(It.IsAny<GetUsersByGameTagQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SETUP-007")]
    public async Task OpeningTheProfileGrantsTheAllToolsShare()
    {
        var page = Render();

        await page.Find("button.setup-switch").ClickAsync(new());

        _mediator.Verify(m => m.Send(It.Is<SetShareWithAllToolsCommand>(c => c.Share),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SETUP-007")]
    public async Task ClosingTheProfileWithdrawsTheAllToolsShare()
    {
        CurrentUser.Setup(c => c.User).Returns(new User(UserId, Name.From("Jordan Alvarez"), true, null,
            new Uri("https://example.invalid/a.png"), null));
        var page = Render();

        await page.Find("button.setup-switch").ClickAsync(new());

        _mediator.Verify(m => m.Send(It.Is<SetShareWithAllToolsCommand>(c => !c.Share),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SETUP-009")]
    public async Task ContinueMarksSetupDoneAndHandsOffThroughMixSet()
    {
        var page = Render();

        await page.Find("button.setup-continue").ClickAsync(new());

        _uiSettings.Verify(u => u.SetSetting(IUiSettingsAccessor.SetupCompletedSettingKey, "true", It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.True(NavigatedTo("/Mix/Set?mix=Phoenix2"), Navigations);
    }

    [Fact]
    [Trait("Verifies", "SETUP-009")]
    public async Task ContinueGoesBackToThePageTheAccountSignedUpFrom()
    {
        const string invite = "/CommunityTools/Invite/5f0c3c47-7b5e-4a33-9c56-0d1e2f3a4b5c";
        var page = RenderReturningTo(invite);

        Assert.DoesNotContain("Next: your home page", page.Markup);
        await page.Find("button.setup-continue").ClickAsync(new());

        Assert.Equal(invite, QueryValueOf("/Mix/Set", "redirectUrl"));
    }

    [Theory]
    [InlineData("https://evil.example/")]
    [InlineData("//evil.example/")]
    [InlineData("/Setup")]
    [Trait("Verifies", "SETUP-009")]
    public async Task ContinueGoesHomeWhenTheReturnAddressIsNotOneToFollow(string returnUrl)
    {
        var page = RenderReturningTo(returnUrl);

        Assert.Contains("Next: your home page", page.Markup);
        await page.Find("button.setup-continue").ClickAsync(new());

        Assert.Equal("/", QueryValueOf("/Mix/Set", "redirectUrl"));
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public async Task ChangingLanguageKeepsTheReturnAddress()
    {
        var page = RenderReturningTo("/CommunityTools", from: "Google");

        await page.Find("#setup-language").ChangeAsync(new() { Value = "ko-KR" });

        Assert.Equal("/Setup?from=Google&returnUrl=%2FCommunityTools", QueryValueOf("/Culture/Set", "redirectUrl"));
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public async Task ChangingLanguageNavigatesThroughCultureSetAndComesBackToSetup()
    {
        var page = RenderArrivingFrom("Google");

        await page.Find("#setup-language").ChangeAsync(new() { Value = "ko-KR" });

        _uiSettings.Verify(u => u.SetSetting("Culture", "ko-KR", It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(NavigatedTo("/Culture/Set?culture=ko-KR"), Navigations);
        Assert.True(NavigatedTo(Uri.EscapeDataString("/Setup?from=Google")), Navigations);
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public void StartsOnAutomaticBecauseANewAccountHasChosenNothing()
    {
        var page = Render();

        Assert.Equal(SupportedCultures.Automatic, page.Find("#setup-language").GetAttribute("value"));
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public async Task ChoosingAutomaticClearsTheSettingAndTheCookie()
    {
        _uiSettings.Setup(u => u.GetSetting("Culture", It.IsAny<CancellationToken>(), null))
            .ReturnsAsync("ko-KR");
        var page = Render();

        await page.Find("#setup-language").ChangeAsync(new() { Value = SupportedCultures.Automatic });

        _uiSettings.Verify(u => u.ClearSetting("Culture", It.IsAny<CancellationToken>()), Times.Once);
        _uiSettings.Verify(u => u.SetSetting("Culture", It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.True(NavigatedTo("/Culture/Clear"), Navigations);
        Assert.False(NavigatedTo("/Culture/Set"), Navigations);
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public async Task IgnoresAnUnsupportedLanguage()
    {
        var page = Render();
        var before = NavigationCount;

        await page.Find("#setup-language").ChangeAsync(new() { Value = "zz-ZZ" });

        _uiSettings.Verify(u => u.SetSetting("Culture", It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.Equal(before, NavigationCount);
    }

    [Fact]
    [Trait("Verifies", "SETUP-001")]
    public void SendsAnAnonymousVisitorToTheFrontDoor()
    {
        CurrentUser.Setup(c => c.IsLoggedIn).Returns(false);

        Render();

        Assert.True(NavigatedTo("/Login"), Navigations);
    }
}
