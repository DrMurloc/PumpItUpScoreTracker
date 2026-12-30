using MediatR;
using Microsoft.EntityFrameworkCore;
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

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class AccountStatementsTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Evening = new(2026, 12, 20, 19, 0, 0, TimeSpan.Zero);

    private User _me = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        _me = new User(await fixture.Seed.SeedUserAsync("NIGHTJAR"), "NIGHTJAR", true, null, new Uri("https://e2e-files.invalid/avatar.png"), null);
        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.Phoenix2 }) await fixture.Seed.SeedRatingsAsync(mix, _me.Id, 17_738);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<IReadOnlyList<string>> StatementsAsync(Func<IServiceProvider, IMediator, Task> reads)
    {
        using var visit = fixture.Site.CreateScope();
        visit.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(_me);
        return await fixture.Statements.During(() => reads(visit.ServiceProvider, visit.ServiceProvider.GetRequiredService<IMediator>()));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-022")]
    public async Task TheListTakesTwelveHoweverManyToolsReadThePlayer()
    {
        await fixture.Seed.SeedPhoenix2ChartAsync("Conflict", 20, "Single");
        await fixture.Seed.SeedToolsReadingEverybodyAsync(_me.Id, "Arrow Count", "Chart Digger", "Combo Coach", "Set Planner");
        AccountAnswers answers = null!;
        await StatementsAsync((_, mediator) => AccountAnswers.ReadAsync(_me, MixEnum.Phoenix2, mediator));

        var statements = await StatementsAsync(async (_, mediator) => answers = await AccountAnswers.ReadAsync(_me, MixEnum.Phoenix2, mediator));

        Assert.Equal(new[] { "Arrow Count", "Chart Digger", "Combo Coach", "Set Planner" }, answers.Tools.Select(tool => tool.Name));
        AssertTook([12], statements);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-022")]
    public async Task TheFiguresOfThreeMixesTakeThirteenAndCountingAgainSeven()
    {
        foreach (var (mix, level) in new[] { (MixEnum.Phoenix, 20), (MixEnum.Phoenix2, 21) })
        foreach (var isBroken in new[] { false, true })
            await SqlAsync($"INSERT scores.PhoenixRecord (Id, UserId, ChartId, MixId, RecordedDate, Score, IsBroken, Source) VALUES (NEWID(), {_me.Id}, {await fixture.Seed.SeedChartOnAsync(mix, $"Conflict {level} {isBroken}", level, "Single")}, {MixIds.For(mix)}, SYSDATETIMEOFFSET(), 950000, {isBroken}, {ScoreTracker.Domain.Records.ScoreJournalEntry.OfficialImportSource})");
        await SqlAsync($"INSERT scores.BestAttempt (Id, UserId, ChartId, RecordedDate, LetterGrade, IsBroken, Score, MixId) VALUES (NEWID(), {_me.Id}, {await fixture.Seed.SeedXXChartAsync("Hi Bi", 18, "Single")}, SYSDATETIMEOFFSET(), 'S', 0, 990000, {MixIds.For(MixEnum.XX)})");
        await SqlAsync($"UPDATE scores.PlayerStats SET ClearCount = 21 WHERE UserId = {_me.Id}");
        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.Phoenix2 }) await StatementsAsync((_, mediator) => mediator.Send(new GetChartsQuery(mix, IncludeGhosts: true)));
        KeptScores kept = null!;

        var first = await StatementsAsync(async (_, mediator) => kept = await KeptScores.ReadAsync(_me.Id, mediator));
        var again = await StatementsAsync(async (_, mediator) => kept = await kept.CountAgainAsync(_me.Id, mediator));

        Assert.Equal(new[] { MixEnum.XX, MixEnum.Phoenix, MixEnum.Phoenix2 }, kept.Mixes.Select(mix => mix.Mix).Order());
        AssertTook([13, 7], first, again);
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-022")]
    [Trait("Verifies", "ACCOUNT-007")]
    [Trait("Verifies", "ACCOUNT-018")]
    [InlineData(3)]
    [InlineData(12)]
    public async Task HardmodeTakesTwelveAndRiseSongsTwoHoweverLongTheNight(int plays)
    {
        await ANightAsync(plays);
        foreach (var (song, channel) in new[] { ("Amor Fati", Channel.Original), ("Cleaner", Channel.Original), ("Skybound", Channel.RiseVol1), ("The Last Stand", Channel.RiseVol1) })
            await fixture.Seed.SeedSongChannelAsync(await fixture.Seed.SeedPhoenix2ChartAsync(song, 21, "Single"), MixIds.For(MixEnum.Phoenix2), channel.ToString());
        await StatementsAsync((_, mediator) => mediator.Send(new GetChartsQuery(MixEnum.Phoenix2)));
        SessionShown night = null!;
        RiseFolder? folder = null;

        var (hardmode, rise) = (await StatementsAsync(HardmodeAsync), await StatementsAsync(RiseAsync));
        var (hardmodeAgain, riseAgain) = (await StatementsAsync(HardmodeAsync), await StatementsAsync(RiseAsync));

        Assert.Equal((false, plays, 3), (night.IsExample, night.Session.Scores.Count, night.ScoresWith(true).Count));
        Assert.Equal((21, 2), (folder!.Level, folder.LeftOut));
        AssertTook([12, 2, 9, 0], hardmode, rise, hardmodeAgain, riseAgain);

        async Task HardmodeAsync(IServiceProvider site, IMediator mediator) => night = await SessionShown.LatestAsync(_me.Id, site.GetRequiredService<SessionBreakdownBuilder>(), mediator);

        async Task RiseAsync(IServiceProvider site, IMediator mediator) => folder = await RiseFolder.NearestAsync(_me.Id, mediator);
    }

    private static void AssertTook(int[] expected, params IReadOnlyList<string>[] taken)
    {
        Assert.True(expected.SequenceEqual(taken.Select(statements => statements.Count)), string.Join(Environment.NewLine, taken.SelectMany((statements, at) => statements.Prepend($"{statements.Count} statements, not {expected[at]}:"))));
    }

    private async Task SqlAsync(FormattableString sql)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlInterpolatedAsync(sql);
    }

    private async Task ANightAsync(int plays)
    {
        var session = Guid.NewGuid();
        for (var at = 0; at < plays; at++)
        {
            var chart = await fixture.Seed.SeedPhoenix2ChartAsync($"Song {at}", 20 + at % 4, "Double");
            await fixture.Seed.SeedJournalRowAsync(_me.Id, chart, Evening.AddMinutes(4 * at), 980_000 + at, "Talented Game", false, session, "officialImport", MixEnum.Phoenix2);
            if (at < 2) await fixture.Seed.SeedHighlightAsync(_me.Id, chart, session, Evening.AddMinutes(4 * at), (int)HighlightFlags.HardmodeTop50, 20 + at % 4, hardmodeRank: at + 3, mix: MixEnum.Phoenix2);
        }

        await fixture.Seed.SeedMilestoneAsync(_me.Id, session, Evening, nameof(MilestoneKind.PumbilityGain), 17_712, 17_738, mix: MixEnum.Phoenix2);
        await fixture.Seed.SeedMilestoneAsync(_me.Id, session, Evening, nameof(MilestoneKind.HardmodePumbilityGain), 9_312, 9_480, detail: "48|1200", mix: MixEnum.Phoenix2);
        var onRise = await fixture.Seed.SeedRiseChartAsync("Later on RISE", 20, "Single");
        await fixture.Seed.SeedJournalRowAsync(_me.Id, onRise, Evening.AddDays(3), 990_000, null, false, Guid.NewGuid(), "officialImport", MixEnum.Rise);
    }
}
