using Microsoft.Playwright;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook;

[Collection("Storybook")]
public sealed class LostPicturesTests(StorybookFixture storybook, EveryPage pages) : IClassFixture<EveryPage>
{
    private const string Up = "() => !document.querySelector('.live[aria-busy]')";

    private const string LoadThem = """
                                    async () => {
                                      const all = [...document.querySelectorAll('main img')];
                                      for (const picture of all) picture.loading = 'eager';
                                      while (!all.every(picture => picture.complete && picture.naturalWidth)) await new Promise(requestAnimationFrame);
                                    }
                                    """;

    private const string LoseThem = """
                                    async () => {
                                      const all = [...document.querySelectorAll('main img')], shows = element => element.checkVisibility({ visibilityProperty: true });
                                      const wordsOf = picture => picture.closest('.piu-face, .piu-monogram') ?? picture.nextElementSibling;
                                      const drawn = all.filter(picture => shows(picture) || shows(wordsOf(picture)));
                                      for (const picture of all) { picture.loading = 'eager'; picture.src = 'data:,'; }
                                      while (!all.every(picture => 'lost' in picture.dataset && !picture.naturalWidth)) await new Promise(requestAnimationFrame);
                                      for (let frame = 0; frame < 3; frame++) await new Promise(requestAnimationFrame);
                                      const says = words => shows(words) && (words.textContent.trim() || words.ariaLabel || words.dataset.letter || words.dataset.letters || words.dataset.first);
                                      return drawn.filter(picture => shows(picture) || !says(wordsOf(picture)) && !picture.matches('.piu-art[data-kind=flag][alt=""]')).map(picture => picture.parentElement.outerHTML);
                                    }
                                    """;

    private const string WhereAllStands = """
                                          async () => {
                                            await document.fonts.ready; await new Promise(requestAnimationFrame);
                                            return [...document.querySelectorAll('main *')].filter(part => part.checkVisibility() && !part.closest('svg *, img, [data-instead], [data-counts-pictures]')).map(part => {
                                              const { x, y, width, height } = part.getBoundingClientRect(), under = part.closest('section')?.id ?? 'the top';
                                              return `${part.cloneNode(false).outerHTML.slice(0, 90)} under ${under}: ${[x, y + scrollY, width, height].map(each => each.toFixed(1)).join(', ')}`;
                                            });
                                          }
                                          """;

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
        var page = await storybook.OpenAsync($"/Components/{name}", width, engine);
        await page.AddStyleTagAsync(new PageAddStyleTagOptions { Content = "*, *::before, *::after { transition: none !important; animation: none !important }" });
        await page.WaitForFunctionAsync(Up);
        await page.EvaluateAsync(LoadThem);
        var before = await page.EvaluateAsync<string[]>(WhereAllStands);

        await page.EvaluateAsync(LoseThem);

        var after = await page.EvaluateAsync<string[]>(WhereAllStands);
        AssertNone(before.Except(after).Select(part => $"was {part}").Concat(after.Except(before).Select(part => $"is  {part}")));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-002")]
    [MemberData(nameof(Openings))]
    public async Task WithoutAnyOfItsPicturesAPageSaysTheirWordsAndEachFitsInItsRoom(string name, int width, Engine engine)
    {
        string[] silent = [];

        var wrong = await pages.LookAtAsync(new Opening(name, width, engine), async page =>
        {
            await page.WaitForFunctionAsync(Up);
            silent = await page.EvaluateAsync<string[]>(LoseThem);
        });

        AssertNone(silent.Select(part => $"nothing is said for {part}"));
        AssertNone(wrong.Where(each => !each.StartsWith("a picture is missing: ", StringComparison.Ordinal)));
    }

    private static void AssertNone(IEnumerable<string> problems)
    {
        var all = string.Join("\n  - ", problems);
        Assert.True(all.Length == 0, all);
    }
}
