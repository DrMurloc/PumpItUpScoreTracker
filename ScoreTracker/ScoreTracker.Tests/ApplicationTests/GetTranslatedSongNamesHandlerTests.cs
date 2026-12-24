using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetTranslatedSongNamesHandlerTests
{
    [Fact]
    public async Task ASongIsAnsweredWithItsNameInTheLanguageAskedFor()
    {
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetSongNames(Name.From("ko-KR"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Name, Name> { ["Gargoyle"] = "가고일" });

        var names = await new GetTranslatedSongNamesHandler(charts.Object)
            .Handle(new GetTranslatedSongNamesQuery("ko-KR"), CancellationToken.None);

        Assert.Equal(Name.From("가고일"), names["Gargoyle"]);
    }
}
