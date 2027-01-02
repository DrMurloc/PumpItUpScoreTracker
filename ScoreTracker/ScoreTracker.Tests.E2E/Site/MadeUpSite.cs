using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.HomePage.Contracts.Commands;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services.HomeDashboard;

namespace ScoreTracker.Tests.E2E.Site;

public sealed class MadeUpSite(E2EAppFixture fixture)
{
    public const string Song = "Bbooooooooooooooooooooooooooooooooooooooooooooom";
    public const string Artist = "Somebody Who Made Songs And Their Steps Too";
    public const string Update = "1.01.0";
    public const string LongName = "LONGNAMELONGNAMELONGNAMELONGNAMELONGNAMELON";
    public const string RivalCode = "MADEUP42";
    public const string Community = "Nuestra comunidad de Pump It Up en Latinoamerica";

    public static readonly Guid CommunityCode = Guid.NewGuid();
    public static readonly Guid SettingsLink = Guid.NewGuid();
    public static readonly Guid Tool = Guid.NewGuid();
    public static readonly Guid ToolCode = Guid.NewGuid();
    public static readonly Guid Draw = Guid.NewGuid();

    private const MixEnum Mix = MixEnum.Phoenix2;
    private const string InternetPicture = "https://e2e-files.invalid/made-up.png";

    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private static readonly (string Song, int Level, string Type)[] Catalog =
    [
        (Song, 21, "Single"), ("Halloween Party ~Multiverse~ - SHORT CUT -", 21, "Single"), ("Stardream -Eurobeat Remix- - SHORT CUT -", 21, "Single"),
        ("Hyperion - SHORT CUT -", 21, "Single"), ("Phoenix Opening - SHORT CUT -", 22, "Double"), ("Conflict", 20, "Single"), ("Gargoyle", 21, "Double"),
        ("Napalm", 23, "Double"), ("Allegro Più Mosso", 19, "Single"), ("ALiVE", 18, "Single"), ("Bad Apple", 18, "Double"), ("See", 17, "Single"),
        ("Appassionata", 24, "Double"), ("Papasito", 3, "CoOp"), ("Moment Day", 10, "Single")
    ];

    private readonly List<Guid> _charts = [];
    private IReadOnlyList<Guid> _others = [];

    public Guid Owner { get; private set; }

    public Guid Player { get; private set; }

    public Guid Season { get; private set; }

    public Guid Board { get; private set; }

    public Guid Session { get; private set; }

    public Guid Tournament { get; private set; }

    public Guid Match { get; private set; }

    public Guid TournamentInvite { get; private set; }

    private E2ESeedData Seed => fixture.Seed;

    public async Task SeedAsync()
    {
        await fixture.ResetDatabaseAsync();
        foreach (var toggle in Enum.GetNames<FeatureToggle>()) await Seed.SeedToggleAsync(toggle, nameof(FeatureState.SemiDark));
        foreach (var (song, level, type) in Catalog)
        {
            _charts.Add(await Seed.SeedChartOnAsync(Mix, song, level, type));
            await Seed.SeedChartOnAnotherMixAsync(_charts[^1], MixEnum.Phoenix, type == "CoOp" ? level : level - 1);
            await Seed.SeedChartVideoAsync(_charts[^1], "https://e2e-files.invalid/video");
        }

        await SqlAsync($"UPDATE [scores].[Song] SET [Artist] = {Artist} WHERE [Name] IN ('Napalm', 'Bad Apple')");
        await SqlAsync($"UPDATE [scores].[Chart] SET [StepArtist] = {Artist} WHERE [SongId] IN (SELECT [Id] FROM [scores].[Song] WHERE [Artist] = {Artist})");

        await Seed.SeedUpdateAsync(Mix, "1.00.0", new DateOnly(2026, 7, 9), 10, [.. _charts.SkipLast(1)]);
        await Seed.SeedUpdateAsync(Mix, Update, null, 20, _charts[^1]);

        await SeedPlayersAsync();
        await SeedPlaysAsync();
        await SeedBoardsAsync();
        await SeedCommunitiesAsync();
        await SeedCompetitionsAsync();
        await SeedToolAsync();
        var widgets = WidgetRegistry.All.Where(widget => widget.SupportedMixes.Contains(Mix)).ToArray();
        await SeedHomeAsync(Owner, widgets.Take(HomePageRecord.MaxWidgetsPerPage));
        await SeedHomeAsync(Player, widgets.TakeLast(HomePageRecord.MaxWidgetsPerPage));
    }

