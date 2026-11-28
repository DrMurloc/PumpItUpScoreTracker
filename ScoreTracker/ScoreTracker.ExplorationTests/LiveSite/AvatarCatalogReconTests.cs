using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;
using Xunit.Abstractions;

namespace ScoreTracker.ExplorationTests.LiveSite;

[ExcludeFromCodeCoverage]
public sealed class AvatarCatalogReconTests : IClassFixture<PiuGameSessionFixture>
{
    private readonly PiuGameSessionFixture _fixture;
    private readonly ITestOutputHelper _output;

    public AvatarCatalogReconTests(PiuGameSessionFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    private static readonly Regex AvatarFileRegex =
        new(@"avatar_img2?\/(?<file>[A-Za-z0-9_\-]+\.[A-Za-z]{3,4})", RegexOptions.Compiled);

    [LiveSiteFact]
    public async Task Phoenix_avatar_page_shape()
    {
        await Probe(MixEnum.Phoenix, await _fixture.GetAuthenticatedClient(CancellationToken.None));
    }

    [LiveSiteFact]
    public async Task Phoenix2_avatar_page_shape()
    {
        await Probe(MixEnum.Phoenix2, await _fixture.GetAuthenticatedPhoenix2Client(CancellationToken.None));
    }

    private async Task Probe(MixEnum mix, HttpClient client)
    {
        var host = mix == MixEnum.Phoenix ? "https://phoenix.piugame.com" : "https://piugame.com";
        var found = false;

        foreach (var path in new[] { "/my_page/avatar.php", "/my_page/avatar_shop.php" })
        {
            string html;
            try
            {
                var response = await client.GetAsync(host + path, CancellationToken.None);
                html = await response.Content.ReadAsStringAsync(CancellationToken.None);
                _output.WriteLine($"=== {mix} {path} -> {(int)response.StatusCode} ({html.Length} chars)");
            }
            catch (Exception ex)
            {
                _output.WriteLine($"=== {mix} {path} -> threw {ex.GetType().Name}: {ex.Message}");
                continue;
            }

            if (html.Length < 20000)
            {
                _output.WriteLine("    (too small to be the catalog — login bounce or 404)");
                continue;
            }

            found = true;
            var files = AvatarFileRegex.Matches(html).Select(m => m.Groups["file"].Value).Distinct().ToArray();
            var names = Regex.Matches(html, @"<li class=""[^""]*"" data-name=""(?<name>[^""]*)""")
                .Select(m => m.Groups["name"].Value).ToArray();
            _output.WriteLine($"    distinct avatar files: {files.Length}");
            _output.WriteLine($"    data-name entries:     {names.Length}");
            _output.WriteLine($"    names listed twice:    " +
                              string.Join(", ", names.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key)));
            _output.WriteLine($"    case-only collisions:  " +
                              string.Join(", ", names.GroupBy(n => n.ToLowerInvariant())
                                  .Where(g => g.Select(x => x).Distinct().Count() > 1)
                                  .SelectMany(g => g.Distinct())));
            foreach (var n in names.Take(8)) _output.WriteLine($"      {n}");

            var dump = Path.Combine(Path.GetTempPath(), $"avatarpage_{mix}.html");
            await File.WriteAllTextAsync(dump, html, CancellationToken.None);
            _output.WriteLine($"    saved: {dump}");
        }

        Assert.True(found,
            $"No {mix} avatar page answered with a catalog-sized body. Either the session did not " +
            "hold, or the page moved again — probe for its new name before assuming the catalog shrank.");
    }

    [LiveSiteFact]
    public async Task Xx_avatar_shop_shape()
    {
        using var client = new HttpClient();
        var response = await client.GetAsync("https://xx.piugame.com/piu.xx/itemshop/xx_avatarshop.php",
            CancellationToken.None);
        var html = await response.Content.ReadAsStringAsync(CancellationToken.None);
        _output.WriteLine($"XX shop -> {(int)response.StatusCode} ({html.Length} chars)");
        _output.WriteLine(html.Contains("Use after log in")
            ? "Login-gated listing, as expected — the catalog comes from a saved signed-in copy."
            : "Anonymous read worked; the listing can be parsed straight from here.");

        var probe = await client.GetAsync("https://xx.piugame.com/piu.xx/piu.avatar/070.png",
            CancellationToken.None);
        _output.WriteLine($"XX avatar 070.png -> {(int)probe.StatusCode} " +
                          $"({probe.Content.Headers.ContentLength} bytes, {probe.Content.Headers.ContentType})");
        Assert.Equal(System.Net.HttpStatusCode.OK, probe.StatusCode);
    }
}
