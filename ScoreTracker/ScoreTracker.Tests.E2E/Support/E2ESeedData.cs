using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Domain.Models;
using ScoreTracker.OfficialMirror.Infrastructure.Entities;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Tests.E2E.Support;

public sealed class E2ESeedData
{
    public static readonly Guid PhoenixMixId = Guid.Parse("1ABB8F5A-BDA3-40F0-9CE7-1C4F9F8F1D3B");

    public static readonly Guid XXMixId = Guid.Parse("20F8CCF8-94B1-418D-B923-C375B042BDA8");

    public static readonly Guid InfinityMixId = Guid.Parse("363B8D21-2DDE-4CE0-A54E-2AEE2B7280A2");

    public static readonly Guid Phoenix2MixId = Guid.Parse("A9B7D3C1-52E8-4F06-9B1A-2F8C33E01948");

    public static readonly Guid RiseMixId = Guid.Parse("8FF3F8AA-3870-4FFB-85F6-97340E091506");

    private static readonly JsonSerializerOptions WinsAsStored = new() { Converters = { new JsonStringEnumConverter() } };

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public E2ESeedData(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public Guid Tricklash220Double20 { get; private set; }

    public Guid BluishRoseDouble18 { get; private set; }

    public async Task SeedSnapshotCatalogAsync(CancellationToken cancellationToken = default)
    {
        await SeedPhoenixChartAsync("Full Moon - FULL SONG -", 20, "Single", cancellationToken);
        await SeedPhoenixChartAsync("Demon of Laplace", 20, "Double", cancellationToken);
        await SeedPhoenixChartAsync("DUEL", 18, "Double", cancellationToken);
        await SeedPhoenixChartAsync("See", 18, "Double", cancellationToken);
        Tricklash220Double20 = await SeedPhoenixChartAsync("TRICKL4SH 220", 20, "Double", cancellationToken);
        await SeedPhoenixChartAsync("Appassionata", 21, "Double", cancellationToken);
        await SeedPhoenixChartAsync("GOODBOUNCE", 18, "Double", cancellationToken);
        await SeedPhoenixChartAsync("Crimson hood", 18, "Double", cancellationToken);
        await SeedPhoenixChartAsync("Curiosity Overdrive", 20, "Single", cancellationToken);
        BluishRoseDouble18 = await SeedPhoenixChartAsync("Bluish Rose", 18, "Double", cancellationToken);
        await SeedPhoenixChartAsync("Rush-More", 23, "Double", cancellationToken);
        await SeedPhoenixChartAsync("8 6 - FULL SONG -", 23, "Double", cancellationToken);
    }

    public async Task EnsurePhoenixMixAsync(CancellationToken cancellationToken = default)
    {
        await EnsureMixAsync(PhoenixMixId, "Phoenix", cancellationToken);
    }

    private async Task EnsureMixAsync(Guid mixId, string name, CancellationToken cancellationToken)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        if (await context.Mix.AnyAsync(m => m.Id == mixId, cancellationToken)) return;
        context.Mix.Add(new MixEntity { Id = mixId, Name = name });
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Guid> SeedXXChartAsync(string songName, int level, string type,
        CancellationToken cancellationToken = default)
    {
        await EnsureMixAsync(XXMixId, "XX", cancellationToken);
        return await SeedChartAsync(XXMixId, songName, level, type, cancellationToken);
    }

    public async Task<Guid> SeedLegacyChartAsync(Guid mixId, string mixName, string songName, int level,
        string type, CancellationToken cancellationToken = default)
    {
        await EnsureMixAsync(mixId, mixName, cancellationToken);
        return await SeedChartAsync(mixId, songName, level, type, cancellationToken);
    }

    public async Task<Guid> SeedPhoenixChartAsync(string songName, int level, string type,
        CancellationToken cancellationToken = default)
    {
        await EnsurePhoenixMixAsync(cancellationToken);
        return await SeedChartAsync(PhoenixMixId, songName, level, type, cancellationToken);
    }

    public async Task<Guid> SeedRiseChartAsync(string songName, int level, string type, bool isGhost = false,
        CancellationToken cancellationToken = default)
    {
        await EnsureMixAsync(RiseMixId, "Rise", cancellationToken);
        var chartId = await SeedChartAsync(RiseMixId, songName, level, type, cancellationToken);
        if (!isGhost) return chartId;
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.ChartMix.Where(cm => cm.ChartId == chartId)
            .ExecuteUpdateAsync(s => s.SetProperty(cm => cm.IsGhost, true), cancellationToken);
        return chartId;
    }

    public async Task<Guid> SeedPhoenix2ChartAsync(string songName, int level, string type,
        CancellationToken cancellationToken = default)
    {
        await EnsureMixAsync(Phoenix2MixId, "Phoenix2", cancellationToken);
        return await SeedChartAsync(Phoenix2MixId, songName, level, type, cancellationToken);
    }

    public async Task<Guid> SeedChartOnAsync(MixEnum mix, string songName, int level, string type,
        CancellationToken cancellationToken = default)
    {
        await EnsureMixAsync(MixIds.For(mix), mix.ToString(), cancellationToken);
        return await SeedChartAsync(MixIds.For(mix), songName, level, type, cancellationToken);
    }

    public async Task SeedChartOnAnotherMixAsync(Guid chartId, MixEnum mix, int level,
        CancellationToken cancellationToken = default)
    {
        await EnsureMixAsync(MixIds.For(mix), mix.ToString(), cancellationToken);
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        context.ChartMix.Add(new ChartMixEntity
        {
            Id = Guid.NewGuid(),
            ChartId = chartId,
            MixId = MixIds.For(mix),
            Level = level
        });
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<Guid> SeedChartAsync(Guid mixId, string songName, int level, string type,
        CancellationToken cancellationToken = default)
    {
        var chartId = Guid.NewGuid();
        var songId = Guid.NewGuid();
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        context.Song.Add(new SongEntity
        {
            Id = songId,
            Name = songName,
            ImagePath = $"https://e2e-files.invalid/songs/{songId:N}.png",
            Type = "Arcade",
            Duration = TimeSpan.FromMinutes(2)
        });
        context.Chart.Add(new ChartEntity
        {
            Id = chartId,
            SongId = songId,
            OriginalMixId = mixId,
            Level = level,
            Type = type
        });
        context.ChartMix.Add(new ChartMixEntity
        {
            Id = Guid.NewGuid(),
            ChartId = chartId,
            MixId = mixId,
            Level = level
        });
        await context.SaveChangesAsync(cancellationToken);
        return chartId;
    }

    public async Task<Guid> SeedUserAsync(string name, bool isPublic = true,
        bool seenAnnouncements = true, CancellationToken cancellationToken = default)
    {
        var user = UserNamed(name, isPublic);
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        context.User.Add(user);
        await context.SaveChangesAsync(cancellationToken);

        if (seenAnnouncements)
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO [scores].[UserSettings] ([UserId], [UiSettings]) VALUES ({user.Id}, {SeenAnnouncements})",
                cancellationToken);

        return user.Id;
    }

    public async Task<IReadOnlyList<Guid>> SeedUsersAsync(IEnumerable<string> names,
        CancellationToken cancellationToken = default)
    {
        var users = names.Select(name => UserNamed(name, true)).ToArray();
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        context.User.AddRange(users);
        await context.SaveChangesAsync(cancellationToken);
        return users.Select(user => user.Id).ToArray();
    }

    private static UserEntity UserNamed(string name, bool isPublic)
    {
        return new UserEntity
        {
            Id = Guid.NewGuid(),
            Name = name,
            IsPublic = isPublic,
            ProfileImage = "https://e2e-files.invalid/avatar.png",
            IsContentLocked = false,
            ClaimsInvalidatedAt = new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero)
        };
    }