    private async Task SeedPlayersAsync()
    {
        await Seed.SeedCountriesAsync("Peru", "Spain", Places.UnitedStates);
        Owner = await Seed.SeedOwnerAsync();
        Player = await Seed.SeedUserAsync(LongName);
        _others = [.. await Seed.SeedUsersAsync(["NIGHTJAR", "Somebody Who Typed A Very Long Name In Here", .. Enumerable.Range(1, 12).Select(i => $"Player{i:00}")]), await Seed.SeedUserAsync("PlayerHidden", isPublic: false)];
        await Seed.SeedHomeAsync("Peru", null, [Player, .. _others.Take(6)]);
        await Seed.SeedHomeAsync(Places.UnitedStates, "OR", [Owner, .. _others.Skip(6)]);
        await Seed.SeedRivalAsync(Player, _others[0]);
        await Seed.SeedRivalAsync(Owner, Player);
        await SqlAsync($"INSERT INTO [scores].[RivalInviteCode] ([UserId], [Code], [CreatedAt]) VALUES ({_others[0]}, {RivalCode}, {Now})");
        Guid[] everybody = [Owner, Player, .. _others];
        for (var i = 0; i < everybody.Length; i++) await Seed.SeedRatingsAsync(Mix, everybody[i], 18_000 - i * 100);
        await Seed.SeedRatingsAsync(MixEnum.Phoenix, Player, 12_000);
        await SqlAsync($"INSERT INTO [scores].[UserTitle] ([Id], [UserId], [MixId], [Title], [ParagonLevel]) VALUES (NEWID(), {Player}, {MixIds.For(Mix)}, '[S] ADVANCED LV.7', 'None')");
    }

    private async Task SeedPlaysAsync()
    {
        foreach (var player in new[] { Player, Owner })
        {
            await Seed.SeedPhoenix2ScoresAsync(_charts.Select((chart, i) => (player, chart, 995_000 - i * 9_000, i % 6 == 5)));
            for (var night = 0; night < 4; night++)
            {
                var ended = Now.AddDays(-night * 9).AddMinutes(-10);
                var session = await Seed.SeedSessionAsync(Mix, player, ended, night + 4, 2);
                for (var play = 0; play < night + 6; play++)
                    await Seed.SeedJudgedPlayAsync(Mix, player, _charts[play], session, ended.AddMinutes(-3 * (night + 6 - play)), 950_000 + play * 3_000, "SuperbGame", new JudgementCounts(900, 20, 5, 1, 2, 400));
                await Seed.SeedHighlightAsync(player, _charts[night], session, ended, 1, Catalog[night].Level, 3, mix: Mix);
                await Seed.SeedMilestoneAsync(player, session, ended, "PumbilityGain", 17_000 + night * 10, 17_010 + night * 10, mix: Mix);
                await Seed.SeedWinAsync(Mix, player, session, ended, new SignificantWin(WinKind.TopPumbility, _charts[night], Catalog[night].Song, $"S{Catalog[night].Level}", Rank: 3, Score: 987_654));
            }
        }

        await Seed.SeedPhoenix2ScoresAsync(_others.SelectMany((player, i) => _charts.Take(10).Select((chart, at) => (player, chart, 990_000 - i * 5_000 - at * 2_000, false))));
        await Seed.SeedPhoenixScoreAsync(Player, _charts[0], 985_000);
        foreach (var (player, i) in _others.Select((player, i) => (player, i))) await Seed.SeedSessionAsync(Mix, player, Now.AddHours(-1 - i * 5), 3 + i);
        var old = await Seed.SeedXXChartAsync("Hi Bi", 18, "Single");
        await SqlAsync($"INSERT INTO [scores].[BestAttempt] ([Id], [UserId], [ChartId], [RecordedDate], [LetterGrade], [IsBroken], [Score], [MixId]) VALUES (NEWID(), {Player}, {old}, {Now}, 'S', 0, 990000, {MixIds.For(MixEnum.XX)})");
        await Seed.SeedRecapAsync(Player, $$"""
            {
              "facts": [],
              "cover": { "mixes": ["Phoenix2", "Phoenix"], "isOnKeyboard": false },
              "goodbye": { "passedCharts": 415, "lastSong": { "day": "2026-08-01", "chartId": "{{_charts[0]}}" } }
            }
            """);
    }

