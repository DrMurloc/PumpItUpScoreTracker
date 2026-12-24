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

        AssertNothing(opening.ToString(), await pages.WrongWithAsync(opening));
    }

    [Theory]
    [InlineData("the hard cases", "#hard-btn", 1280, Engine.Chrome)]
    [InlineData("the hard cases", "#hard-btn", 390, Engine.Safari)]
    [InlineData("the search", "#find-btn", 1280, Engine.Chrome)]
    [InlineData("the search", "#find-btn", 390, Engine.Safari)]
    public async Task NothingIsWrongWithABoxOfTheBarOnceItIsOpen(string box, string button, int width, Engine engine)
    {
        var opening = new Opening("Button", width, engine);

        AssertNothing($"{box} on {opening}", await pages.LookAtAsync(opening, page => page.Locator(button).ClickAsync()));
    }

    private static void AssertNothing(string about, IReadOnlyList<string> wrong)
    {
        Assert.True(wrong.Count == 0, $"{about}:{string.Concat(wrong.Select(each => $"\n  - {each}"))}");
    }
}
