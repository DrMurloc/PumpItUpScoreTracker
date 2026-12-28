using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Support;

public static class PagePlaces
{
    private const double AQuarterOfAPixel = .25;

    public sealed record Place
    {
        public string Part { get; set; } = "";

        public double[] Box { get; set; } = [];

        public bool IsWhere(Place other) => Part == other.Part && Box.Zip(other.Box).All(side => Math.Abs(side.First - side.Second) < AQuarterOfAPixel);

        public override string ToString() => $"{Part} at {string.Join(' ', Box.Select(side => side.ToString("0.0")))}";
    }

    public static async Task StandsStillAsync(IPage page, string itsLastPart)
    {
        await Assertions.Expect(page.Locator(itsLastPart)).ToBeAttachedAsync();
        await page.WaitForFunctionAsync("""
            () => [...document.querySelectorAll('link[rel=stylesheet]')].every(link => link.sheet) && document.fonts.size > 0 && [...document.fonts].every(face => face.status !== 'loading') && !document.getAnimations().some(one => one instanceof CSSTransition) && [...document.querySelectorAll('.piu-skyline .plot')].every(plot => plot.style.getPropertyValue('--tall'))
            """);
    }

    public static Task<Place[]> OfEverythingInAsync(IPage page, string within, string except) => page.EvaluateAsync<Place[]>("""
        ([within, except]) => [...document.querySelectorAll(`${within} *`)].filter(part => part.checkVisibility() && !part.closest(except)).map(part => {
          const { x, y, width, height } = part.getBoundingClientRect();
          return { Part: part.getAttribute('class') ?? '', Box: [x, y, width, height] };
        })
        """, new[] { within, except });

    public static void NothingMoved(IReadOnlyList<Place> before, IReadOnlyList<Place> after)
    {
        var moved = before.Zip(after).Where(pair => !pair.First.IsWhere(pair.Second)).Select(pair => $"{pair.First}, then {pair.Second}").Take(5).ToArray();
        Assert.True(moved.Length == 0, string.Join(Environment.NewLine, moved));
        Assert.Equal(before.Count, after.Count);
    }
}
