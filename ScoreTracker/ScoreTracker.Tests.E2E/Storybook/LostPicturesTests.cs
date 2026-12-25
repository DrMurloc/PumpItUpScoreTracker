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
                                      const wordsOf = picture => picture.matches('.piu-titlebadge > .gem') ? picture.parentElement.querySelector('.name') ?? picture.nextElementSibling : picture.matches('.piu-tile > .art') ? picture.parentElement : picture.matches('.piu-chart > .cover > .art') ? picture.closest('.piu-chart').querySelector('.name') : picture.closest('.piu-face, .piu-monogram') ?? picture.nextElementSibling;
                                      const drawn = all.filter(picture => shows(picture) || shows(wordsOf(picture)));
                                      for (const picture of all) { picture.loading = 'eager'; picture.src = 'data:,'; }
                                      while (!all.every(picture => 'lost' in picture.dataset && !picture.naturalWidth)) await new Promise(requestAnimationFrame);
                                      for (let frame = 0; frame < 3; frame++) await new Promise(requestAnimationFrame);
                                      const says = words => shows(words) && (words.matches('.piu-tile') ? getComputedStyle(words, '::before').content.includes(words.dataset.name) : words.textContent.trim() || words.ariaLabel || words.dataset.letter || words.dataset.letters || words.dataset.first);
                                      return drawn.filter(picture => shows(picture) || !says(wordsOf(picture)) && !picture.matches('.piu-art[data-kind=flag][alt=""]')).map(picture => picture.parentElement.outerHTML);
                                    }
                                    """;

    private const string RememberWhereAllStands = """
                                                  async () => {
                                                    await document.fonts.ready; await new Promise(requestAnimationFrame);
                                                    const at = part => { if (!part.checkVisibility()) return null; const { x, y, width, height } = part.getBoundingClientRect(); return [x, y + scrollY, width, height]; };
                                                    const all = [...document.querySelectorAll('main *')].filter(part => !part.closest('svg *, img, [data-instead], [data-counts-pictures]')).map(part => [part, at(part)]);
                                                    const say = spot => spot?.map(each => each.toFixed(1)).join(', ') ?? 'nowhere', differs = (was, is) => !was !== !is || was?.some((each, side) => Math.abs(each - is[side]) > .1);
                                                    window.whatMoved = () => all.map(([part, was]) => [part, was, at(part)]).filter(([, was, is]) => differs(was, is))
                                                      .map(([part, was, is]) => `${part.cloneNode(false).outerHTML.slice(0, 90)} under ${part.closest('section')?.id ?? 'the top'}: was ${say(was)}, is ${say(is)}`);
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
        await page.AddStyleTagAsync(new PageAddStyleTagOptions { Content = "*, *::before, *::after { transition: none !important; animation: none !important; content-visibility: visible !important }" });
        await page.WaitForFunctionAsync(Up);
        await page.EvaluateAsync(LoadThem);
        await page.EvaluateAsync(RememberWhereAllStands);

        await page.EvaluateAsync(LoseThem);

        AssertNone(await page.EvaluateAsync<string[]>("() => window.whatMoved()"));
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
