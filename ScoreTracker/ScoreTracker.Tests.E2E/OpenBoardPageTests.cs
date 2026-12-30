using System.Text.RegularExpressions;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Http;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class OpenBoardPageTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string LastWeek = "/WeeklyCharts?week=2026-11-23";

    private static readonly DateTimeOffset LastRotation = new(2026, 11, 23, 5, 0, 6, TimeSpan.Zero);
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private readonly HttpClient _visitor = fixture.NewVisitor(MixEnum.Phoenix);
    private Guid _player;
    private Guid _napalm;
    private Guid _conflict;
    private IReadOnlyList<Guid> _others = [];

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        _napalm = await fixture.Seed.SeedPhoenixChartAsync("Napalm", 22, "Single");
        _conflict = await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Double");
        foreach (var chart in new[] { _napalm, _conflict }) await fixture.Seed.SeedWeeklyChartAsync(chart, DateTimeOffset.UtcNow.AddDays(3));
        _player = await fixture.Seed.SeedUserAsync("PLAYERONE");
        _others = await fixture.Seed.SeedUsersAsync(["PLAYER1", "PLAYER2"]);
        foreach (var player in _others) await fixture.Seed.SeedWeeklyEntryAsync(player, _napalm, 990_000);
    }

    public Task DisposeAsync()
    {
        _visitor.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-003")]
    [Trait("Verifies", "WEEKPAGE-009")]
    public async Task AFinishedWeekHasTheHeadAndTheListTheOldPageHas()
    {
        await FinishAWeekAsync();
        await fixture.Seed.SeedDailyStepAsync(_conflict, DateTimeOffset.UtcNow.AddHours(5));
        var before = await _visitor.GetStringAsync(LastWeek);

        await ShowTheNewPageAsync();
        var after = await _visitor.GetStringAsync(LastWeek);

        Assert.Equal(HeadOf(before), HeadOf(after));
        Assert.Contains(HeadOf(after), line => line.Contains("og:image", StringComparison.Ordinal));
        Assert.Contains(HeadOf(after), line => line.Contains("application/ld+json", StringComparison.Ordinal) && line.Contains("Napalm", StringComparison.Ordinal) && !line.Contains("Conflict", StringComparison.Ordinal));
        Assert.Equal(3, RowsOfTheWeek(after));
        Assert.DoesNotContain("data-key=\"daily\"", after);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-023")]
    public async Task SomebodyWhoDeletesTheirEntriesIsGoneFromAFinishedWeekThatWasInMemory()
    {
        await FinishAWeekAsync();
        await ShowTheNewPageAsync();
        Assert.Contains("PLAYER1<", await _visitor.GetStringAsync(LastWeek));
        await using var scope = fixture.Site.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new ContributionsDeletionRequestedEvent(_others[0], ContributionDeletionItems.WeeklyAndDailyStep));

        for (var i = 0; i < 100 && (await _visitor.GetStringAsync(LastWeek)).Contains("PLAYER1<", StringComparison.Ordinal); i++) await Task.Delay(200);
        var after = await _visitor.GetStringAsync(LastWeek);
        Assert.DoesNotContain("PLAYER1<", after);
        Assert.Equal(2, RowsOfTheWeek(after));
    }

    private static int RowsOfTheWeek(string html) => Regex.Count(html.Split("class=\"wk-month\"")[0], "<li class=\"row", RegexOptions.None, AMoment);

    private async Task FinishAWeekAsync()
    {
        foreach (var (player, score) in new[] { (_others[0], 990_000), (_player, 980_000), (_others[1], 970_000) }) await fixture.Seed.SeedFinishedWeeklyEntryAsync(player, _napalm, LastRotation, score);
    }

    private static string[] HeadOf(string html)
    {
        return Regex.Matches(html, "<title>[^<]*|<meta [^>]*>|<link rel=\"canonical\"[^>]*>|<script type=\"application/ld\\+json\">.*?</script>", RegexOptions.None, AMoment).Select(found => found.Value).ToArray();
    }

    private Task ShowTheNewPageAsync() => fixture.Seed.SeedToggleAsync("OpenBoard", "Live");
}
