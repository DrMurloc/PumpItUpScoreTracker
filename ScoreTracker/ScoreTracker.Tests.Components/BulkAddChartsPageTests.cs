using System.Linq;
using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.Web.Pages.Admin;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class BulkAddChartsPageTests : ComponentTestBase
{
    private const string Batch = """
        {
          "songs": [
            {
              "name": "District 1",
              "koreanName": "디스트릭트 1",
              "artist": "Doin",
              "type": "Arcade",
              "channel": "Original",
              "minBpm": 100,
              "maxBpm": 440,
              "durationSeconds": 105,
              "imageUrl": "https://example.com/district1.png",
              "charts": [ { "type": "Single", "level": 22, "stepArtist": "EXC", "youtubeHash": "dQw4w9WgXcQ" } ]
            }
          ]
        }
        """;

    public BulkAddChartsPageTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Owner);
        Services.AddSingleton(Mock.Of<IChartRepository>());
        Services.AddSingleton(Mock.Of<IFileUploadClient>());
        Services.AddSingleton<IBulkChartJsonParser>(new BulkChartJsonParser());
    }

    [Fact]
    [Trait("Verifies", "BULKADD-007")]
    public void ThePreviewWritesABpmThatChangesAsItsLowestAndItsHighest()
    {
        var page = RenderComponent<BulkAddCharts>();

        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText(Batch, "batch.json"));

        page.WaitForAssertion(() => Assert.Equal("100 ~ 440",
            page.FindAll("tr").Single(row => row.Children[0].TextContent == "BPM").Children[1].TextContent));
    }
}
