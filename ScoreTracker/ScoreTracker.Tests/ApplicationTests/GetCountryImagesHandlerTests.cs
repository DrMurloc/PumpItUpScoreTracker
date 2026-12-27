using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Application;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetCountryImagesHandlerTests
{
    [Fact]
    public async Task AllPicturesComeWithOneQuestionAndACountryWithoutOneIsLeftOut()
    {
        var flag = new Uri("https://piu.test/brazil.png");
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetCountryImages(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Name, Uri> { ["Brazil"] = flag, ["Peru"] = new("https://piu.test/peru.png") });

        var images = await new GetCountryImagesHandler(users.Object)
            .Handle(new GetCountryImagesQuery(new Name[] { "Brazil", "Atlantis", "Brazil" }), CancellationToken.None);

        Assert.Equal(new Dictionary<Name, Uri> { ["Brazil"] = flag }, images);
        users.Verify(u => u.GetCountryImages(It.IsAny<CancellationToken>()), Times.Once);
        users.VerifyNoOtherCalls();
    }
}
