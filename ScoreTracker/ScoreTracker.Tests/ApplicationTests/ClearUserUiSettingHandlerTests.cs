using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Application;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ClearUserUiSettingHandlerTests
{
    [Fact]
    [Trait("Verifies", "ACCOUNT-014")]
    public async Task ClearsTheOneSettingOnTheSignedInPlayersAccount()
    {
        var user = new UserBuilder().Build();
        var users = new Mock<IUserRepository>();
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(user);

        var handler = new ClearUserUiSettingHandler(users.Object, currentUser.Object);
        await handler.Handle(new ClearUserUiSettingCommand("Culture"), CancellationToken.None);

        users.Verify(u => u.ClearUserUiSetting(user.Id, "Culture", It.IsAny<CancellationToken>()), Times.Once);
        users.VerifyNoOtherCalls();
    }
}
