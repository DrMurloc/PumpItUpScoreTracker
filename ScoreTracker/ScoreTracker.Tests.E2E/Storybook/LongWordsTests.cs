namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class LongWordsTests(EveryPage pages) : IClassFixture<EveryPage>
{
    public static TheoryData<string, int, Engine> Openings()
    {
        var all = new TheoryData<string, int, Engine>();
        foreach (var page in new[] { "Climb", "Tries", "BuiltCard", "SessionCard", "ImportBar", "FilterField" })
        foreach (var (width, engine) in new[] { (390, Engine.Chrome), (390, Engine.Safari), (1280, Engine.Safari) })
            all.Add(page, width, engine);
        foreach (var page in new[] { "Board", "FactRows", "SectionHead" }) all.Add(page, 390, Engine.Safari);
        return all;
    }

    [Theory]
    [MemberData(nameof(Openings))]
    public async Task WordsHalfAsLongAgainStillFit(string page, int width, Engine engine)
    {
        var wrong = await pages.LookAtAsync(new Opening(page, width, engine), async opened =>
        {
            await opened.EvaluateAsync("document.querySelector('[data-hard=long]').click()");
            await opened.WaitForFunctionAsync("document.querySelector('#hard-btn b').textContent === '1'");
        });

        Assert.True(wrong.Count == 0, string.Join('\n', wrong));
    }
}
