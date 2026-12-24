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
    public async Task EachCountryIsAskedForOnceAndOneWithoutAPictureIsLeftOut()
    {
        var flag = new Uri("https://piu.test/brazil.png");
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetCountryImage(Name.From("Brazil"), It.IsAny<CancellationToken>())).ReturnsAsync(flag);

        var images = await new GetCountryImagesHandler(users.Object)
            .Handle(new GetCountryImagesQuery(new Name[] { "Brazil", "Atlantis", "Brazil" }), CancellationToken.None);

        Assert.Equal(new Dictionary<Name, Uri> { ["Brazil"] = flag }, images);
        users.Verify(u => u.GetCountryImage(Name.From("Brazil"), It.IsAny<CancellationToken>()), Times.Once);
    }
}
