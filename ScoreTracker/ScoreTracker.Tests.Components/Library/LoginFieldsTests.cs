using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class LoginFieldsTests : ComponentTestBase
{
    private const string Password = "stepmania";

    private readonly List<PiuLogin> _heard = [];

    public LoginFieldsTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    public void BothBoxesTellPasswordManagersWhatTheSitesOwnDoAndThereIsNoForm()
    {
        var login = Draw(new PiuLogin());

        Assert.All(PasswordManagerHints.PiuGameUsername, hint => Assert.Equal(hint.Value, Boxes(login)[0].GetAttribute(hint.Key)));
        Assert.All(PasswordManagerHints.PiuGamePassword, hint => Assert.Equal(hint.Value, Boxes(login)[1].GetAttribute(hint.Key)));
        Assert.Equal("password", Boxes(login)[1].GetAttribute("type"));
        Assert.Equal(["PIUGame.com Username", "PIUGame.com Password"], login.FindAll(".label > label").Select(label => label.TextContent));
        Assert.Equal("Remember my password on this device", login.Find(".piu-check .text").TextContent);
        Assert.Empty(login.FindAll("form"));
    }

    [Fact]
    public async Task ThePageHearsBothBoxesAndTheOneKeepsWhatTheOtherSaid()
    {
        var login = Draw(new PiuLogin());

        await TypeAsync(login, 0, "TWISTR");
        await TypeAsync(login, 1, Password);

        Assert.Equal([new PiuLogin("TWISTR"), new PiuLogin("TWISTR", Password)], _heard);
    }

    [Fact]
    public async Task ThePageEmptiesThePasswordAndTheNameStays()
    {
        var login = Draw(new PiuLogin());
        await TypeAsync(login, 0, "TWISTR");
        await TypeAsync(login, 1, Password);
        login.SetParametersAndRender(p => p.Add(l => l.Value, new PiuLogin("TWISTR", Password)));
        Assert.Equal("1", Boxes(login)[1].GetAttribute("data-put"));

        login.SetParametersAndRender(p => p.Add(l => l.Value, new PiuLogin("TWISTR")));
        Assert.Equal(("TWISTR", "", "2"), (Boxes(login)[0].GetAttribute("value"), Boxes(login)[1].GetAttribute("value"), Boxes(login)[1].GetAttribute("data-put")));

        await TypeAsync(login, 0, "NARAE");
        Assert.Equal(new PiuLogin("NARAE"), _heard[^1]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void APasswordThatDidNotComeFromTheBoxIsNeverWrittenIntoThePage(bool isLive)
    {
        if (!isLive) this.RenderStatic();

        var login = Draw(new PiuLogin("TWISTR", Password));

        Assert.DoesNotContain(Password, login.Markup, StringComparison.Ordinal);
        Assert.Equal("TWISTR", Boxes(login)[0].GetAttribute("value"));
    }

    [Fact]
    public void ALoginThatIsPrintedLeavesThePasswordOut()
    {
        Assert.Equal("PiuLogin { Username = TWISTR, Remember = True }", $"{new PiuLogin("TWISTR", Password, true)}");
    }

    [Fact]
    public async Task TheTickAsksAtOnceAndIsEmptyUntilThePageSaysYes()
    {
        var login = Draw(new PiuLogin("TWISTR"));

        await login.Find(".piu-login").TriggerEventAsync("ontickasked", new TickAskedEventArgs { On = true });
        Assert.Equal([new PiuLogin("TWISTR", "", true)], _heard);
        Assert.False(Tick(login).HasAttribute("checked"));

        login.SetParametersAndRender(p => p.Add(l => l.Value, new PiuLogin("TWISTR", "", true)));
        Assert.True(Tick(login).HasAttribute("checked"));

        await Tick(login).ChangeAsync(new ChangeEventArgs { Value = false });
        Assert.Equal(new PiuLogin("TWISTR"), _heard[^1]);
    }

    [Fact]
    public async Task EnterIsThePasswordsAlone()
    {
        var entered = 0;
        var login = Draw(new PiuLogin(), p => p.Add(l => l.OnEnter, EventCallback.Factory.Create(this, () => entered++)));

        Assert.Equal([false, true], Boxes(login).Select(box => box.HasAttribute("data-enter")));
        await Boxes(login)[1].TriggerEventAsync("onwriting", new WritingEventArgs { ByEnter = true });
        Assert.Equal(1, entered);
    }

    [Fact]
    public void WhatPiugameAnsweredStandsOverBothAndBelongsToBoth()
    {
        var login = Draw(new PiuLogin("TWISTR"), p => p.Add(l => l.Error, "piugame.com didn’t accept this name and password."));
        var error = login.Find(".piu-login > .error");

        Assert.Equal(("piugame.com didn’t accept this name and password.", "alert"), (error.TextContent.Trim(), error.GetAttribute("role")));
        Assert.All(Boxes(login), box => Assert.Equal(("true", error.Id), (box.GetAttribute("aria-invalid"), box.GetAttribute("aria-describedby"))));
        Assert.Equal(2, login.FindAll(".piu-field[data-error]").Count);
        Assert.Empty(login.FindAll(".piu-field > .error"));
    }

    [Theory]
    [InlineData(false, new[] { "Used to sign in, never stored." })]
    [InlineData(true, new[] { "Used to sign in, never stored — unless you turn on Remember.", "A sealed copy stays on this device, and only an import opens it. Use a password you have nowhere else." })]
    public void TheTickAndWhatItMeansAreOnlyThereWhereAPasswordCanBeRemembered(bool canRemember, string[] lines)
    {
        var login = Draw(new PiuLogin("TWISTR"), p => p.Add(l => l.CanRemember, canRemember));

        Assert.Equal(canRemember ? 1 : 0, login.FindAll(".piu-check").Count);
        Assert.Equal(lines, login.FindAll(".help").Select(help => help.TextContent));
    }

    private IRenderedComponent<LoginFields> Draw(PiuLogin login, Action<ComponentParameterCollectionBuilder<LoginFields>>? more = null) => RenderComponent<LoginFields>(p =>
    {
        p.Add(l => l.Value, login).Add(l => l.ValueChanged, EventCallback.Factory.Create<PiuLogin>(this, _heard.Add));
        more?.Invoke(p);
    });

    private static IReadOnlyList<IElement> Boxes(IRenderedFragment login) => login.FindAll(".piu-box > input");

    private static IElement Tick(IRenderedFragment login) => login.Find("input[type=checkbox]");

    private static Task TypeAsync(IRenderedFragment login, int box, string text) => Boxes(login)[box].ChangeAsync(new ChangeEventArgs { Value = text });
}
