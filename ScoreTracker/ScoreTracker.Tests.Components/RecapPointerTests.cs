using Bunit;
using Moq;
using MudBlazor;
using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Recap;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapPointerTests : ComponentTestBase
{
    private const string OldKey = "MainLayout__PhoenixRecapPopupShown";
    private const string Key = "MainLayout__Recap2026PopupShown";

    public RecapPointerTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Owner);
    }

    private void GivenRecaps(bool hasTheOldOne, bool hasTheNewOne)
    {
        Mediator.Setup(m => m.Send(new GetPlayerRecapQuery(Owner.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasTheOldOne ? (PlayerRecap)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(PlayerRecap)) : null);
        Mediator.Setup(m => m.Send(new HasRecapQuery("2026", Owner.Id), It.IsAny<CancellationToken>())).ReturnsAsync(hasTheNewOne);
    }

    private void GivenShown(string key)
    {
        UiSettings.Setup(u => u.GetSetting(key, It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync("true");
    }

    private IRenderedFragment Arrive()
    {
        return Render(page =>
        {
            page.OpenComponent<MudDialogProvider>(0);
            page.CloseComponent();
            page.OpenComponent<RecapPointer>(1);
            page.CloseComponent();
        });
    }

    private void AssertRemembered(params string[] keys)
    {
        Assert.Equal(keys, UiSettings.Invocations.Where(call => call.Method.Name == nameof(UiSettings.Object.SetSetting))
            .Select(call => (string)call.Arguments[0]));
    }

    [Fact]
    [Trait("Verifies", "DECK-024")]
    public void WhoeverHasTheNewestRecapIsToldOnceAlsoWhenTheyWereToldOfTheOldOne()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);
        GivenRecaps(true, true);
        GivenShown(OldKey);

        var page = Arrive();

        Assert.Contains("Your 2026 is ready", page.Markup);
        Assert.Contains("A year of Pump, on every mix, in one recap. Go see yours, and screenshot the good parts.", page.Markup);
        Assert.Equal("Open", page.Find($"a[href='/Player/{Owner.Id}/Recap/2026']").TextContent.Trim());
        AssertRemembered(Key);

        GivenShown(Key);
        Assert.DoesNotContain("Your 2026 is ready", Arrive().Markup);
        AssertRemembered(Key);
    }

    [Fact]
    [Trait("Verifies", "DECK-024")]
    public void WhoeverHasNoneIsToldNothingAndNothingIsRemembered()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);
        GivenRecaps(true, false);

        Assert.Empty(Arrive().FindAll(".mud-dialog"));
        AssertRemembered();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UntilItIsOnTheOldOneIsPointedAtAsBefore(bool hasTheOldOne)
    {
        GivenRecaps(hasTheOldOne, true);

        var page = Arrive();

        Assert.Equal(hasTheOldOne ? ["Open"] : [],
            page.FindAll($"a[href='/Player/{Owner.Id}/PhoenixRecap']").Select(open => open.TextContent.Trim()));
        Assert.Equal(hasTheOldOne, page.Markup.Contains("Your Phoenix Story is ready"));
        Assert.DoesNotContain("Your 2026 is ready", page.Markup);
        Assert.Empty(page.FindAll("a[href$='/Recap/2026']"));
        AssertRemembered(hasTheOldOne ? [OldKey] : []);
    }

    [Fact]
    [Trait("Verifies", "DECK-024")]
    public void AVisitorIsToldNothing()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        GivenRecaps(true, true);

        Assert.Empty(Arrive().FindAll(".mud-dialog"));
        AssertRemembered();
    }
}
