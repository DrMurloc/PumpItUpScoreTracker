using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;
using Xunit.Abstractions;

namespace ScoreTracker.ExplorationTests.LiveSite;

[ExcludeFromCodeCoverage]
public sealed class UnmatchedSongNameReconTests : IClassFixture<PiuGameSessionFixture>
{
    private const int AtOnce = 4;

    private readonly PiuGameSessionFixture _fixture;
    private readonly ConcurrentDictionary<string, string> _names = new();
    private readonly ITestOutputHelper _output;

    public UnmatchedSongNameReconTests(PiuGameSessionFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    [LiveSiteFact]
    public async Task Phoenix_2_best_list_shows_its_unusual_spellings()
    {
        await BestList(MixEnum.Phoenix2, "https://piugame.com",
            await _fixture.GetAuthenticatedPhoenix2Client(CancellationToken.None));
    }

    [LiveSiteFact]
    public async Task Phoenix_best_list_shows_its_unusual_spellings()
    {
        await BestList(MixEnum.Phoenix, "https://phoenix.piugame.com",
            await _fixture.GetAuthenticatedClient(CancellationToken.None));
    }

    private async Task BestList(MixEnum mix, string baseUrl, HttpClient client)
    {
        using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(55));
        var ct = budget.Token;
        try
        {
            var lastPage = (await _fixture.Api.GetBestScores(mix, client, 1, ct)).MaxPage;
            _output.WriteLine($"{mix}: last page {lastPage}");
            await Pages(Enumerable.Range(1, Math.Max(lastPage, 30)), async page => Keep($"{mix} best",
                await client.GetStringAsync($"{baseUrl}/my_page/my_best_score.php?&&page={page}", ct),
                @"class=""song_name[^""]*"">(?:\s*<i[^>]*></i>)?\s*<p[^>]*>(.*?)</p>"), ct);
        }
        catch (OperationCanceledException)
        {
            _output.WriteLine("Stopped at the time budget; what was read so far follows.");
        }

        foreach (var raw in _names.Values.Order(StringComparer.Ordinal))
            if (raw.Any(c => c is < ' ' or > '~' or '<' or '&'))
                _output.WriteLine(JsonSerializer.Serialize(raw));
        _output.WriteLine($"{_names.Count} spellings");

        Assert.NotEmpty(_names);
    }

    private static Task Pages(IEnumerable<int> pages, Func<int, Task> read, CancellationToken ct)
    {
        return Parallel.ForEachAsync(pages,
            new ParallelOptions { MaxDegreeOfParallelism = AtOnce, CancellationToken = ct },
            async (page, _) => await read(page));
    }

    private void Keep(string where, string html, string pattern)
    {
        foreach (Match match in Regex.Matches(html, pattern, RegexOptions.Singleline))
            _names.TryAdd($"{where}: {match.Groups[1].Value.Trim()}", match.Groups[1].Value);
    }
}
