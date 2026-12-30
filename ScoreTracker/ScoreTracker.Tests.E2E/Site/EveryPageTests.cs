using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Site;

[Collection("E2E")]
[TestCaseOrderer("ScoreTracker.Tests.E2E.Site.SelectedVisits", "ScoreTracker.Tests.E2E")]
public sealed class EveryPageTests(EveryPage pages) : IClassFixture<EveryPage>
{
    private const int NotLong = 5_000;

    private static readonly string[] Loaders = ["patience-card", "mud-progress-linear mud-progress-indeterminate", "mud-progress-circular", "mud-skeleton", "title-skeleton", "piu-patience", "piu-skel"];

    public static TheoryData<string, Who> Visits()
    {
        var all = new TheoryData<string, Who>();
        foreach (var page in Addresses.All)
        foreach (var who in Enum.GetValues<Who>())
            all.Add(page, who);
        return all;
    }

    [Theory]
    [MemberData(nameof(Visits))]
    public async Task APageOpensAndNothingOnItIsBroken(string page, Who who)
    {
        var visit = new Visit(page, who);

        var wrong = await pages.FindingsOfAsync(visit);

        var said = $"{visit}:{string.Concat(wrong.Select(each => $"\n  - {each}"))}";
        if (Addresses.ArrivalOf(visit).Known is not { } known) Assert.True(wrong.Count == 0, said);
        else Assert.True(known.IsAllThatIs(wrong), $"{nameof(Addresses)} says what is wrong with it today, because {known.Because}: {string.Join(", ", known.Wrong)}. That is over, or there is more. {said}");
    }

    [Fact]
    public async Task WhatIsBrokenIsNamed()
    {
        var charts = new Visit("/Charts", Who.SomebodySignedOutOnAPhone);

        AssertNames(await LookAtAsync(charts, """
            console.error('Half a page');
            setTimeout(() => { throw new Error('Tripped'); });
            await fetch('/js/gone.js');
            document.getElementById('blazor-error-ui').style.display = 'block';
            document.querySelector('main').insertAdjacentHTML('beforeend', '<div class="dash-widget-error">Broke</div><p class="much-too-wide" style="min-width: 5000px">Wide</p><p class="much-too-wide"><b style="display: block; width: 6000px">Wide</b></p>');
            Promise.reject(new Error("Cannot send data if the connection is not in the 'Connected' State."));
            await new Promise(requestAnimationFrame);
            """), "the console says: Half a page", "a script failed: Uncaught Error: Tripped", "/js/gone.js answered 404", "it shows the error bar", "a widget on it broke", "<p.much-too-wide> sticks out of a phone", "<p.much-too-wide> > <b> sticks out of a phone");
        var stuck = string.Concat(Loaders.Select(loader => $"<div class=\"{loader}\">Compiling</div>"));
        AssertNames(await LookAtAsync(charts, $"document.querySelector('main').insertAdjacentHTML('beforeend', '{stuck}<div class=\"busy\" aria-busy=\"true\">Compiling</div>')"),
            Loaders.Append("busy").Select(loader => $"still loading: <div.{loader.Replace(' ', '.')}>").ToArray());
        AssertNames(await LookAtAsync(charts, "document.querySelector('main').replaceChildren()"), "there is nothing on it");
        AssertNames(await LookAtAsync(charts, "Promise.reject(new Error(\"The connection is not in the 'Connected' State.\"))"), "a script failed: Error: The connection is not");
        AssertNames(await pages.LookAtAsync(charts, new Arrival(), NotLong, before: page => page.RouteAsync("**/piu.*js", route => route.AbortAsync())), "never came: net::ERR_FAILED", "PIU is not defined");
        AssertNames(await LookAtAsync(new Visit("/{*NotFoundPath}", Who.SomebodySignedOutOnAPhone)), "it answered 404, and not 200");
        AssertNames(await LookAtAsync(new Visit("/Home", Who.SomebodySignedOutOnAPhone)), "it ended on /Login, and not on /Home");
    }

    [Fact]
    public async Task APageWhoseLivePartsNeverComeUpIsNamed()
    {
        var wrong = await pages.LookAtAsync(new Visit("/Charts", Who.SomebodySignedOutOnAPhone), new Arrival(), NotLong, before: page => page.RouteAsync("**/_blazor/**", route => route.AbortAsync()));

        Assert.Contains("its live connection never came up", wrong);
    }

    [Fact]
    public void AnAddressThatTakesAValueNobodyGaveItSaysWhatToDo()
    {
        var problem = Assert.Throws<InvalidOperationException>(() => Addresses.Of("/Flags/{Flag:guid}", new MadeUpSite(null!)));

        Assert.StartsWith("say what to put here: {Flag} of /Flags/{Flag}", problem.Message);
    }

    private Task<IReadOnlyList<string>> LookAtAsync(Visit visit, string script = "") => pages.LookAtAsync(visit, new Arrival(), after: page => page.EvaluateAsync($"async () => {{ {script} }}"));

    private static void AssertNames(IReadOnlyList<string> wrong, params string[] each)
    {
        Assert.All(each, one => Assert.Single(wrong, said => said.Contains(one, StringComparison.Ordinal)));
        Assert.Equal(each.Length, wrong.Count);
    }
}