    public static readonly Guid OwnerId = Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713");

    public async Task<Guid> SeedOwnerAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        context.User.Add(new UserEntity
        {
            Id = OwnerId,
            Name = "Owner",
            IsPublic = true,
            ProfileImage = "https://e2e-files.invalid/avatar.png",
            IsContentLocked = false,
            ClaimsInvalidatedAt = new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero)
        });
        await context.SaveChangesAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[UserSettings] ([UserId], [UiSettings]) VALUES ({OwnerId}, {SeenAnnouncements})",
            cancellationToken);
        return OwnerId;
    }

    public async Task SetPublicAsync(Guid userId, bool isPublic, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.User.Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsPublic, isPublic), cancellationToken);
    }

    public async Task SeedToggleAsync(string toggle, string state, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        context.FeatureToggle.Add(new FeatureToggleEntity
            { Name = toggle, State = state, ChangedAt = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero) });
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task TurnToggleAsync(string toggle, string state, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.FeatureToggle.Where(t => t.Name == toggle).ExecuteUpdateAsync(set => set.SetProperty(t => t.State, state), cancellationToken);
    }

    public async Task SeedToolsReadingEverybodyAsync(Guid player, params string[] names)
    {
        var maker = await SeedUserAsync("ToolMaker");
        await using var context = await _factory.CreateDbContextAsync();
        await context.Database.ExecuteSqlAsync($"""
            INSERT INTO [scores].[ExternalLogin] ([LoginProvider], [ExternalId], [UserId]) VALUES ('Discord', 'e2e-tool-maker', {maker});
            INSERT INTO [scores].[ToolSharePreference] ([UserId], [ShareWithAllTools], [SetAt]) VALUES ({player}, 1, SYSDATETIMEOFFSET());
            """);
        foreach (var name in names)
            await context.Database.ExecuteSqlAsync($"""
                INSERT INTO [scores].[Tool] ([Id], [OwnerUserId], [Name], [Description], [Url], [Visibility], [AcceptsAllToolsShare], [WebhookMode], [CreatedAt], [ApprovedAt], [AgreedToRulesAt], [Kind])
                VALUES (NEWID(), {maker}, {name}, 'A tool', 'https://example.com/tool', 'Public', 1, 'None', SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 'Integrated');
                """);
    }

    public async Task SeedRecapAsync(Guid userId, string deck, string summary = "{}",
        CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var workedOutAt = DateTimeOffset.UtcNow;
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[Recap] ([Edition], [UserId], [Summary], [Deck], [WorkedOutAt]) VALUES ({"2026"}, {userId}, {summary}, {deck}, {workedOutAt})",
            cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[RecapPart] ([Edition], [UserId], [MadeBy], [WorkedOutAt], [IsCompared]) VALUES ({"2026"}, {userId}, {RulesOf2026.MadeBy}, {workedOutAt}, {true})",
            cancellationToken);
    }

    public async Task SeedRecapSummaryAsync(Guid userId, string summary, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [scores].[Recap] SET [Summary] = {summary} WHERE [Edition] = {"2026"} AND [UserId] = {userId}", cancellationToken);
    }

    public async Task SeedWhatRecapsShareAsync(string shared, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[RecapEdition] ([Edition], [Shared], [WorkedOutAt]) VALUES ({"2026"}, {shared}, {new DateTimeOffset(2026, 12, 14, 11, 45, 0, TimeSpan.Zero)})",
            cancellationToken);
    }

    public async Task<Guid> SeedPrivateCommunityAsync(string name, IReadOnlyList<Guid> members,
        CancellationToken cancellationToken = default)
    {
        var community = Guid.NewGuid();
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[Community] ([Id], [Name], [OwningUserId], [PrivacyType], [IsRegional], [DefaultAdminPermissions]) VALUES ({community}, {name}, {members[0]}, {"Private"}, {false}, {0})",
            cancellationToken);
        foreach (var member in members)
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO [scores].[CommunityMembership] ([Id], [CommunityId], [UserId], [Role], [Permissions]) VALUES ({Guid.NewGuid()}, {community}, {member}, {"Member"}, {0})",
                cancellationToken);
        return community;
    }

    private const string SeenAnnouncements = """{"CommunityToolsAnnouncementSeen":"true"}""";

    public async Task ForgetSeenAnnouncementsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [scores].[UserSettings] SET [UiSettings] = {"{}"} WHERE [UserId] = {userId}", cancellationToken);
    }

    public async Task SeedCultureAsync(Guid userId, string culture, CancellationToken cancellationToken = default)
    {
        var settings = $$"""{"CommunityToolsAnnouncementSeen":"true","Culture":"{{culture}}"}""";
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [scores].[UserSettings] SET [UiSettings] = {settings} WHERE [UserId] = {userId}",
            cancellationToken);
    }

    public async Task ClearCultureAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [scores].[UserSettings] SET [UiSettings] = {SeenAnnouncements} WHERE [UserId] = {userId}",
            cancellationToken);
    }

    public async Task SeedSongChannelAsync(Guid chartId, Guid mixId, string channel,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[SongMix] ([SongId], [MixId], [Channel]) SELECT [SongId], {mixId}, {channel} FROM [scores].[Chart] WHERE [Id] = {chartId}",
            cancellationToken);
    }

    public async Task SeedPhoenixScoreAsync(Guid userId, Guid chartId, int score, bool isBroken = false,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[PhoenixRecord] ([Id], [UserId], [ChartId], [MixId], [RecordedDate], [Score], [IsBroken]) VALUES ({Guid.NewGuid()}, {userId}, {chartId}, {PhoenixMixId}, {new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)}, {score}, {isBroken})",
            cancellationToken);
    }

    public async Task SeedPhoenix2ScoresAsync(IEnumerable<(Guid Player, Guid Chart, int Score, bool IsBroken)> scores,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        foreach (var (player, chart, score, isBroken) in scores)
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO [scores].[PhoenixRecord] ([Id], [UserId], [ChartId], [MixId], [RecordedDate], [Score], [IsBroken]) VALUES ({Guid.NewGuid()}, {player}, {chart}, {MixIds.For(MixEnum.Phoenix2)}, {new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)}, {score}, {isBroken})",
                cancellationToken);
    }

    public async Task SeedRatingsAsync(MixEnum mix, Guid userId, double pumbility, double singlesLevel = 21.5,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[PlayerStats] ([UserId], [MixId], [TotalRating], [SkillRating], [SinglesRating], [DoublesRating], [CoOpRating], [AverageSkillScore], [ClearCount], [HighestLevel], [CompetitiveLevel], [SinglesCompetitiveLevel], [DoublesCompetitiveLevel]) VALUES ({userId}, {MixIds.For(mix)}, {(int)pumbility}, {pumbility}, {pumbility}, {0}, {0}, {985_000}, {20}, {22}, {singlesLevel}, {singlesLevel}, {0})",
            cancellationToken);
    }

    public async Task SeedRivalAsync(Guid ownerId, Guid targetId, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[Rival] ([Id], [OwnerUserId], [TargetUserId], [AddedAt]) VALUES ({Guid.NewGuid()}, {ownerId}, {targetId}, {new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)})",
            cancellationToken);
    }

    public Task SeedWorldAsync(IEnumerable<Guid> members, CancellationToken cancellationToken = default)
    {
        return SeedCommunityAsync("World", "Public", Guid.Empty, members, cancellationToken);
    }

    public Task SeedCommunityOfAsync(string name, IEnumerable<Guid> members, CancellationToken cancellationToken = default)
    {
        return SeedCommunityAsync(name, "Private", Guid.Empty, members, cancellationToken);
    }

    public Task<Guid> SeedCommunityAsync(string name, string privacy, Guid owner,
        CancellationToken cancellationToken = default)
    {
        return SeedCommunityAsync(name, privacy, owner, new[] { owner }, cancellationToken);
    }

    public async Task<Guid> SeedCommunityAsync(string name, string privacy, Guid owner, IEnumerable<Guid> members,
        CancellationToken cancellationToken = default, bool isRegional = false)
    {
        var community = Guid.NewGuid();
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[Community] ([Id], [Name], [OwningUserId], [PrivacyType], [IsRegional], [DefaultAdminPermissions]) VALUES ({community}, {name}, {owner}, {privacy}, {isRegional}, {0})",
            cancellationToken);
        foreach (var member in members)
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO [scores].[CommunityMembership] ([Id], [CommunityId], [UserId], [Role], [Permissions]) VALUES ({Guid.NewGuid()}, {community}, {member}, {"Member"}, {0})",
                cancellationToken);

        return community;
    }

    public async Task SeedRoleAsync(string community, Guid player, string role, CommunityPermission permissions = CommunityPermission.None)
    {
        await using var context = await _factory.CreateDbContextAsync();
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [scores].[CommunityMembership] SET [Role] = {role}, [Permissions] = {(int)permissions} WHERE [UserId] = {player} AND [CommunityId] = (SELECT [Id] FROM [scores].[Community] WHERE [Name] = {community})");
    }

    public async Task SeedInviteLinkAsync(string community, Guid code)
    {
        await using var context = await _factory.CreateDbContextAsync();
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[CommunityInviteCode] ([InviteCode], [CommunityId]) SELECT {code}, [Id] FROM [scores].[Community] WHERE [Name] = {community}");
    }

    public Task SeedPlaceAsync(string name, IEnumerable<Guid> members, CancellationToken cancellationToken = default)
    {
        return SeedCommunityAsync(name, "Public", Guid.Empty, members, cancellationToken, isRegional: true);
    }

    public async Task SeedHomeAsync(string country, string? state, params Guid[] players)
    {
        await using var context = await _factory.CreateDbContextAsync();
        await context.User.Where(u => players.Contains(u.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.CountryName, country).SetProperty(u => u.State, state));
    }

    public async Task SeedCountriesAsync(params string[] names)
    {
        await using var context = await _factory.CreateDbContextAsync();
        context.Country.AddRange(names.Select(name => new CountryEntity { Name = name, ImagePath = $"https://e2e-files.invalid/{name}.png" }));
        await context.SaveChangesAsync();
    }

    public async Task<Guid> SeedSessionAsync(MixEnum mix, Guid userId, DateTimeOffset endedAt, int passes, int upscores = 0,
        CancellationToken cancellationToken = default)
    {
        var session = Guid.NewGuid();
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[ScoreSession] ([Id], [UserId], [MixId], [Source], [StartedAt], [LastActivityAt], [ScoreCount], [NewCount], [UpscoreCount]) VALUES ({session}, {userId}, {MixIds.For(mix)}, {"officialImport"}, {endedAt.AddMinutes(-5)}, {endedAt}, {passes + upscores}, {passes}, {upscores})",
            cancellationToken);
        return session;
    }

    public async Task SeedWinAsync(MixEnum mix, Guid userId, Guid sessionId, DateTimeOffset occurredAt, SignificantWin win,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[PlayerHighlight] ([EventId], [UserId], [MixId], [OccurredAt], [SessionId], [Payload], [SchemaVersion]) VALUES ({Guid.NewGuid()}, {userId}, {MixIds.For(mix)}, {occurredAt}, {sessionId}, {JsonSerializer.Serialize(new[] { win }, WinsAsStored)}, {PlayerHighlightSchema.CurrentVersion})",
            cancellationToken);
    }

    public async Task LinkBoardPlayersAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [scores].[OfficialPlayer] SET [UserId] = {userId}", cancellationToken);
    }

    public async Task SeedWeeklyChartAsync(Guid chartId, DateTimeOffset expiration,
        MixEnum mix = MixEnum.Phoenix, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[WeeklyTournamentChart] ([ChartId], [MixId], [ExpirationDate]) VALUES ({chartId}, {MixIds.For(mix)}, {expiration})",
            cancellationToken);
    }

    public async Task SeedWeeklyEntryAsync(Guid userId, Guid chartId, int score, string plate = "SuperbGame",
        int source = 0, double competitiveLevel = 18.0, MixEnum mix = MixEnum.Phoenix,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[WeeklyUserEntry] ([UserId], [ChartId], [MixId], [Score], [Plate], [IsBroken], [WasWithinRange], [CompetitiveLevel], [Photo], [Source]) VALUES ({userId}, {chartId}, {MixIds.For(mix)}, {score}, {plate}, {false}, {true}, {competitiveLevel}, {null}, {source})",
            cancellationToken);
    }

    public async Task SeedFinishedWeeklyEntryAsync(Guid userId, Guid chartId, DateTimeOffset rotatedOn, int score,
        MixEnum mix = MixEnum.Phoenix, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[UserWeeklyPlacing] ([UserId], [ChartId], [MixId], [Place], [ObtainedDate], [WasWithinRange], [Score], [IsBroken], [CompetitiveLevel]) VALUES ({userId}, {chartId}, {MixIds.For(mix)}, {1}, {rotatedOn}, {true}, {score}, {false}, {20.0})",
            cancellationToken);
    }

    public async Task SeedDailyStepAsync(Guid chartId, DateTimeOffset expiration, bool isLimbo = false, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[DailyStepChart] ([ChartId], [MixId], [ForDate], [IsLimbo], [ExpirationDate]) VALUES ({chartId}, {PhoenixMixId}, {expiration.AddDays(-1)}, {isLimbo}, {expiration})",
            cancellationToken);
    }

    public async Task SeedDailyEntryAsync(Guid userId, Guid chartId, int score, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[DailyStepEntry] ([UserId], [ChartId], [MixId], [Score], [Plate], [IsBroken], [CompetitiveLevel], [Source]) VALUES ({userId}, {chartId}, {PhoenixMixId}, {score}, {"FairGame"}, {false}, {18.0}, {0})",
            cancellationToken);
    }

    public async Task SeedFinishedDailyStepAsync(Guid userId, Guid chartId, DateTimeOffset forDate, int place, int score, MixEnum mix = MixEnum.Phoenix, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[UserDailyStepPlacing] ([UserId], [ChartId], [MixId], [ForDate], [IsLimbo], [Place], [Score], [Plate], [IsBroken], [CompetitiveLevel], [Source]) VALUES ({userId}, {chartId}, {MixIds.For(mix)}, {forDate}, {false}, {place}, {score}, {"FairGame"}, {false}, {18.0}, {0})",
            cancellationToken);
    }

    public async Task SeedNumberAsync(Guid userId, string number, double value, int? count = null, double? onMonday = null,
        Guid? chartId = null, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[PlayerNumber] ([MixId], [Number], [UserId], [Value], [Count], [ChartId]) VALUES ({PhoenixMixId}, {number}, {userId}, {value}, {count}, {chartId})",
            cancellationToken);
        if (onMonday is { } figure)
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO [scores].[LeaderboardMonday] ([MixId], [Board], [UserId], [Value], [Monday]) VALUES ({PhoenixMixId}, {number}, {userId}, {figure}, {new DateOnly(2026, 12, 21)})",
                cancellationToken);
    }

    public async Task<Guid> SeedTournamentAsync(string name, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[Tournament] ([Id], [Name], [Configuration], [Type], [Location], [IsHighlighted], [IsMoM], [IsUnlisted]) VALUES ({id}, {name}, {"{}"}, {"Match"}, {"Remote"}, {true}, {false}, {false})",
            cancellationToken);
        return id;
    }

    public async Task SeedStaffAsync(Guid tournamentId, Guid player, TournamentRole role, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[TournamentRole] ([TournamentId], [UserId], [Role]) VALUES ({tournamentId}, {player}, {role.ToString()})", cancellationToken);
    }

    public async Task<Guid> SeedInviteAsync(Guid tournamentId, TournamentRole role, Guid by, CancellationToken cancellationToken = default)
    {
        var link = Guid.NewGuid();
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[TournamentRoleInvite] ([Token], [TournamentId], [Role], [CreatedBy]) VALUES ({link}, {tournamentId}, {role.ToString()}, {by})", cancellationToken);
        return link;
    }

    public async Task SeedMatchAsync(Guid tournamentId, string name, IEnumerable<Guid> charts, DateTimeOffset drawn, CancellationToken cancellationToken = default)
    {
        var match = Guid.NewGuid();
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[RandomizerDraw] ([Id], [TournamentId], [Slug], [Mix], [Name], [CreatedAt], [UpdatedAt]) VALUES ({match}, {tournamentId}, {Guid.NewGuid()}, {nameof(MixEnum.Phoenix2)}, {name}, {drawn}, {drawn})", cancellationToken);
        foreach (var (chart, place) in charts.Select((chart, i) => (chart, i + 1)))
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO [scores].[RandomizerDrawCard] ([PullId], [DrawId], [ChartId], [Order], [State]) VALUES ({Guid.NewGuid()}, {match}, {chart}, {place}, {"None"})", cancellationToken);
    }

    public async Task SeedRoundAsync(Guid tournamentId, string name, int level, int cards, CancellationToken cancellationToken = default)
    {
        var settings = new RandomSettings { Count = cards };
        settings.LevelWeights[level] = 1;
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[TournamentRandomSettings] ([TournamentId], [Name], [Json], [Mix]) VALUES ({tournamentId}, {name}, {JsonSerializer.Serialize(settings)}, {nameof(MixEnum.Phoenix2)})", cancellationToken);
    }

    public async Task SeedQualifiersConfigurationAsync(Guid tournamentId, IEnumerable<Guid> chartIds,
        int playCount = 2, DateTimeOffset? cutoff = null, CancellationToken cancellationToken = default)
    {
        var charts = string.Join(",", chartIds);
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[QualifiersConfiguration] ([TournamentId], [MixId], [ScoringType], [Charts], [AllCharts], [NotificationChannel], [ChartPlayCount], [CutoffTime]) VALUES ({tournamentId}, {PhoenixMixId}, {"Score"}, {charts}, {false}, {0L}, {playCount}, {cutoff})",
            cancellationToken);
    }

    public async Task SeedQualifierEntryAsync(Guid tournamentId, string name, Guid chartId, int score,
        Guid? userId = null, string? photoUrl = null, CancellationToken cancellationToken = default)
    {
        var photo = photoUrl == null ? "null" : $"\"{photoUrl}\"";
        var source = photoUrl == null ? 1 : 0;
        var entries =
            $"[{{\"ChartId\":\"{chartId}\",\"Score\":{score},\"PhotoUrl\":{photo},\"Source\":{source}}}]";
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[UserQualifier] ([Id], [TournamentId], [Name], [Entries], [IsApproved], [UserId]) VALUES ({Guid.NewGuid()}, {tournamentId}, {name}, {entries}, {false}, {userId})",
            cancellationToken);
    }

    public async Task SeedJournalRowAsync(Guid userId, Guid chartId, DateTimeOffset occurredAt, int? score,
        string? plate, bool isBroken, Guid? sessionId, string source = "manual", MixEnum mix = MixEnum.Phoenix,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[ScoreEventJournal] ([Id], [EventId], [OccurredAt], [Source], [MixId], [UserId], [ChartId], [Score], [Plate], [IsBroken], [SessionId]) VALUES ({Guid.NewGuid()}, {Guid.NewGuid()}, {occurredAt}, {source}, {MixIds.For(mix)}, {userId}, {chartId}, {score}, {plate}, {isBroken}, {sessionId})",
            cancellationToken);
    }

    public async Task SeedJudgedPlayAsync(MixEnum mix, Guid userId, Guid chartId, Guid sessionId,
        DateTimeOffset occurredAt, int score, string? plate, JudgementCounts judgements,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[ScoreEventJournal] ([Id], [EventId], [OccurredAt], [Source], [MixId], [UserId], [ChartId], [Score], [Plate], [IsBroken], [SessionId], [Perfects], [Greats], [Goods], [Bads], [Misses], [MaxCombo]) VALUES ({Guid.NewGuid()}, {Guid.NewGuid()}, {occurredAt}, {"api:watcher-grab"}, {MixIds.For(mix)}, {userId}, {chartId}, {score}, {plate}, {false}, {sessionId}, {judgements.Perfects}, {judgements.Greats}, {judgements.Goods}, {judgements.Bads}, {judgements.Misses}, {judgements.MaxCombo})",
            cancellationToken);
    }

    public async Task SeedStageBreakAsync(MixEnum mix, Guid userId, Guid chartId, Guid sessionId,
        DateTimeOffset occurredAt, int judged, int noteCount, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [scores].[ChartMix] SET [NoteCount] = {noteCount} WHERE [ChartId] = {chartId}; INSERT INTO [scores].[ScoreEventJournal] ([Id], [EventId], [OccurredAt], [Source], [MixId], [UserId], [ChartId], [IsBroken], [IsStageBroken], [SessionId], [Perfects], [Greats], [Goods], [Bads], [Misses], [MaxCombo]) VALUES ({Guid.NewGuid()}, {Guid.NewGuid()}, {occurredAt}, {"officialImport"}, {MixIds.For(mix)}, {userId}, {chartId}, {true}, {true}, {sessionId}, {judged - 80}, {0}, {0}, {0}, {80}, {100})",
            cancellationToken);
    }

    public async Task SeedHighlightAsync(Guid userId, Guid chartId, Guid? sessionId, DateTimeOffset occurredAt,
        int flags, int level, int? pumbilityRank = null, int? hardmodeRank = null, MixEnum mix = MixEnum.Phoenix,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[ScoreHighlight] ([Id], [UserId], [MixId], [ChartId], [SessionId], [OccurredAt], [Flags], [Level], [ScoringLevel], [PumbilityRank], [HardmodeRank]) VALUES ({Guid.NewGuid()}, {userId}, {MixIds.For(mix)}, {chartId}, {sessionId}, {occurredAt}, {flags}, {level}, {null}, {pumbilityRank}, {hardmodeRank})",
            cancellationToken);
    }

    public async Task SeedMilestoneAsync(Guid userId, Guid? sessionId, DateTimeOffset occurredAt, string kind,
        double? oldValue = null, double? newValue = null, string? title = null, string? detail = null,
        CancellationToken cancellationToken = default, MixEnum mix = MixEnum.Phoenix)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[PlayerMilestone] ([Id], [UserId], [MixId], [SessionId], [OccurredAt], [Kind], [OldValue], [NewValue], [Title], [Detail]) VALUES ({Guid.NewGuid()}, {userId}, {MixIds.For(mix)}, {sessionId}, {occurredAt}, {kind}, {oldValue}, {newValue}, {title}, {detail})",
            cancellationToken);
    }

    public async Task SeedChartVideoAsync(Guid chartId, string videoUrl,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[ChartVideo] ([ChartId], [VideoUrl], [ChannelName], [LastUpdated]) VALUES ({chartId}, {videoUrl}, {"e2e"}, {DateTimeOffset.UtcNow})",
            cancellationToken);
    }

    public async Task<string> SeedOfficialSnapshotAsync(Guid chartId, string chartBoardName,
        DateTimeOffset sealedAt, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var snapshot = new OfficialLeaderboardSnapshotEntity
        {
            MixId = PhoenixMixId,
            StartedAt = sealedAt.AddMinutes(-40),
            CompletedAt = sealedAt,
            Stage = "Sealed",
            BoardsExpected = 1,
            BoardsWritten = 1
        };
        context.Set<OfficialLeaderboardSnapshotEntity>().Add(snapshot);
        var board = new OfficialLeaderboardEntity
        {
            MixId = PhoenixMixId,
            LeaderboardType = "Chart",
            Name = chartBoardName,
            ChartId = chartId,
            ChartType = "Double",
            Level = 26
        };
        var pumbility = new OfficialLeaderboardEntity
        {
            MixId = PhoenixMixId,
            LeaderboardType = "Rating",
            Name = "PUMBILITY"
        };
        context.Set<OfficialLeaderboardEntity>().AddRange(board, pumbility);
        var champion = new OfficialPlayerEntity
            { MixId = PhoenixMixId, Username = "E2ECHAMP", LastSeenAt = sealedAt };
        var runnerUp = new OfficialPlayerEntity
            { MixId = PhoenixMixId, Username = "E2ERUNNER", LastSeenAt = sealedAt };
        context.Set<OfficialPlayerEntity>().AddRange(champion, runnerUp);
        await context.SaveChangesAsync(cancellationToken);

        context.Set<OfficialLeaderboardPlacementEntity>().AddRange(
            new OfficialLeaderboardPlacementEntity
            {
                SnapshotId = snapshot.Id, LeaderboardId = board.Id, PlayerId = champion.Id, Place = 1,
                Score = 1_000_000
            },
            new OfficialLeaderboardPlacementEntity
            {
                SnapshotId = snapshot.Id, LeaderboardId = board.Id, PlayerId = runnerUp.Id, Place = 2,
                Score = 995_000
            },
            new OfficialLeaderboardPlacementEntity
            {
                SnapshotId = snapshot.Id, LeaderboardId = pumbility.Id, PlayerId = champion.Id, Place = 1,
                Score = 1_040.25m
            },
            new OfficialLeaderboardPlacementEntity
            {
                SnapshotId = snapshot.Id, LeaderboardId = pumbility.Id, PlayerId = runnerUp.Id, Place = 2,
                Score = 1_012.80m
            });
        context.Set<OfficialWeeklyHighlightEntity>().Add(new OfficialWeeklyHighlightEntity
        {
            SnapshotId = snapshot.Id,
            MixId = PhoenixMixId,
            Kind = "ChartGradeFirst",
            SortOrder = 1,
            PlayerId = champion.Id,
            LeaderboardId = board.Id,
            ChartId = chartId,
            ChartType = "Double",
            Level = 26,
            GradeBand = "PG",
            Score = 1_000_000,
            PrevValue = 998_000
        });
        context.Set<OfficialChartPopularityEntity>().Add(new OfficialChartPopularityEntity
        {
            SnapshotId = snapshot.Id, ChartId = chartId, Place = 1
        });
        await context.SaveChangesAsync(cancellationToken);
        return champion.Username;
    }

    public async Task SeedRestOfOfficialRankingAsync(int rows, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var held = await context.Set<OfficialLeaderboardPlacementEntity>()
            .Join(context.Set<OfficialLeaderboardEntity>().Where(b => b.LeaderboardType == "Rating"),
                p => p.LeaderboardId, b => b.Id, (p, _) => p)
            .OrderBy(p => p.Place)
            .ToArrayAsync(cancellationToken);
        var last = held[^1];
        var players = Enumerable.Range(held.Length + 1, rows - held.Length)
            .Select(place => new OfficialPlayerEntity
                { MixId = PhoenixMixId, Username = $"RANKED#{place}", LastSeenAt = DateTimeOffset.UtcNow })
            .ToArray();
        context.Set<OfficialPlayerEntity>().AddRange(players);
        await context.SaveChangesAsync(cancellationToken);

        context.Set<OfficialLeaderboardPlacementEntity>().AddRange(players.Select((player, below) =>
            new OfficialLeaderboardPlacementEntity
            {
                SnapshotId = last.SnapshotId, LeaderboardId = last.LeaderboardId, PlayerId = player.Id,
                Place = last.Place + below + 1, Score = last.Score - below - 1
            }));
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task SeedTierListEntryAsync(string tierListName, Guid chartId, string category, int order,
        MixEnum mix = MixEnum.Phoenix, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[TierListEntry] ([Id], [TierListName], [ChartId], [MixId], [Category], [Order]) VALUES ({Guid.NewGuid()}, {tierListName}, {chartId}, {MixIds.For(mix)}, {category}, {order})",
            cancellationToken);
    }

    public async Task SeedScoringLevelAsync(Guid chartId, double scoringLevel, MixEnum mix = MixEnum.Phoenix,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[ChartScoringLevel] ([Id], [ChartId], [MixId], [ScoringLevel]) VALUES ({Guid.NewGuid()}, {chartId}, {MixIds.For(mix)}, {scoringLevel})",
            cancellationToken);
    }

    public async Task<(Guid SeasonId, Guid BoardId)> SeedMoMSeasonAsync(string name, DateTimeOffset startsAt,
        DateTimeOffset endsAt, IReadOnlyDictionary<int, int>? levelRatings = null,
        CancellationToken cancellationToken = default)
    {
        var seasonId = Guid.NewGuid();
        await using (var context = await _factory.CreateDbContextAsync(cancellationToken))
        {
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO [scores].[MoMSeason] ([Id], [Name], [StartsAt], [EndsAt], [CreatedAt]) VALUES ({seasonId}, {name}, {startsAt}, {endsAt}, {startsAt})",
                cancellationToken);
        }

        var boardId = await SeedMoMBoardAsync(seasonId, name, PhoenixMixId, levelRatings: levelRatings,
            cancellationToken: cancellationToken);
        return (seasonId, boardId);
    }

    public async Task<Guid> SeedMoMBoardAsync(Guid seasonId, string seasonName, Guid mixId, byte chartType = 1,
        IReadOnlyDictionary<int, int>? levelRatings = null, CancellationToken cancellationToken = default)
    {
        var boardId = Guid.NewGuid();
        var typeName = chartType == 1 ? "Doubles" : "Singles";
        var ratings = levelRatings == null
            ? "{}"
            : "{" + string.Join(",", levelRatings.Select(r => $"\"{r.Key}\":{r.Value}")) + "}";
        var chartTypes = levelRatings == null
            ? "{}"
            : "{\"Single\":1.0,\"Double\":1.0,\"CoOp\":0.0,\"SinglePerformance\":0.0," +
              "\"DoublePerformance\":0.0,\"HalfDouble\":0.0}";
        var songTypes = levelRatings == null
            ? "{}"
            : "{\"Arcade\":1.0,\"ShortCut\":1.0,\"FullSong\":1.0,\"Remix\":1.0}";
        var grades = levelRatings == null
            ? "{}"
            : "{\"F\":0.0,\"D\":0.0,\"C\":0.0,\"B\":0.0,\"A\":0.0,\"APlus\":0.7,\"AA\":0.8," +
              "\"AAPlus\":0.9,\"AAA\":1.0,\"AAAPlus\":1.1,\"S\":1.2,\"SPlus\":1.26,\"SS\":1.32," +
              "\"SSPlus\":1.38,\"SSS\":1.44,\"SSSPlus\":1.5}";
        var plates = levelRatings == null
            ? "{}"
            : "{\"RoughGame\":1.0,\"FairGame\":1.0,\"TalentedGame\":1.0,\"MarvelousGame\":1.0," +
              "\"SuperbGame\":1.0,\"ExtremeGame\":1.0,\"UltimateGame\":1.0,\"PerfectGame\":1.6}";
        var config = "{\"Id\":\"" + boardId + "\",\"Name\":\"March of Murlocs " + seasonName + " - " + typeName + "\"," +
                     "\"LevelRatings\":" + ratings + ",\"SongTypeModifiers\":" + songTypes + ",\"ChartTypeModifiers\":" + chartTypes + ",\"LetterGradeModifiers\":" + grades + "," +
                     "\"PlateModifiers\":" + plates + ",\"ChartModifiers\":{},\"CalculationType\":0,\"PgModifier\":1.6,\"MinimumScore\":0," +
                     "\"CustomFormula\":\"\",\"StageBreakModifier\":1.0,\"AdjustToTime\":true,\"ContinuousLetterGradeScale\":true," +
                     "\"MaxTime\":\"01:45:00\",\"AllowRepeats\":false}";
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[MoMBoard] ([Id], [SeasonId], [MixId], [ChartType], [ScoringConfig]) VALUES ({boardId}, {seasonId}, {mixId}, {chartType}, {config})",
            cancellationToken);
        return boardId;
    }

    public async Task<Guid> SeedMoMSessionAsync(Guid boardId, Guid userId, Guid chartId, int score, int points,
        DateTimeOffset publishedAt, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[MoMSession] ([Id], [BoardId], [UserId], [PublishedAt], [TotalScore], [ChartsPlayed], [RestTime], [AverageDifficulty], [AverageGrade], [LowestLevel], [HighestLevel], [CreatedAt], [UpdatedAt]) VALUES ({id}, {boardId}, {userId}, {publishedAt}, {points}, 1, {TimeSpan.FromMinutes(103).Ticks}, 24.5, 8, 24, 24, {publishedAt}, {publishedAt})",
            cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [scores].[MoMSessionChart] ([SessionId], [Ordinal], [ChartId], [Score], [Plate], [IsBroken], [SessionScore], [BonusPoints], [PlayedAt]) VALUES ({id}, 0, {chartId}, {score}, {"FairGame"}, 0, {points}, 0, NULL)",
            cancellationToken);
        return id;
    }
}
