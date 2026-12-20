using System;
using System.Threading;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.CommunityTools;
using ScoreTracker.Web.Services.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityToolsAnnouncementTests : ComponentTestBase
{
    private const string SeenKey = "CommunityToolsAnnouncementSeen";

    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IUiSettingsAccessor> _uiSettings = new();

    public CommunityToolsAnnouncementTests()
    {
        CurrentUser.Setup(c => c.IsLoggedIn).Returns(true);
        CurrentUser.Setup(c => c.User).Returns(new User(Guid.NewGuid(), Name.From("Jordan"), true, null,
            new Uri("https://example.invalid/a.png"), null));
        _mediator.Setup(m => m.Send(It.IsAny<GetShareWithAllToolsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Services.AddSingleton(_mediator.Object);
        Services.AddSingleton(_uiSettings.Object);
    }

    private void ArriveAt(string url) =>
        Services.GetRequiredService<FakeNavigationManager>().NavigateTo(url);

    private void AssertConsidered(Times times) =>
        _mediator.Verify(m => m.Send(It.IsAny<GetShareWithAllToolsQuery>(), It.IsAny<CancellationToken>()),
            times);

    [Fact]
    [Trait("Verifies", "SETUP-010")]
    public void StaysQuietForANewAccountOnTheSetupPage()
    {
        ArriveAt("/Setup?from=Discord");

        RenderComponent<CommunityToolsAnnouncement>();

        AssertConsidered(Times.Never());
    }

    [Fact]
    [Trait("Verifies", "SETUP-010")]
    public void RetiresTheNoticeForANewAccount()
    {
        ArriveAt("/Setup?from=Discord");

        RenderComponent<CommunityToolsAnnouncement>();

        _uiSettings.Verify(u => u.SetSetting(SeenKey, "true", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SHARE-013")]
    public void ConsidersTheNoticeForAnAccountThatNeverWalkedSetup()
    {
        RenderComponent<CommunityToolsAnnouncement>();

        AssertConsidered(Times.Once());
        _uiSettings.Verify(u => u.GetSetting(IUiSettingsAccessor.SetupCompletedSettingKey,
            It.IsAny<CancellationToken>(), It.IsAny<Guid?>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SHARE-013")]
    public void StaysQuietForAnAccountThatAlreadySawIt()
    {
        _uiSettings.Setup(u => u.GetSetting(SeenKey, It.IsAny<CancellationToken>(), null))
            .ReturnsAsync("true");

        RenderComponent<CommunityToolsAnnouncement>();

        AssertConsidered(Times.Never());
    }

    [Fact]
    [Trait("Verifies", "SHARE-013")]
    public void StaysQuietForAnAnonymousVisitor()
    {
        CurrentUser.Setup(c => c.IsLoggedIn).Returns(false);

        RenderComponent<CommunityToolsAnnouncement>();

        AssertConsidered(Times.Never());
    }
}
