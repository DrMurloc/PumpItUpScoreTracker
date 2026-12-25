using System;
using System.Linq;
using System.Net.Http;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using MudBlazor;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ImportScoresConfigPanelTests : ComponentTestBase
{
    private readonly Mock<ISnackbar> _snackbar = new();
    private readonly Mock<IImportCredentialClientStore> _clientStore = new();
    private readonly Mock<ILogger<ScoreImport>> _log = new();

    public ImportScoresConfigPanelTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User)
            .Returns(new User(Guid.NewGuid(), "Tester", true, null, new Uri("https://piu.test/avatar.png"), null));
        UiSettings.Setup(u => u.GetSetting("RememberPasswordConsent", It.IsAny<CancellationToken>(),
            It.IsAny<Guid?>())).ReturnsAsync("1");
        Mediator.Setup(m => m.Send(It.IsAny<GetGameCardsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new GameCardRecord("MAINCARD", "9990001", true) });
        Mediator.Setup(m => m.Send(It.IsAny<StoreImportCredentialCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StoredImportCredential(Guid.NewGuid(), "sealed"));
        Services.AddSingleton(_clientStore.Object);
        Services.AddSingleton<IUiNotificationHub>(new UiNotificationHub());
        Services.AddScoped<BrokenScorePreference>();
        Services.AddTransient<ScoreImport>();
        Services.AddSingleton(_snackbar.Object);
        Services.AddSingleton(_log.Object);
    }

    [Fact]
    [Trait("Verifies", "QUICKREC-014")]
    [Trait("Verifies", "IMPORT-009")]
    public async Task ALoginTheSiteRefusesIsNotKeptAndStaysInTheFields()
    {
        TheSignInEndsIn(new InvalidCredentialException());
        var cut = await SettingsWithTheLoginTyped();

        await StoreButton(cut).ClickAsync(new MouseEventArgs());

        Said("Invalid username or password.", Severity.Error);
        NothingIsKept();
        TheFieldsStillHoldTheLogin(cut);
    }

    [Theory]
    [MemberData(nameof(WaysTheSiteCannotBeAsked))]
    [Trait("Verifies", "QUICKREC-014")]
    public async Task ALoginTheSiteCannotBeAskedAboutIsNotKeptAndStaysInTheFields(Exception outage)
    {
        TheSignInEndsIn(outage);
        var cut = await SettingsWithTheLoginTyped();

        await StoreButton(cut).ClickAsync(new MouseEventArgs());

        Said("Could not save your password", Severity.Error);
        NothingIsKept();
        TheFieldsStillHoldTheLogin(cut);
    }

    public static TheoryData<Exception> WaysTheSiteCannotBeAsked()
    {
        return new TheoryData<Exception>
        {
            new HttpRequestException("No such host is known."),
            new TaskCanceledException("The request timed out."),
            new InvalidCredentialException("no session", new HttpRequestException("503"))
        };
    }

    [Fact]
    [Trait("Verifies", "IMPORT-014")]
    public async Task ASignInThatFailsIsLoggedByItsKindAndNeverItsText()
    {
        TheSignInEndsIn(new HttpRequestException("Bounced to https://am-pass.test/ssoc?ticket=secret"));
        var cut = await SettingsWithTheLoginTyped();

        await StoreButton(cut).ClickAsync(new MouseEventArgs());

        var entry = Assert.Single(_log.Invocations, i => i.Method.Name == nameof(ILogger.Log));
        Assert.Equal(LogLevel.Error, entry.Arguments[0]);
        Assert.Contains(nameof(HttpRequestException), entry.Arguments[2].ToString());
        Assert.DoesNotContain("am-pass", entry.Arguments[2].ToString());
        Assert.Null(entry.Arguments[3]);
    }

    [Fact]
    [Trait("Verifies", "QUICKREC-014")]
    public async Task ALoginTheSiteTakesIsKeptOnTheDevice()
    {
        var cut = await SettingsWithTheLoginTyped();

        await StoreButton(cut).ClickAsync(new MouseEventArgs());

        Said("Password saved on this device", Severity.Success);
        Assert.Contains("Saved on this device", cut.Markup);
        TheLoginIsKept();
    }

    public static TheoryData<Exception> WaysTheSiteSaysThereIsNoGameProfile()
    {
        return new TheoryData<Exception>
        {
            new NoGameAccountAssociatedException(),
            new InvalidCredentialException("no title list", new NoGameAccountAssociatedException())
        };
    }

    [Theory]
    [MemberData(nameof(WaysTheSiteSaysThereIsNoGameProfile))]
    [Trait("Verifies", "QUICKREC-014")]
    public async Task ALoginTheSiteTakesIsKeptWithoutAGameProfileThere(Exception noProfile)
    {
        TheSignInEndsIn(noProfile);
        var cut = await SettingsWithTheLoginTyped();

        await StoreButton(cut).ClickAsync(new MouseEventArgs());

        Said("Password saved on this device", Severity.Success);
        TheLoginIsKept();
    }

    [Fact]
    [Trait("Verifies", "QUICKREC-014")]
    public async Task StoreIsOffWhileTheSiteIsAsked()
    {
        var answer = new TaskCompletionSource<IEnumerable<GameCardRecord>>();
        Mediator.Setup(m => m.Send(It.IsAny<GetGameCardsQuery>(), It.IsAny<CancellationToken>()))
            .Returns(answer.Task);
        var cut = await SettingsWithTheLoginTyped();
        var store = cut.FindComponents<MudButton>().Single(b => b.Markup.Contains("Store")).Instance.OnClick;

        var first = cut.InvokeAsync(() => store.InvokeAsync());
        cut.WaitForAssertion(() => Assert.True(StoreButton(cut).HasAttribute("disabled")));
        await cut.InvokeAsync(() => store.InvokeAsync());
        answer.SetResult(Array.Empty<GameCardRecord>());
        await first;

        Mediator.Verify(m => m.Send(It.IsAny<GetGameCardsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        TheLoginIsKept();
    }

    [Theory]
    [InlineData("{\"mix\":\"Phoenix\"}", MixEnum.Phoenix2, MixEnum.Phoenix)]
    [InlineData("{\"mix\":\"Phoenix2\"}", MixEnum.Phoenix, MixEnum.Phoenix2)]
    [InlineData("{}", MixEnum.Phoenix, MixEnum.Phoenix)]
    [InlineData("{}", MixEnum.Phoenix2, MixEnum.Phoenix2)]
    [InlineData("{}", MixEnum.Rise, MixEnum.Phoenix2)]
    [InlineData("{}", MixEnum.XX, MixEnum.Phoenix2)]
    [InlineData("{\"allMixes\":true}", MixEnum.Phoenix, MixEnum.Phoenix)]
    [Trait("Verifies", "QUICKREC-014")]
    public async Task StoreSignsInOnTheMixTheWidgetWorksOn(string config, MixEnum inView, MixEnum signedInOn)
    {
        var cut = await SettingsWithTheLoginTyped(config, inView);

        await StoreButton(cut).ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(
            It.Is<GetGameCardsQuery>(q => q.Mix == signedInOn && q.Username == "player" && q.Password == "hunter2"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private void TheSignInEndsIn(Exception exception)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetGameCardsQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);
    }

    private async Task<IRenderedComponent<ImportScoresConfigPanel>> SettingsWithTheLoginTyped(string config = "{}",
        MixEnum inView = MixEnum.Phoenix2)
    {
        var widget = new HomePageWidgetRecord(Guid.NewGuid(), "ImportScores", null, 0, "1x1", config, 1);
        RenderFragment panel = b =>
        {
            b.OpenComponent<ImportScoresConfigPanel>(0);
            b.AddAttribute(1, nameof(ImportScoresConfigPanel.Widget), widget);
            b.CloseComponent();
        };
        var cut = Render(b =>
        {
            b.OpenComponent<CascadingValue<MixEnum?>>(0);
            b.AddAttribute(1, "Name", "EffectiveMix");
            b.AddAttribute(2, "Value", (MixEnum?)inView);
            b.AddAttribute(3, "ChildContent", panel);
            b.CloseComponent();
        }).FindComponent<ImportScoresConfigPanel>();
        var remember = cut.FindComponents<MudCheckBox<bool>>()
            .Single(c => c.Instance.Label == "Remember my password on this device");
        await cut.InvokeAsync(() => remember.Instance.ValueChanged.InvokeAsync(true));
        await Username(cut).ChangeAsync(new ChangeEventArgs { Value = "player" });
        await Password(cut).ChangeAsync(new ChangeEventArgs { Value = "hunter2" });
        return cut;
    }

    private static AngleSharp.Dom.IElement Username(IRenderedComponent<ImportScoresConfigPanel> cut)
    {
        return cut.Find($"input[autocomplete='{PasswordManagerHints.PiuGameUsername["autocomplete"]}']");
    }

    private static AngleSharp.Dom.IElement Password(IRenderedComponent<ImportScoresConfigPanel> cut)
    {
        return cut.Find("input[type=password]");
    }

    private static AngleSharp.Dom.IElement StoreButton(IRenderedComponent<ImportScoresConfigPanel> cut)
    {
        return cut.FindAll("button").Single(b => b.TextContent.Trim() == "Store");
    }

    private void Said(string text, Severity severity)
    {
        _snackbar.Verify(s => s.Add(text, severity, It.IsAny<Action<SnackbarOptions>>(), It.IsAny<string>()),
            Times.Once);
        Assert.Single(_snackbar.Invocations);
    }

    private void TheLoginIsKept()
    {
        Mediator.Verify(m => m.Send(
            It.Is<StoreImportCredentialCommand>(c =>
                c.Username.Reveal() == "player" && c.Password.Reveal() == "hunter2"),
            It.IsAny<CancellationToken>()), Times.Once);
        _clientStore.Verify(s => s.Write(It.Is<StoredCredentialBlob>(b => b.Ciphertext == "sealed"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private void NothingIsKept()
    {
        Mediator.Verify(m => m.Send(It.IsAny<StoreImportCredentialCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _clientStore.Verify(s => s.Write(It.IsAny<StoredCredentialBlob>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static void TheFieldsStillHoldTheLogin(IRenderedComponent<ImportScoresConfigPanel> cut)
    {
        Assert.Equal("player", Username(cut).GetAttribute("value"));
        Assert.Equal("hunter2", Password(cut).GetAttribute("value"));
    }
}