    private async Task SeedBoardsAsync()
    {
        foreach (var (chart, i) in _charts.Take(8).Select((chart, i) => (chart, i)))
        {
            await Seed.SeedTierListEntryAsync("Pass Count", chart, i < 3 ? "Hard" : "Easy", i, Mix);
            await SqlAsync($"INSERT INTO [scores].[ChartScoringLevel] ([Id], [ChartId], [MixId], [ScoringLevel]) VALUES (NEWID(), {chart}, {MixIds.For(Mix)}, {Catalog[i].Level + 0.4})");
        }

        Guid[] weekly = [_charts[0], _charts[1], _charts[4], _charts[7], _charts[13]];
        foreach (var chart in weekly)
        {
            await Seed.SeedWeeklyChartAsync(chart, Now.AddDays(3), Mix);
            foreach (var (player, i) in _others.Prepend(Player).Take(9).Select((player, i) => (player, i)))
            {
                await Seed.SeedWeeklyEntryAsync(player, chart, 990_000 - i * 4_000, mix: Mix);
                await Seed.SeedFinishedWeeklyEntryAsync(player, chart, Now.AddDays(-4), 980_000 - i * 4_000, Mix);
            }
        }

        await Seed.SeedDailyStepAsync(_charts[5], Now.AddHours(5), mix: Mix);
        foreach (var player in _others.Take(4).Prepend(Player)) await Seed.SeedDailyEntryAsync(player, _charts[5], 960_000, Mix);
        foreach (var number in new[] { nameof(LeaderboardKind.TimePlayed), nameof(LeaderboardKind.Plays), nameof(LeaderboardKind.WeeklyCharts), nameof(LeaderboardKind.ArrowsPressed) })
        foreach (var (player, i) in _others.Prepend(Player).Select((player, i) => (player, i)))
            await Seed.SeedNumberAsync(player, number, 90_000 - i * 1_000, 12, 80_000, mix: Mix);
        await Seed.SeedOfficialSnapshotAsync(_charts[12], "Appassionata D24", Now.AddDays(-1), Mix);
    }

    private async Task SeedCommunitiesAsync()
    {
        Guid[] everybody = [Owner, Player, .. _others];
        await Seed.SeedWorldAsync(everybody);
        foreach (var place in new[] { "Peru", "Latin America" }) await Seed.SeedPlaceAsync(place, [Player, .. _others.Take(6)]);
        foreach (var place in new[] { Places.UnitedStates, "Oregon" }) await Seed.SeedPlaceAsync(place, [Owner, .. _others.Skip(6)]);
        var crew = await Seed.SeedCommunityAsync(Community, "Public", Owner, everybody);
        await SqlAsync($"INSERT INTO [scores].[CommunityInviteCode] ([InviteCode], [CommunityId]) VALUES ({CommunityCode}, {crew})");
        await Seed.SeedPrivateCommunityAsync("Bracket Night", [_others[0], Player]);
    }

