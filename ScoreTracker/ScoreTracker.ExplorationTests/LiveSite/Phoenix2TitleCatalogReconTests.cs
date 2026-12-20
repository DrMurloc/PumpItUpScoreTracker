using System.Net;
using System.Text.RegularExpressions;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using Xunit.Abstractions;

namespace ScoreTracker.ExplorationTests.LiveSite;

[ExcludeFromCodeCoverage]
public sealed class Phoenix2TitleCatalogReconTests : IClassFixture<PiuGameSessionFixture>
{
    private readonly PiuGameSessionFixture _fixture;
    private readonly ITestOutputHelper _output;

    public Phoenix2TitleCatalogReconTests(PiuGameSessionFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    [LiveSiteFact]
    public async Task Our_catalog_covers_every_live_title_except_the_legacy_ports()
    {
        var client = await _fixture.GetAuthenticatedPhoenix2Client(CancellationToken.None);
        var account = await _fixture.Api.GetAccountData(MixEnum.Phoenix2, client, CancellationToken.None);

        Assert.NotEqual("INVALID", account.AccountName.ToString());
        Assert.NotEmpty(account.TitleEntries);

        var ours = Phoenix2TitleList.BuildList().Select(t => (string)t.Name).ToHashSet();

        var siteAll = account.TitleEntries
            .Select(t => t.Name.Trim())
            .Where(n => !string.IsNullOrEmpty(n))
            .ToArray();
        var legacy = siteAll.Where(IsLegacy).Distinct().OrderBy(n => n).ToArray();
        var site = siteAll.Where(n => !IsLegacy(n)).Distinct().ToArray();

        var missingAll = site.Where(n => !ours.Contains(n)).ToArray();
        var masked = missingAll.Where(IsMasked).OrderBy(n => n.Length).ToArray();
        var missing = missingAll.Where(n => !IsMasked(n)).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        var stale = ours.Where(n => !site.Contains(n)).OrderBy(n => n, StringComparer.Ordinal).ToArray();

        _output.WriteLine($"Ours: {ours.Count}  |  Site non-Legacy: {site.Length}  |  [Legacy] skipped: {legacy.Length}");
        _output.WriteLine("");
        var raw = await client.GetStringAsync("https://piugame.com/my_page/title.php", CancellationToken.None);
        var details = ExtractDetails(raw);
        string Req(string n) => details.TryGetValue(n, out var v) ? v.Requirement : "";

        var crossVersion = missing.Where(n => IsCrossVersionPort(Req(n))).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        var actionable = missing
            .Where(n => !IsCrossVersionPort(Req(n)) && !IsKnownDedup(n))
            .OrderBy(n => n, StringComparer.Ordinal).ToArray();

        _output.WriteLine($"ACTIONABLE — genuinely new, earnable, unmodeled ({actionable.Length}):");
        foreach (var n in actionable)
            _output.WriteLine($"    {n}  [{(details.TryGetValue(n, out var d) ? d.Col : "?")}]  ->  {Req(n)}");
        _output.WriteLine("");
        _output.WriteLine($"Cross-version auto-grants, excluded like [Legacy] ({crossVersion.Length}):");
        foreach (var n in crossVersion)
            _output.WriteLine($"    {n}  ->  {Req(n)}");
        _output.WriteLine("");
        _output.WriteLine($"Masked tiers the account hasn't revealed ({masked.Length}) — the PUMBILITY gems:");
        foreach (var n in masked) _output.WriteLine($"    {n}  (len {n.Length})");
        _output.WriteLine("");
        _output.WriteLine($"OURS not on the live page — masked/deduped/renamed, review ({stale.Length}):");
        foreach (var n in stale) _output.WriteLine($"    {n}");
        _output.WriteLine("");
        _output.WriteLine($"[Legacy] ports on the live page, excluded ({legacy.Length}):");
        foreach (var n in legacy) _output.WriteLine($"    {n}");

        Assert.True(actionable.Length == 0,
            $"Live title.php has {actionable.Length} new earnable title(s) to model: " +
            string.Join(" · ", actionable.Select(n => $"{n} ({Req(n)})")));
    }

    private static Dictionary<string, (string Col, string Requirement)> ExtractDetails(string html)
    {
        var result = new Dictionary<string, (string, string)>();
        var scope = Regex.Match(html, "(?s)data_titleList2.*?</ul>");
        var body = scope.Success ? scope.Value : html;
        foreach (Match li in Regex.Matches(body, "(?s)<li[^>]*\\bdata-name=\"([^\"]*)\"[^>]*>(.*?)</li>"))
        {
            var name = WebUtility.HtmlDecode(li.Groups[1].Value).Trim();
            if (result.ContainsKey(name)) continue;
            var inner = li.Groups[2].Value;
            var col = Regex.Match(inner, "class=\"t1[^\"]*\\b(col\\d+)").Groups[1].Value;
            var req = Regex.Match(inner, "(?s)t3\\b.*?<i class=\"txt\">(.*?)</i>").Groups[1].Value;
            result[name] = (col, WebUtility.HtmlDecode(req).Trim());
        }

        return result;
    }

    private static bool IsMasked(string name) => name.Length > 0 && name.All(c => c == '?');

    private static bool IsCrossVersionPort(string requirement) =>
        requirement.Contains("Phoenix Version title", StringComparison.OrdinalIgnoreCase);

    private static bool IsKnownDedup(string name) =>
        string.Equals(name, "LOVERS", StringComparison.Ordinal);

    private static bool IsLegacy(string name) =>
        name.StartsWith("[Legacy]", StringComparison.OrdinalIgnoreCase) ||
        name.StartsWith("Legacy ", StringComparison.OrdinalIgnoreCase);
}
