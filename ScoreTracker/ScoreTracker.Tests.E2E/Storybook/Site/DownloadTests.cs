using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class DownloadTests(StorybookFixture storybook) : LabTest(storybook)
{
    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task AFileOfTheServersIsSavedUnderItsName(Engine engine)
    {
        await OpenAsync("LiveDownload", engine);

        var saved = await Page.RunAndWaitForDownloadAsync(() => Button("Save it").ClickAsync());

        Assert.Equal("scores.csv", saved.SuggestedFilename);
        Assert.Equal(["Song,Score", "Odin,987654"], await File.ReadAllLinesAsync(await saved.PathAsync()));
    }
}
