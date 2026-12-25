using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Account;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Pages.YourData;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class SigningOutFromAPageTests : ComponentTestBase
{
    private const string ForgetRecents = "shell.forgetRecents";

    private static readonly User PlayerOne = Player("PlayerOne");
    private static readonly User PlayerTwo = Player("PlayerTwo");

    private readonly FakeNavigationManager _navigation;

    public SigningOutFromAPageTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(PlayerOne);
        Mediator.Setup(m => m.Send(It.IsAny<GetMixesWithScoresQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MixScoreCount>());
        Mediator.Setup(m => m.Send(It.IsAny<GetBrokenRecordCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BrokenRecordCount>());
        Services.AddMemoryCache();
        Services.AddSingleton<AccountProofService>();
        _navigation = Services.GetRequiredService<FakeNavigationManager>();
    }

    private static User Player(string name)
    {
        return new User(Guid.NewGuid(), name, true, null, new Uri("https://piu.test/player.png"), null);
    }

    private void AssertSignsOutOnceTheListsAreEmpty(JSRuntimeInvocationHandler forgets, Task pressed)
    {
        Assert.Single(forgets.Invocations);
        Assert.DoesNotContain(_navigation.History, step => step.Uri.Equals("/Logout", StringComparison.OrdinalIgnoreCase));

        forgets.SetVoidResult();

        Assert.True(pressed.Wait(TimeSpan.FromSeconds(10)));
        Assert.Equal("/logout", _navigation.History.First().Uri, true);
        Assert.True(_navigation.History.First().Options.ForceLoad);
    }

    [Fact]
    [Trait("Verifies", "RECENT-011")]
    [Trait("Verifies", "DELDATA-013")]
    public async Task ConfirmingTheAccountsDeletionEmptiesItsRecentPagesAndSignsOut()
    {
        Mediator.Setup(m => m.Send(It.IsAny<RequestAccountDeletionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDeletionResult(AccountDeletionOutcome.Scheduled));
        var forgets = JSInterop.SetupVoid(ForgetRecents);
        var page = RenderComponent<DataDelete>();

        var confirmed = page.InvokeAsync(() => page.FindComponent<DeleteAccountDialog>().Instance.OnConfirmed.InvokeAsync());

        await Task.Yield();
        AssertSignsOutOnceTheListsAreEmpty(forgets, confirmed);
    }

    [Fact]
    [Trait("Verifies", "RECENT-011")]
    public async Task ADeletionThatIsRefusedSignsNobodyOutAndForgetsNothing()
    {
        Mediator.Setup(m => m.Send(It.IsAny<RequestAccountDeletionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDeletionResult(AccountDeletionOutcome.BlockedByOwnedCommunities));
        var page = RenderComponent<DataDelete>();

        await page.InvokeAsync(() => page.FindComponent<DeleteAccountDialog>().Instance.OnConfirmed.InvokeAsync());

        Assert.Empty(JSInterop.Invocations[ForgetRecents]);
        Assert.Empty(_navigation.History);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "RECENT-011")]
    [Trait("Verifies", "MERGE-012")]
    public async Task AMergeEmptiesThemOnlyWhenItKeepsTheOtherAccount(bool keepsTheOther)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetUserByIdQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(PlayerTwo);
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
        Mediator.Setup(m => m.Send(It.IsAny<GetXXBestChartAttemptsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BestXXChartAttempt>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerStatsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecord(PlayerOne.Id, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0));
        Services.GetRequiredService<AccountProofService>().RecordProof(PlayerOne.Id, PlayerTwo.Id);
        _navigation.NavigateTo($"/Account/Merge?with={PlayerTwo.Id}");
        var forgets = JSInterop.SetupVoid(ForgetRecents);
        var page = RenderComponent<AccountMerge>();
        await Press(page, "Keep this account", keepsTheOther ? 1 : 0);
        await page.Find("input").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = keepsTheOther ? "PlayerOne" : "PlayerTwo" });

        var merged = Press(page, "Merge Accounts");

        if (keepsTheOther)
        {
            AssertSignsOutOnceTheListsAreEmpty(forgets, merged);
            return;
        }

        await merged;
        Assert.Empty(forgets.Invocations);
        Assert.Equal("/Account", _navigation.History.First().Uri);
    }

    private static Task Press(IRenderedFragment page, string words, int which = 0)
    {
        return page.FindAll("button").Where(button => button.TextContent.Trim() == words).ElementAt(which).ClickAsync(new MouseEventArgs());
    }
}
