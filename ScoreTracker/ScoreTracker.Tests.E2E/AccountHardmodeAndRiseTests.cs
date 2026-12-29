using MediatR;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Components.Account.Settings;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class AccountHardmodeAndRiseTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Evening = new(2026, 12, 20, 19, 0, 0, TimeSpan.Zero);

    private Guid _player;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.AccountPage), nameof(FeatureState.Live));
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        await fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, _player, 17_738);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task ANightAsync(int plays)
    {
        var session = Guid.NewGuid();
        for (var at = 0; at < plays; at++)
        {
            var chart = await fixture.Seed.SeedPhoenix2ChartAsync($"Song {at}", 20 + at % 4, "Double");
            await fixture.Seed.SeedJournalRowAsync(_player, chart, Evening.AddMinutes(4 * at), 980_000 + at, "Talented Game", false, session, "officialImport", MixEnum.Phoenix2);
            if (at < 2) await fixture.Seed.SeedHighlightAsync(_player, chart, session, Evening.AddMinutes(4 * at), (int)HighlightFlags.HardmodeTop50, 20 + at % 4, hardmodeRank: at + 3, mix: MixEnum.Phoenix2);
        }

        await fixture.Seed.SeedMilestoneAsync(_player, session, Evening, nameof(MilestoneKind.PumbilityGain), 17_712, 17_738, mix: MixEnum.Phoenix2);
        await fixture.Seed.SeedMilestoneAsync(_player, session, Evening, nameof(MilestoneKind.HardmodePumbilityGain), 9_312, 9_480, detail: "48|1200", mix: MixEnum.Phoenix2);
        var onRise = await fixture.Seed.SeedRiseChartAsync("Later on RISE", 20, "Single");
        await fixture.Seed.SeedJournalRowAsync(_player, onRise, Evening.AddDays(3), 990_000, null, false, Guid.NewGuid(), "officialImport", MixEnum.Rise);
    }

    private async Task AFolderWithRiseSongsAsync()
    {
        foreach (var (song, channel) in new[] { ("Amor Fati", Channel.Original), ("Cleaner", Channel.Original), ("Skybound", Channel.RiseVol1), ("The Last Stand", Channel.RiseVol1) })
            await fixture.Seed.SeedSongChannelAsync(await fixture.Seed.SeedPhoenix2ChartAsync(song, 21, "Single"), MixIds.For(MixEnum.Phoenix2), channel.ToString());
    }

    private async Task<IReadOnlyList<string>> StatementsAsync(Func<IServiceProvider, Task> reads)
    {
        using var visit = fixture.Site.CreateScope();
        visit.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(new User(_player, "NIGHTJAR", true, null, new Uri("https://e2e-files.invalid/avatar.png"), null));
        return await fixture.Statements.During(() => reads(visit.ServiceProvider));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-022")]
    [Trait("Verifies", "ACCOUNT-007")]
    [Trait("Verifies", "ACCOUNT-018")]
    [InlineData(3)]
    [InlineData(40)]
    public async Task HardmodeOpensWithTwelveStatementsAtMostAndRiseSongsWithTwoHoweverLongTheNight(int plays)
    {
        await ANightAsync(plays);
        await AFolderWithRiseSongsAsync();
        await StatementsAsync(site => site.GetRequiredService<IMediator>().Send(new GetChartsQuery(MixEnum.Phoenix2)));
        SessionShown night = null!;
        RiseFolder? folder = null;

        var hardmode = await StatementsAsync(HardmodeAsync);
        var rise = await StatementsAsync(RiseAsync);
        var (hardmodeAgain, riseAgain) = (await StatementsAsync(HardmodeAsync), await StatementsAsync(RiseAsync));

        Assert.Equal((false, plays, 3), (night.IsExample, night.Session.Scores.Count, night.ScoresWith(true).Count));
        Assert.Equal((21, 2), (folder!.Level, folder.LeftOut));
        Assert.True((hardmode.Count, hardmodeAgain.Count, rise.Count, riseAgain.Count) == (12, 9, 2, 0), $"{hardmode.Count}, {hardmodeAgain.Count}, {rise.Count} and {riseAgain.Count} statements:{Environment.NewLine}{string.Join(Environment.NewLine, hardmodeAgain)}");

        async Task HardmodeAsync(IServiceProvider site) => night = await SessionShown.LatestAsync(_player, site.GetRequiredService<SessionBreakdownBuilder>(), site.GetRequiredService<IMediator>());

        async Task RiseAsync(IServiceProvider site) => folder = await RiseFolder.NearestAsync(_player, site.GetRequiredService<IMediator>());
    }
}
