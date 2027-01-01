using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Enums;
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

    private readonly Mock<IChartRepository> _charts = new();

    public BulkAddChartsPageTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Owner);
        Services.AddSingleton(_charts.Object);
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

    private static string SongIn(string name, string video) => $$"""{ "name": "{{name}}", "koreanName": "{{name}} 한", "artist": "Doin", "type": "Arcade", "channel": "KPop", "minBpm": 100, "maxBpm": 100, "durationSeconds": 105, "imageUrl": "https://example.com/{{name}}.png", "charts": [ { "type": "Single", "level": 22, "stepArtist": "EXC", "youtubeHash": "{{video}}" }, { "type": "CoOp", "level": 2, "stepArtist": "EXC", "youtubeHash": "{{video}}", "channelName": "NEVSISTER" } ] }""";

    [Fact]
    [Trait("Verifies", "BULKADD-008")]
    [Trait("Verifies", "BULKADD-013")]
    [Trait("Verifies", "BULKADD-015")]
    [Trait("Verifies", "BULKADD-017")]
    public async Task ConfirmAddsOneSongAfterAnotherAndAFailureStopsNoneAfterIt()
    {
        var asked = new List<AddSongCommand>();
        Mediator.Setup(m => m.Send(It.IsAny<GetMixVersionsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([new MixVersionRecord(MixEnum.Phoenix2, "1.04.0", new DateOnly(2026, 12, 23), 50, 90, 90)]);
        Mediator.Setup(m => m.Send(It.IsAny<AddSongCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<SongAdded?> add, CancellationToken _) =>
        {
            asked.Add((AddSongCommand)add);
            return asked.Count switch { 1 => new SongAdded(Guid.NewGuid(), true), 2 => throw new InvalidOperationException("No room for its channel."), 3 => new SongAdded(Guid.NewGuid(), false), _ => null };
        });
        var page = RenderComponent<BulkAddCharts>();
        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText($$"""{ "songs": [{{string.Join(",", new[] { "One", "Two", "Three", "Four" }.Select(name => SongIn(name, "dQw4w9WgXcQ")))}}] }""", "batch.json"));
        page.WaitForAssertion(() => Assert.Contains("Confirm and Create", page.Markup));

        await page.FindAll("button").Single(button => button.TextContent.Contains("Confirm and Create")).ClickAsync(new MouseEventArgs());

        Assert.Equal(["One", "Two", "Three", "Four"], asked.Select(add => add.Song.Name.ToString()));
        Assert.All(asked, add => Assert.Equal((MixEnum.Phoenix2, "1.04.0", new DateOnly(2026, 12, 23)), (add.Mix, add.Version, add.Day!.Value)));
        Assert.Equal((Channel.KPop, "One 한", "S22 EXC PUMP IT UP Official", "CoOp2 EXC NEVSISTER"), (asked[0].Song.Channel!.Value, asked[0].Song.KoreanName.ToString(), Said(asked[0].Song.Charts[0]), Said(asked[0].Song.Charts[1])));
        Assert.Equal(
        [
            "One Created S22, CoOp2", "Two Failed No room for its channel.", "Three Created S22, CoOp2 · Image could not be copied to the CDN — source URL stored, rehost manually.", "Four Skipped Already exists in the Phoenix 2 catalog — will be skipped."
        ], page.FindAll("tr").Select(row => string.Join(' ', row.Children.Select(cell => cell.TextContent.Trim()))));
        _charts.Verify(charts => charts.ClearCache(), Times.Once);

        static string Said(ChartToAdd chart) => $"{chart.Type.GetShortHand()}{chart.Level} {chart.StepArtist} {chart.Video!.Channel}";
    }
}