    private async Task SeedCompetitionsAsync()
    {
        var prices = Enumerable.Range(10, 19).ToDictionary(level => level, level => level * 10);
        (Season, _) = await Seed.SeedMoMSeasonAsync("Winter 2026", Now.AddDays(-20), Now.AddDays(60), prices);
        Board = await Seed.SeedMoMBoardAsync(Season, "Winter 2026", MixIds.For(Mix), levelRatings: prices);
        Session = await Seed.SeedMoMSessionAsync(Board, Player, _charts[12], 976_489, 59_319, Now.AddDays(-7));
        await Seed.SeedMoMSessionAsync(Board, _others[1], _charts[12], 965_000, 57_325, Now.AddDays(-5));
        Tournament = await Seed.SeedTournamentAsync("El Torneo Internacional de Pump It Up de Lima");
        await Seed.SeedStaffAsync(Tournament, Owner, TournamentRole.HeadTournamentOrganizer);
        TournamentInvite = await Seed.SeedInviteAsync(Tournament, TournamentRole.Assistant, Owner);
        await Seed.SeedRoundAsync(Tournament, "Pools", 21, 3);
        await Seed.SeedMatchAsync(Tournament, $"{LongName} vs NIGHTJAR", _charts.Take(5), Now.AddMinutes(-20));
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        Match = await database.Database.SqlQuery<Guid>($"SELECT [Slug] AS [Value] FROM [scores].[RandomizerDraw] WHERE [TournamentId] = {Tournament}").SingleAsync();
        await Seed.SeedQualifiersConfigurationAsync(Tournament, [_charts[0], _charts[7]]);
        await Seed.SeedQualifierEntryAsync(Tournament, LongName, _charts[7], 990_000, Player, InternetPicture);
        await Seed.SeedQualifierEntryAsync(Tournament, "NIGHTJAR", _charts[0], 950_000);
        await SqlAsync($"INSERT INTO [scores].[RandomizerDraw] ([Id], [UserId], [Slug], [Mix], [Name], [CreatedAt], [UpdatedAt]) VALUES ({Draw}, {_others[0]}, {Draw}, {nameof(MixEnum.Phoenix2)}, 'Friday Bracket', {Now}, {Now})");
        for (var i = 0; i < 5; i++) await SqlAsync($"INSERT INTO [scores].[RandomizerDrawCard] ([PullId], [DrawId], [ChartId], [Order], [State]) VALUES (NEWID(), {Draw}, {_charts[i]}, {i + 1}, 'None')");
        await SqlAsync($"INSERT INTO [scores].[UserRandomSettings] ([UserId], [Name], [Json], [Mix], [ShareToken]) SELECT {_others[0]}, 'Friday night', [Json], [Mix], {SettingsLink} FROM [scores].[TournamentRandomSettings] WHERE [TournamentId] = {Tournament}");
    }

    private async Task SeedToolAsync()
    {
        await SqlAsync($"""
            INSERT INTO [scores].[ExternalLogin] ([LoginProvider], [ExternalId], [UserId]) VALUES ('Discord', 'made-up', {Owner});
            INSERT INTO [scores].[Tool] ([Id], [OwnerUserId], [Name], [Description], [Url], [Visibility], [AcceptsAllToolsShare], [WebhookMode], [CreatedAt], [ApprovedAt], [AgreedToRulesAt], [Kind])
            VALUES ({Tool}, {Owner}, 'The Almanac Of Everything You Ever Stepped On', 'What to play next', 'https://example.com/tool', 'Public', 1, 'None', {Now}, {Now}, {Now}, 'Integrated');
            INSERT INTO [scores].[ToolInviteCode] ([InviteCode], [ToolId], [CreatedAt]) VALUES ({ToolCode}, {Tool}, {Now});
            INSERT INTO [scores].[ToolApiKey] ([Id], [ToolId], [Name], [KeyHash], [Last4], [CreatedAt], [LastUsedAt]) VALUES (NEWID(), {Tool}, 'production', 'made-up', '9f3e', {Now.AddDays(-3)}, {Now});
            INSERT INTO [scores].[ToolActivity] ([Id], [ToolId], [EventType], [OccurredAt], [WindowStart], [Count], [Detail]) VALUES (NEWID(), {Tool}, 'KeyUsed', {Now}, {Now}, 40, 'production');
            INSERT INTO [scores].[ToolShare] ([Id], [ToolId], [UserId], [Source], [GrantedAt]) VALUES (NEWID(), {Tool}, {Player}, 'Direct', {Now});
            """);
    }

    private async Task SeedHomeAsync(Guid player, IEnumerable<WidgetDescriptor> widgets)
    {
        await using var visit = fixture.Site.CreateAsyncScope();
        visit.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(new User(player, "Somebody", true, null, new Uri(InternetPicture), null));
        var mediator = visit.ServiceProvider.GetRequiredService<IMediator>();
        var page = await mediator.Send(new CreateHomePageCommand(Name.From("Home")));
        foreach (var widget in widgets)
            await mediator.Send(new AddHomePageWidgetCommand(page.Id, widget.TypeId, widget.DefaultSize.Token, null, "{}", 1));
    }

    private async Task SqlAsync(FormattableString sql)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlInterpolatedAsync(sql);
    }
}
