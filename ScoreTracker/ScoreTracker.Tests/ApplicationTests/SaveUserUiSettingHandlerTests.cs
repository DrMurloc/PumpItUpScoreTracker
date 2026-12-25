using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Application;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class SaveUserUiSettingHandlerTests
{
    [Fact]
    [Trait("Verifies", "ACCOUNT-014")]
    public async Task SavesTheOneSettingOnTheSignedInPlayersAccount()
    {
        var user = new UserBuilder().Build();
        var users = new Mock<IUserRepository>();
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(user);

        var handler = new SaveUserUiSettingHandler(users.Object, currentUser.Object);
        await handler.Handle(new SaveUserUiSettingCommand("language", "en-US"), CancellationToken.None);

        users.Verify(u => u.SaveUserUiSetting(user.Id, "language", "en-US", It.IsAny<CancellationToken>()), Times.Once);
        users.VerifyNoOtherCalls();
    }
}
