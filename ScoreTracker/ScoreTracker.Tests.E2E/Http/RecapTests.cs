using System.Net;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class RecapTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private HttpClient _visitor = null!;
    private string _recap = "";

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync("Recap2026", "Live");
        var player = await fixture.Seed.SeedUserAsync("PLAYERONE");
        var lastSong = await fixture.Seed.SeedPhoenix2ChartAsync("Log In", 20, "Single");
        await fixture.Seed.SeedRecapAsync(player, $$"""
            {
              "facts": [],
              "cover": { "mixes": ["Phoenix2", "Phoenix"], "isOnKeyboard": false },
              "goodbye": { "passedCharts": 415, "lastSong": { "day": "2026-08-01", "chartId": "{{lastSong}}" } },
              "year": { "what": { "is": "TheRebuild", "wonBack": 199, "better": 66, "byDay": [] }, "players": { "TheRebuild": 103 }, "known": [] },
              "card": { "proofs": [{ "is": "PerfectGames", "charts": 3 }] }
            }
            """);
        _recap = $"/Player/{player}/Recap/2026";
        _visitor = fixture.NewVisitor();
    }

    public Task DisposeAsync()
    {
        _visitor.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "CURMIX-007")]
    [Trait("Verifies", "DECK-016")]
    [Trait("Verifies", "DECK-026")]
    [Trait("Verifies", "LANG-005")]
    [Trait("Verifies", "NAV-001")]
    [Trait("Verifies", "THEME-002")]
    public async Task ItArrivesWholeOutsideTheAppWithItsPictureWhateverTheMixInView()
    {
        using var answer = await _visitor.GetAsync(_recap);
        var page = await answer.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Contains("PLAYERONE &#xB7; PIU Scores 2026</title>", page.Replace("·", "&#xB7;"));
        Assert.Contains("<html lang=\"en-US\">", page);
        Assert.Contains("name=\"robots\" content=\"noindex\"", page);
        Assert.All(["PIU Scores presents", "Goodbye, Phoenix", "August 1", "Log In S20", ">415<"], words => Assert.Contains(words, page));
        Assert.All(["data-panel=\"bar\"", "data-panel=\"slots\"", "blazor.web.js", "--mix-", "googleapis"], ofTheApp => Assert.DoesNotContain(ofTheApp, page));
        Assert.False(answer.Headers.Contains("Set-Cookie"), "a recap writes no cookie");

        Assert.Contains($"<meta property=\"og:image\" content=\"https://piuscores.arroweclip.se{_recap}/Card.png?culture=en-US\"", page);
        using var picture = await _visitor.GetAsync($"{_recap}/Card.png?culture=en-US");
        Assert.Equal((HttpStatusCode.OK, "image/png"), (picture.StatusCode, picture.Content.Headers.ContentType?.MediaType));

        using var onAnotherMix = fixture.NewVisitor(MixEnum.Rise);
        Assert.Equal(page, await onAnotherMix.GetStringAsync(_recap));
    }

    [Fact]
    [Trait("Verifies", "DECK-030")]
    public async Task ItsScriptComesWithItAndGetsAPageBehindASlideAloneWhenItAsks()
    {
        var page = await _visitor.GetStringAsync(_recap);
        Assert.Contains("<script type=\"module\" src=\"/js/recap.js", page);
        Assert.Contains("<link rel=\"stylesheet\" href=\"/css/recap.css", page);
        Assert.Contains("<script type=\"text/html\" data-behind=\"sh-year\">", page);

        var behind = await _visitor.GetStringAsync($"{_recap}?behind=sh-year");
        Assert.StartsWith("<template data-behind=\"sh-year\">", behind.TrimStart());
        Assert.DoesNotContain("<html", behind);
    }
}
