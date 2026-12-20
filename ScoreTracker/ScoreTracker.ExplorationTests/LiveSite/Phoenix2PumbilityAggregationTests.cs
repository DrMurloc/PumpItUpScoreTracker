using ScoreTracker.OfficialMirror.Infrastructure.Apis.Dtos;
using ScoreTracker.SharedKernel.Enums;
using Xunit.Abstractions;

namespace ScoreTracker.ExplorationTests.LiveSite;

[ExcludeFromCodeCoverage]
public sealed class Phoenix2PumbilityAggregationTests : IClassFixture<PiuGameSessionFixture>
{
    private const int PagesPerTab = 6;

    private const double Slack = 2.0;

    private readonly PiuGameSessionFixture _fixture;
    private readonly ITestOutputHelper _output;

    public Phoenix2PumbilityAggregationTests(PiuGameSessionFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    [LiveSiteFact]
    public async Task OverallPumbilityIsAMergedTop50NotTwoPoolsSummed()
    {
        var ct = CancellationToken.None;
        var (client, sid) = await _fixture.Api.GetSessionId(MixEnum.Phoenix2,
            PiuGameSessionFixture.Username!, PiuGameSessionFixture.Password!, ct);
        Assert.False(string.IsNullOrWhiteSpace(sid), "Phoenix 2 login produced no session id.");

        var all = await CrawlTab(client, null, ct);
        var singles = await CrawlTab(client, ChartType.Single, ct);
        var doubles = await CrawlTab(client, ChartType.Double, ct);
        Assert.NotEmpty(all);
        Assert.NotEmpty(singles);
        Assert.NotEmpty(doubles);

        var dual = (from a in all
                    where singles.TryGetValue(a.Key, out _) && doubles.TryGetValue(a.Key, out _)
                    let s = singles[a.Key]
                    let d = doubles[a.Key]
                    where s > 0 && d > 0
                    select (Name: a.Key, All: a.Value, S: s, D: d)).ToList();
        Assert.True(dual.Count >= 5,
            $"Too few dual-type players matched across tabs ({dual.Count}) to judge the aggregation.");

        var violations = dual.Where(r => r.All < Math.Max(r.S, r.D) - Slack || r.All > r.S + r.D + Slack).ToList();
        Assert.True(violations.Count == 0,
            "Found players whose All PUMBILITY is outside [max(S,D), S+D] — not a merged top-50: " +
            string.Join(", ", violations.Take(5).Select(r => $"{r.Name} All={r.All:N0} S={r.S:N0} D={r.D:N0}")));

        var strictlyBelowSum = dual.Count(r => r.All < r.S + r.D - Slack);
        _output.WriteLine($"dual players: {dual.Count}; strictly below S+D (merged signature): {strictlyBelowSum}");
        Assert.True(strictlyBelowSum > 0,
            "Every dual-type player had All == S+D — that is the two-pool sum, not a merged top-50.");
    }

    private async Task<Dictionary<string, double>> CrawlTab(HttpClient client, ChartType? type, CancellationToken ct)
    {
        var map = new Dictionary<string, double>();
        for (var page = 1; page <= PagesPerTab; page++)
        {
            var result = await _fixture.Api.GetPumbilityRankings(MixEnum.Phoenix2, type, page, client, ct);
            foreach (var e in result.Entries)
            {
                var key = e.ProfileName.Trim();
                if (!string.IsNullOrEmpty(key) && !map.ContainsKey(key)) map[key] = e.Pumbility;
            }

            if (result.IsEnd || result.Entries.Length == 0) break;
            await Task.Delay(300, ct);
        }

        return map;
    }
}
