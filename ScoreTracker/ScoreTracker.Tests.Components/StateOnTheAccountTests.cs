using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Account.Settings;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class StateOnTheAccountTests : AccountTestBase
{
    private static readonly UsState Oregon = UsState.From("OR");

    private static readonly UsState Texas = UsState.From("TX");

    public StateOnTheAccountTests()
    {
        Me = Me.LivingIn(Places.UnitedStates, Oregon);
        Toggles.Set(FeatureToggle.CommunityMap, FeatureState.Live);
        Mediator.Setup(m => m.Send(It.IsAny<UpdateUserCommand>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    }

    private UpdateUserCommand LastSave => Mediator.Invocations.Select(call => call.Arguments[0]).OfType<UpdateUserCommand>().Last();

    private static Task Country(IRenderedFragment page, string? country) => page.InvokeAsync(() => page.FindComponent<Select<string?>>().Instance.ValueChanged.InvokeAsync(country));

    private static Task State(IRenderedFragment page, UsState? state) => page.InvokeAsync(() => page.FindComponent<Select<UsState?>>().Instance.ValueChanged.InvokeAsync(state));

    private static Task Undo(IRenderedFragment page) => page.Find("[data-undo]").ClickAsync(new MouseEventArgs());

    private static async Task Rename(IRenderedFragment page, string name)
    {
        await page.InvokeAsync(() => page.FindComponent<TextField>().Instance.ValueChanged.InvokeAsync(name));
        await page.Find(".ac-fields .piu-field").TriggerEventAsync("onfocusout", new FocusEventArgs());
    }

    private static UsState? Shown(IRenderedFragment page) => page.FindComponent<Select<UsState?>>().Instance.Value;

    [Fact]
    [Trait("Verifies", "ACCOUNT-025")]
    public async Task TheStateStandsRightUnderCountryWhileThatIsTheUnitedStates()
    {
        var page = Open("/Account?open=name");

        var state = page.FindComponent<Select<UsState?>>().Instance;
        Assert.Equal(("State", "No state", "Whoever sees your country sees your state too."), (state.Label, state.NoneWords, state.Note));
        Assert.Equal(Places.States.Select(each => each.Name), state.Items.Select(each => each.Words));
        Assert.Equal(Oregon, state.Value);
        Assert.Equal(new[] { "Country", "State" }, page.FindAll(".ac-fields .piu-field .label").Skip(1).Select(label => label.TextContent.Trim()));

        await Country(page, "Brazil");
        Assert.Empty(page.FindComponents<Select<UsState?>>());

        await Country(page, null);
        Assert.Empty(page.FindComponents<Select<UsState?>>());
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-025")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task APickIsSavedAtOnceWithTheCountryAndUndoPutsTheOldOneBack()
    {
        var page = Open("/Account?open=name");

        await State(page, Texas);
        Assert.Equal(new UpdateUserCommand(Me.Name, true, Me.Country, new StatePick(Texas)), LastSave);
        Assert.Equal(Texas, Shown(page));

        await State(page, null);
        Assert.Equal(new UpdateUserCommand(Me.Name, true, Me.Country, new StatePick(null)), LastSave);

        await Undo(page);
        Assert.Equal(new UpdateUserCommand(Me.Name, true, Me.Country, new StatePick(Oregon)), LastSave);
        Assert.Equal(Oregon, Shown(page));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-025")]
    [Trait("Verifies", "ACCOUNT-023")]
    [InlineData(FeatureState.Live)]
    [InlineData(FeatureState.Dark)]
    public async Task OneUndoPutsTheCountryAndTheStateBack(FeatureState map)
    {
        Toggles.Set(FeatureToggle.CommunityMap, map);
        var page = Open("/Account?open=name");

        await Country(page, "Brazil");
        Assert.Equal(new UpdateUserCommand(Me.Name, true, "Brazil", new StatePick(null)), LastSave);
        await Country(page, Places.UnitedStates);
        await Rename(page, "StepQueen");
        await Undo(page);

        Assert.Equal(new UpdateUserCommand(Me.Name, true, Places.UnitedStates, new StatePick(Oregon)), LastSave);
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-025")]
    [InlineData(FeatureState.Live)]
    [InlineData(FeatureState.Dark)]
    public async Task ASaveOfTheNameOrOfPublicLeavesTheStateAlone(FeatureState map)
    {
        Toggles.Set(FeatureToggle.CommunityMap, map);

        var name = Open("/Account?open=name");
        await Rename(name, "StepQueen");
        Assert.Equal(new UpdateUserCommand("StepQueen", true, Places.UnitedStates), LastSave);

        var visibility = Open("/Account?open=visibility");
        await visibility.InvokeAsync(() => visibility.FindComponent<ChoiceCards<bool>>().Instance.ValueChanged.InvokeAsync(false));
        await visibility.FindAll(".ac-ask .piu-btn")[0].ClickAsync(new MouseEventArgs());
        Assert.Equal(new UpdateUserCommand(Me.Name, false, Places.UnitedStates), LastSave);
    }

    [Theory]
    [InlineData("name", FeatureState.Dark)]
    [InlineData("api", FeatureState.Dark)]
    [InlineData("api", FeatureState.Live)]
    public void NothingOnThePageTellsAStateWhereItIsNotAskedFor(string setting, FeatureState map)
    {
        Toggles.Set(FeatureToggle.CommunityMap, map);
        var with = Open($"/Account?open={setting}").Find(".ac-page").TextContent;
        Me = Me with { State = null };

        Assert.Equal(Open($"/Account?open={setting}").Find(".ac-page").TextContent, with);
        Assert.DoesNotContain("State", with.Replace(Places.UnitedStates, ""));
    }
}
