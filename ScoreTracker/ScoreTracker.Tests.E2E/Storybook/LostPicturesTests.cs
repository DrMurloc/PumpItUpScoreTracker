using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook;

[TestCaseOrderer("ScoreTracker.Tests.E2E.Storybook.SelectedVisits", "ScoreTracker.Tests.E2E")]
public sealed class LostPicturesTests(EveryPage pages) : IClassFixture<EveryPage>
{
    private static readonly string[] WithoutPictures = ["PlayMarks", "ProgressBar", "SkillTag", "ValueTag"];

    public static TheoryData<string, int, Engine> Openings()
    {
        var all = new TheoryData<string, int, Engine>();
        foreach (var story in Stories.All.Where(story => story.Group == Stories.GameComponents && !WithoutPictures.Contains(story.Name)))
        {
            all.Add(story.Name, 1280, Engine.Chrome);
            all.Add(story.Name, 390, Engine.Safari);
        }

        return all;
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-002")]
    [MemberData(nameof(Openings))]
    public async Task WithoutAnyOfItsPicturesNothingOnAPageMoves(string name, int width, Engine engine)
    {
        AssertNone((await FindingsOfAsync(name, width, engine)).Moved);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-002")]
    [MemberData(nameof(Openings))]
    public async Task WithoutAnyOfItsPicturesAPageSaysTheirWordsAndEachFitsInItsRoom(string name, int width, Engine engine)
    {
        var found = await FindingsOfAsync(name, width, engine);

        AssertNone(found.Silent.Select(part => $"nothing is said for {part}"));
        AssertNone(found.Wrong.Where(each => !each.StartsWith("a picture is missing: ", StringComparison.Ordinal)));
    }

    private Task<Findings> FindingsOfAsync(string name, int width, Engine engine)
    {
        return pages.FindingsOfAsync(new Visit(new Opening(name, width, engine), LosesItsPictures: true));
    }

    private static void AssertNone(IEnumerable<string> problems)
    {
        var all = string.Join("\n  - ", problems);
        Assert.True(all.Length == 0, all);
    }
}
