using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook;

[Collection("Storybook")]
[TestCaseOrderer("ScoreTracker.Tests.E2E.Storybook.SelectedPages", "ScoreTracker.Tests.E2E")]
public sealed class EveryPageTests(EveryPage pages) : IClassFixture<EveryPage>
{
    public static TheoryData<string, int, Engine> Openings()
    {
        var all = new TheoryData<string, int, Engine>();
        foreach (var story in Stories.All)
        foreach (var width in new[] { 1280, 390 })
        foreach (var engine in Enum.GetValues<Engine>())
            all.Add(story.Name.Length > 0 ? story.Name : story.Title, width, engine);
        return all;
    }

    [Theory]
    [Trait("Verifies", "LIB-003")]
    [MemberData(nameof(Openings))]
    public async Task NothingIsWrongWithAPage(string page, int width, Engine engine)
    {
        var opening = new Opening(page, width, engine);
        var wrong = await pages.WrongWithAsync(opening);

        Assert.True(wrong.Count == 0, $"{opening}:{string.Concat(wrong.Select(each => $"\n  - {each}"))}");
    }
}
