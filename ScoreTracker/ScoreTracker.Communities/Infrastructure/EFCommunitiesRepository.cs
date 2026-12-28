using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Communities.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Infrastructure
{
    internal sealed class EFCommunitiesRepository : ICommunityRepository, ICommunityReader
    {
        private const string SystemCommunityName = "World";

        private const int LongestWidgetConfig = 2_000;

        private const string CommunityCountCacheKey = $"{nameof(EFCommunitiesRepository)}_NonRegionalCount";

        private readonly IMemoryCache _cache;
        private readonly IDbContextFactory<ChartAttemptDbContext> _factory;
        private readonly IPlayerStatsReader _playerStats;
        private readonly IScoreReader _scores;
        private readonly IDateTimeOffsetAccessor _dateTime;

        public EFCommunitiesRepository(IDbContextFactory<ChartAttemptDbContext> factory,
            IPlayerStatsReader playerStats, IScoreReader scores, IMemoryCache cache,
            IDateTimeOffsetAccessor dateTime)
        {
            _factory = factory;
            _playerStats = playerStats;
            _scores = scores;
            _cache = cache;
            _dateTime = dateTime;
        }

        public async Task<int> CountNonRegionalCommunities(CancellationToken cancellationToken)
        {
            return await _cache.GetOrCreateAsync(CommunityCountCacheKey, async cache =>
            {
                cache.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6);
                await using var database = await _factory.CreateDbContextAsync(cancellationToken);
                return await database.Set<CommunityEntity>()
                    .CountAsync(c => !c.IsRegional, cancellationToken);
            });
        }

        public async Task<Name?> GetCommunityByInviteCode(Guid inviteCode, CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            return await (from ci in database.Set<CommunityInviteCodeEntity>()
                where ci.InviteCode == inviteCode
                join c in database.Set<CommunityEntity>() on ci.CommunityId equals c.Id
                select c.Name).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task SaveCommunity(Community community, CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var communityString = community.Name.ToString();
            var entity =
                await database.Set<CommunityEntity>().FirstOrDefaultAsync(c => c.Name == communityString, cancellationToken);
            var communityId = entity?.Id;
            if (communityId == null || entity == null)
            {
                communityId = Guid.NewGuid();
                await database.Set<CommunityEntity>().AddAsync(new CommunityEntity
                {
                    Id = communityId.Value,
                    Name = communityString,
                    OwningUserId = community.OwnerId,
                    IsRegional = community.IsRegional,
                    PrivacyType = community.PrivacyType.ToString(),
                    DefaultAdminPermissions = (int)community.DefaultAdminPermissions,
                    DefaultLanguage = community.DefaultLanguage
                }, cancellationToken);
            }
            else
            {
                entity.PrivacyType = community.PrivacyType.ToString();
                entity.OwningUserId = community.OwnerId;
                entity.IsRegional = community.IsRegional;
                entity.DefaultAdminPermissions = (int)community.DefaultAdminPermissions;
                entity.DefaultLanguage = community.DefaultLanguage;
            }

            var desiredMembers = community.Members.ToDictionary(m => m.UserId);
            var memberEntities = await database.Set<CommunityMembershipEntity>().Where(cm => cm.CommunityId == communityId.Value)
                .ToArrayAsync(cancellationToken);
            var existingSet = memberEntities.Select(m => m.UserId).Distinct().ToHashSet();
            var toDelete = memberEntities.Where(e => !desiredMembers.ContainsKey(e.UserId)).ToArray();
            foreach (var existing in memberEntities)
            {
                if (!desiredMembers.TryGetValue(existing.UserId, out var member)) continue;
                existing.Role = member.Role.ToString();
                existing.Permissions = (int)member.Permissions;
                existing.GrantedByUserId = member.GrantedBy;
                existing.JoinedAt ??= member.JoinedAt ?? _dateTime.Now;
            }

            var toCreate = desiredMembers.Values.Where(m => !existingSet.Contains(m.UserId)).Select(m =>
                new CommunityMembershipEntity
                {
                    Id = Guid.NewGuid(),
                    CommunityId = communityId.Value,
                    UserId = m.UserId,
                    Role = m.Role.ToString(),
                    Permissions = (int)m.Permissions,
                    GrantedByUserId = m.GrantedBy,
                    JoinedAt = m.JoinedAt ?? _dateTime.Now
                }).ToArray();
            database.Set<CommunityMembershipEntity>().RemoveRange(toDelete);
            await database.Set<CommunityMembershipEntity>().AddRangeAsync(toCreate, cancellationToken);

            var codeEntities = await database.Set<CommunityInviteCodeEntity>().Where(ci => ci.CommunityId == communityId.Value)
                .ToArrayAsync(cancellationToken);
            var existingCodeSet = codeEntities.Select(c => c.InviteCode).Distinct().ToHashSet();
            var deleteCodes = codeEntities.Where(e => !community.InviteCodes.ContainsKey(e.InviteCode)).ToArray();
            var createCodes = community.InviteCodes.Where(kv => !existingCodeSet.Contains(kv.Key)).Select(m =>
                new CommunityInviteCodeEntity
                {
                    InviteCode = m.Key,
                    CommunityId = communityId.Value,
                    ExpirationDate = m.Value?.ToDateTime(TimeOnly.MinValue)
                }).ToArray();
            database.Set<CommunityInviteCodeEntity>().RemoveRange(deleteCodes);
            await database.Set<CommunityInviteCodeEntity>().AddRangeAsync(createCodes, cancellationToken);

            var channelEntities = await database.Set<CommunityChannelEntity>().Where(cc => cc.CommunityId == communityId.Value)
                .ToArrayAsync(cancellationToken);
            var channelIdSet = channelEntities.Select(e => e.ChannelId).ToHashSet();
            var newChannels = community.Channels.ToDictionary(c => c.ChannelId);
            foreach (var channelEntity in channelEntities)
                if (!newChannels.ContainsKey(channelEntity.ChannelId))
                    database.Set<CommunityChannelEntity>().Remove(channelEntity);
                else
                    channelEntity.Culture = newChannels[channelEntity.ChannelId].Culture;

            var toCreateChannels = community.Channels.Where(s => !channelIdSet.Contains(s.ChannelId))
                .Select(s => new CommunityChannelEntity
                {
                    Id = Guid.NewGuid(),
                    ChannelId = s.ChannelId,
                    CommunityId = communityId.Value,
                    Culture = s.Culture
                }).ToArray();

            await database.Set<CommunityChannelEntity>().AddRangeAsync(toCreateChannels, cancellationToken);


            await database.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> AddMembership(Name communityName, Guid userId, CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var communityId = await FindCommunityId(database, communityName, cancellationToken);
            if (communityId == null) return false;

            if (await HoldsARow(database, communityId.Value, userId, cancellationToken)) return false;

            await database.Set<CommunityMembershipEntity>().AddAsync(new CommunityMembershipEntity
            {
                Id = Guid.NewGuid(),
                CommunityId = communityId.Value,
                UserId = userId,
                Role = nameof(CommunityRole.Member),
                Permissions = (int)CommunityPermission.None,
                GrantedByUserId = null,
                JoinedAt = _dateTime.Now
            }, cancellationToken);

            try
            {
                await database.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch (DbUpdateException)
            {
                database.ChangeTracker.Clear();
                if (await HoldsARow(database, communityId.Value, userId, cancellationToken)) return false;
                throw;
            }
        }

        public async Task RemoveMembership(Name communityName, Guid userId, CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var name = communityName.ToString();
            var community = await database.Set<CommunityEntity>().Where(c => c.Name == name)
                .Select(c => new { c.Id, c.OwningUserId }).FirstOrDefaultAsync(cancellationToken);
            if (community == null || community.OwningUserId == userId) return;

            var banned = nameof(CommunityRole.Banned);
            var rows = await database.Set<CommunityMembershipEntity>()
                .Where(m => m.CommunityId == community.Id && m.UserId == userId && m.Role != banned)
                .ToArrayAsync(cancellationToken);
            if (rows.Length == 0) return;

            database.Set<CommunityMembershipEntity>().RemoveRange(rows);
            await database.SaveChangesAsync(cancellationToken);
        }

        private static async Task<Guid?> FindCommunityId(ChartAttemptDbContext database, Name communityName,
            CancellationToken cancellationToken)
        {
            var name = communityName.ToString();
            return await database.Set<CommunityEntity>().Where(c => c.Name == name)
                .Select(c => (Guid?)c.Id).FirstOrDefaultAsync(cancellationToken);
        }

        private static async Task<bool> HoldsARow(ChartAttemptDbContext database, Guid communityId, Guid userId,
            CancellationToken cancellationToken)
        {
            return await database.Set<CommunityMembershipEntity>().AsNoTracking()
                .AnyAsync(m => m.CommunityId == communityId && m.UserId == userId, cancellationToken);
        }

        public async Task<IReadOnlyList<ChannelCommunityInfo>> GetChannelCommunities(ulong channelId,
            CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var rows = await (from cc in database.Set<CommunityChannelEntity>()
                where cc.ChannelId == channelId
                join c in database.Set<CommunityEntity>() on cc.CommunityId equals c.Id
                select new { c.Name, c.IsRegional, cc.Culture }).ToArrayAsync(cancellationToken);
            return rows.Select(r => new ChannelCommunityInfo(Name.From(r.Name), r.IsRegional, r.Culture)).ToArray();
        }

        public async Task<IEnumerable<CommunityOverviewRecord>> GetCommunities(Guid userId,
            CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var banned = nameof(CommunityRole.Banned);
            return (await (from cm in database.Set<CommunityMembershipEntity>()
                where cm.UserId == userId && cm.Role != banned
                join c in database.Set<CommunityEntity>() on cm.CommunityId equals c.Id
                join members in database.Set<CommunityMembershipEntity>() on c.Id equals members.CommunityId
                group c by new { c.Id, c.Name, c.IsRegional, c.PrivacyType, cm.UserId }
                into g
                select new
                {
                    g.Key.Id,
                    g.Key.Name,
                    g.Key.IsRegional,
                    g.Key.PrivacyType,
                    Count = g.Count()
                }).ToArrayAsync(cancellationToken)).Select(g =>
                new CommunityOverviewRecord(g.Name, Enum.Parse<CommunityPrivacyType>(g.PrivacyType),
                    g.Count, g.IsRegional, g.Id));
        }

        async Task<IEnumerable<CommunityOverviewRecord>> ICommunityReader.GetUserCommunities(Guid userId,
            CancellationToken cancellationToken)
        {
            return (await GetCommunities(userId, cancellationToken)).Where(c => !c.IsBigRegionOrState).ToArray();
        }

        async Task<IEnumerable<OwnedCommunityRecord>> ICommunityReader.GetOwnedCommunities(Guid userId,
            CancellationToken cancellationToken)
        {
            var adminRole = CommunityRole.Admin.ToString();
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            return await (from c in database.Set<CommunityEntity>()
                where c.OwningUserId == userId && !c.IsRegional && c.Name != SystemCommunityName
                select new OwnedCommunityRecord(
                    Name.From(c.Name),
                    database.Set<CommunityMembershipEntity>().Count(m => m.CommunityId == c.Id),
                    database.Set<CommunityMembershipEntity>()
                        .Count(m => m.CommunityId == c.Id && m.Role == adminRole))).ToArrayAsync(cancellationToken);
        }

        async Task<IReadOnlyList<PlayerMadeCommunity>> ICommunityReader.GetPlayerMadeCommunities(
            CancellationToken cancellationToken)
        {
            var banned = nameof(CommunityRole.Banned);
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var rows = await (from c in database.Set<CommunityEntity>()
                where !c.IsRegional && c.Name != SystemCommunityName
                join m in database.Set<CommunityMembershipEntity>() on c.Id equals m.CommunityId
                where m.Role != banned
                select new { c.Id, m.UserId }).ToArrayAsync(cancellationToken);
            return rows.GroupBy(r => r.Id)
                .Select(c => new PlayerMadeCommunity(c.Key, c.Select(r => r.UserId).ToArray()))
                .ToArray();
        }

        async Task<IReadOnlyList<ReadableCommunity>> ICommunityReader.GetPlayerMadeCommunitiesReadBy(Guid? viewerId,
            CancellationToken cancellationToken)
        {
            var banned = nameof(CommunityRole.Banned);
            var isPrivate = nameof(CommunityPrivacyType.Private);
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            return await database.Set<CommunityEntity>()
                .Where(c => !c.IsRegional && c.Name != SystemCommunityName && (c.PrivacyType != isPrivate ||
                    database.Set<CommunityMembershipEntity>().Any(m =>
                        m.CommunityId == c.Id && m.UserId == viewerId && m.Role != banned)))
                .Select(c => new ReadableCommunity(c.Id, Name.From(c.Name), c.PrivacyType == isPrivate))
                .ToArrayAsync(cancellationToken);
        }

        async Task<IReadOnlyDictionary<Name, IReadOnlyList<Guid>>> ICommunityReader.GetUserCommunityMembers(
            Guid userId, CancellationToken cancellationToken)
        {
            var banned = nameof(CommunityRole.Banned);
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var rows = await (from mine in database.Set<CommunityMembershipEntity>()
                where mine.UserId == userId && mine.Role != banned
                join c in database.Set<CommunityEntity>() on mine.CommunityId equals c.Id
                where !c.IsRegional && c.Name != SystemCommunityName
                join member in database.Set<CommunityMembershipEntity>() on c.Id equals member.CommunityId
                where member.Role != banned
                select new { c.Name, member.UserId }).ToArrayAsync(cancellationToken);

            return rows.GroupBy(r => r.Name)
                .ToDictionary(g => Name.From(g.Key),
                    g => (IReadOnlyList<Guid>)g.Select(r => r.UserId).Distinct().ToArray());
        }

        async Task<IEnumerable<Guid>> ICommunityReader.GetMembers(Name communityName,
            CancellationToken cancellationToken)
        {
            var nameString = communityName.ToString();
            var banned = nameof(CommunityRole.Banned);
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            return await (from c in database.Set<CommunityEntity>()
                where c.Name == nameString
                join cm in database.Set<CommunityMembershipEntity>() on c.Id equals cm.CommunityId
                where cm.Role != banned
                select cm.UserId).ToArrayAsync(cancellationToken);
        }

        public async Task<IEnumerable<CommunityOverviewRecord>> GetPublicCommunities(
            CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var publicTypes = new[]
                { CommunityPrivacyType.Public.ToString(), CommunityPrivacyType.PublicWithCode.ToString() };
            return (await (from c in database.Set<CommunityEntity>()
                where publicTypes.Contains(c.PrivacyType)
                join members in database.Set<CommunityMembershipEntity>() on c.Id equals members.CommunityId
                group c by new { c.Id, c.Name, c.PrivacyType, c.IsRegional }
                into g
                select new
                {
                    g.Key.Id,
                    g.Key.Name,
                    g.Key.IsRegional,
                    g.Key.PrivacyType,
                    Count = g.Count()
                }).ToArrayAsync(cancellationToken)).Select(g =>
                new CommunityOverviewRecord(g.Name, Enum.Parse<CommunityPrivacyType>(g.PrivacyType),
                    g.Count, g.IsRegional, g.Id));
        }

        public async Task<IEnumerable<CommunityLeaderboardRecord>> GetLeaderboard(MixEnum mix, Name communityName,
            CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var nameString = communityName.ToString();
            var members = await (from c in database.Set<CommunityEntity>()
                    where c.Name == nameString
                    join cm in database.Set<CommunityMembershipEntity>() on c.Id equals cm.CommunityId
                    join u in database.User on cm.UserId equals u.Id
                    select new { u.Id, u.Name, u.IsPublic, u.ProfileImage })
                .ToArrayAsync(cancellationToken);

            if (mix.UsesLegacyScoring())
            {
                var totals = await _scores.GetLegacyTotals(mix, members.Select(m => m.Id).Distinct(),
                    cancellationToken);
                return members.Where(m => totals.ContainsKey(m.Id))
                    .Select(m => CommunityLeaderboardRecord.ForLegacy(m.Name, m.IsPublic,
                        new Uri(m.ProfileImage, UriKind.Absolute), m.Id, totals[m.Id]))
                    .ToArray();
            }

            var stats = (await _playerStats.GetStats(mix, members.Select(m => m.Id).Distinct(), cancellationToken))
                .ToDictionary(s => s.UserId);

            return members.Where(m => stats.ContainsKey(m.Id))
                .Select(m =>
                {
                    var ps = stats[m.Id];
                    return new CommunityLeaderboardRecord(m.Name, m.IsPublic,
                        new Uri(m.ProfileImage, UriKind.Absolute), m.Id,
                        ps.TotalRating, ps.HighestLevel, ps.ClearCount,
                        ps.CoOpRating, ps.CoOpScore, ps.SkillRating, ps.SkillScore, ps.SkillLevel,
                        ps.SinglesRating, ps.SinglesScore, ps.SinglesLevel, ps.DoublesRating,
                        ps.DoublesScore, ps.DoublesLevel, ps.CompetitiveLevel, ps.SinglesCompetitiveLevel,
                        ps.DoublesCompetitiveLevel);
                }).ToArray();
        }

        public async Task<Guid?> GetCommunityId(Name communityName, CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var nameString = communityName.ToString();
            return await database.Set<CommunityEntity>().Where(c => c.Name == nameString)
                .Select(c => (Guid?)c.Id).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<Name?> FindPlace(string place, CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var untilLive = Places.NameUntilLive(place);
            return await database.Set<CommunityEntity>()
                .Where(c => c.IsRegional && (c.Name == place || c.Name == untilLive))
                .Select(c => c.Name).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<bool> IsNamedLikeAPlace(Name name, CancellationToken cancellationToken)
        {
            var (places, typed) = (JsonSerializer.Serialize(Places.Names), name.ToString());
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            return await database.Database.SqlQuery<int>($"""
                SELECT 1 AS [Value] FROM OPENJSON({places}) WITH ([Name] nvarchar(450) '$') AS place
                WHERE place.[Name] = {typed} COLLATE DATABASE_DEFAULT
                """).AnyAsync(cancellationToken);
        }

        public async Task FillBigRegions(CancellationToken cancellationToken)
        {
            var lies = JsonSerializer.Serialize(Places.All.Where(place => place.BigRegion != null).Select(place => new
            {
                Country = place.Name, Region = place.BigRegion, UntilLive = Places.NameUntilLive(place.BigRegion!)
            }));
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            await database.Database.ExecuteSqlAsync($"""
                DECLARE @lies TABLE (Country nvarchar(450), Region nvarchar(450), UntilLive nvarchar(450));
                INSERT INTO @lies SELECT Country, Region, UntilLive FROM OPENJSON({lies})
                    WITH (Country nvarchar(450), Region nvarchar(450), UntilLive nvarchar(450));

                INSERT INTO [scores].[Community]
                    ([Id], [Name], [OwningUserId], [PrivacyType], [IsRegional], [DefaultAdminPermissions])
                SELECT NEWID(), region.UntilLive, {Guid.Empty}, N'Public', 1, {(int)Community.DefaultAdminPermissionsSeed}
                FROM (SELECT DISTINCT Region, UntilLive FROM @lies) AS region
                WHERE NOT EXISTS (
                    SELECT 1 FROM [scores].[Community] AS taken
                    WHERE taken.[Name] = region.UntilLive OR (taken.[IsRegional] = 1 AND taken.[Name] = region.Region));

                INSERT INTO [scores].[CommunityMembership]
                    ([Id], [CommunityId], [UserId], [Role], [Permissions], [JoinedAt])
                SELECT NEWID(), region.[Id], player.[Id], N'Member', 0, {_dateTime.Now}
                FROM [scores].[User] AS player
                JOIN @lies AS lies ON lies.Country = player.[CountryName]
                JOIN [scores].[Community] AS region
                    ON region.[IsRegional] = 1 AND region.[Name] IN (lies.Region, lies.UntilLive)
                WHERE EXISTS (
                    SELECT 1 FROM [scores].[CommunityMembership] AS at_home
                    JOIN [scores].[Community] AS country ON country.[Id] = at_home.[CommunityId]
                    WHERE at_home.[UserId] = player.[Id] AND country.[Name] = player.[CountryName]
                      AND at_home.[Role] <> N'Banned')
                  AND NOT EXISTS (
                    SELECT 1 FROM [scores].[CommunityMembership] AS already
                    WHERE already.[CommunityId] = region.[Id] AND already.[UserId] = player.[Id]);
                """, cancellationToken);
        }

        public async Task GivePlacesTheirNames(CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            var communities = database.Set<CommunityEntity>();
            var renamed = new List<NewName>();

            foreach (var community in await communities.Where(c => !c.IsRegional && Places.Names.Contains(c.Name))
                         .ToArrayAsync(cancellationToken))
            {
                var (again, name) = (1, PlayersCommunity.NamedLike(community.Name));
                while (await communities.AnyAsync(c => c.Name == name, cancellationToken))
                    name = PlayersCommunity.NamedLike(community.Name, ++again);
                Rename(community, name);
                await database.SaveChangesAsync(cancellationToken);
            }

            var kept = await communities.Where(c => c.IsRegional).ToArrayAsync(cancellationToken);
            var taken = kept.Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var community in kept)
                if (Places.Of(community.Name, true) is { } place && taken.Add(place.Name))
                    Rename(community, place.Name);
            if (renamed.Count == 0) return;

            await database.SaveChangesAsync(cancellationToken);
            await RenameInTheWinsWidgets(database, renamed, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return;

            void Rename(CommunityEntity community, string name)
            {
                renamed.Add(new NewName(community.Name, name));
                community.Name = name;
            }
        }

        private static async Task RenameInTheWinsWidgets(ChartAttemptDbContext database,
            IEnumerable<NewName> renamed, CancellationToken cancellationToken)
        {
            var names = JsonSerializer.Serialize(renamed);
            var newNames = (await database.Database.SqlQuery<NewName>($"""
                SELECT pick.[value] AS [Was], renamed.[Is] FROM [scores].[HomePageWidget] AS widget
                CROSS APPLY OPENJSON(IIF(ISJSON(widget.[ConfigJson]) = 1, widget.[ConfigJson], NULL), '$.communities') AS pick
                JOIN OPENJSON({names}) WITH ([Was] nvarchar(450), [Is] nvarchar(450)) AS renamed
                    ON renamed.[Was] = pick.[value] COLLATE DATABASE_DEFAULT
                WHERE widget.[WidgetType] = 'community-highlights' AND pick.[type] = 1
                """).ToArrayAsync(cancellationToken)).ToLookup(pick => pick.Was, pick => pick.Is);
            var widgets = await database.Database.SqlQuery<WinsWidget>($"""
                SELECT [Id], [ConfigJson] FROM [scores].[HomePageWidget]
                WHERE [WidgetType] = 'community-highlights' AND ISJSON([ConfigJson]) = 1
                """).ToArrayAsync(cancellationToken);
            foreach (var widget in widgets)
            {
                if (JsonNode.Parse(widget.ConfigJson) is not JsonObject config ||
                    config["communities"] is not JsonArray picked) continue;

                var changed = false;
                for (var at = 0; at < picked.Count; at++)
                {
                    if (picked[at] is not JsonValue pick || !pick.TryGetValue<string>(out var name) ||
                        !newNames.Contains(name)) continue;
                    picked[at] = newNames[name].First();
                    changed = true;
                }

                if (!changed) continue;
                var json = config.ToJsonString();
                if (json.Length > LongestWidgetConfig) continue;
                await database.Database.ExecuteSqlAsync(
                    $"UPDATE [scores].[HomePageWidget] SET [ConfigJson] = {json} WHERE [Id] = {widget.Id}",
                    cancellationToken);
            }
        }

        private sealed record WinsWidget(Guid Id, string ConfigJson);

        private sealed record NewName(string Was, string Is);

        public async Task<Community?> GetCommunityByName(Name communityName, CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var nameString = communityName.ToString();
            var entity = await database.Set<CommunityEntity>().FirstOrDefaultAsync(c => c.Name == nameString, cancellationToken);
            if (entity == null) return null;

            var members = await database.Set<CommunityMembershipEntity>().Where(cm => cm.CommunityId == entity.Id)
                .ToArrayAsync(cancellationToken);
            var invites = await database.Set<CommunityInviteCodeEntity>().Where(cm => cm.CommunityId == entity.Id)
                .ToArrayAsync(cancellationToken);

            var channels = await database.Set<CommunityChannelEntity>().Where(cm => cm.CommunityId == entity.Id)
                .ToArrayAsync(cancellationToken);

            return new Community(entity.Name, entity.OwningUserId, Enum.Parse<CommunityPrivacyType>(entity.PrivacyType),
                members.Select(c => new CommunityMember(c.UserId,
                    Enum.TryParse<CommunityRole>(c.Role, out var role) ? role : CommunityRole.Member,
                    (CommunityPermission)c.Permissions, c.GrantedByUserId, c.JoinedAt)),
                channels.Select(c => new Community.ChannelConfiguration(c.ChannelId, c.Culture)),
                invites.ToDictionary(i => i.InviteCode,
                    i => i.ExpirationDate == null
                        ? null
                        : (DateOnly?)new DateOnly(i.ExpirationDate.Value.Year, i.ExpirationDate.Value.Month,
                            i.ExpirationDate.Value.Day)), entity.IsRegional,
                (CommunityPermission)entity.DefaultAdminPermissions, entity.DefaultLanguage);
        }

        public async Task<Guid?> DeleteCommunity(Name communityName, CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var nameString = communityName.ToString();
            var entity = await database.Set<CommunityEntity>()
                .FirstOrDefaultAsync(c => c.Name == nameString, cancellationToken);
            if (entity == null) return null;
            var id = entity.Id;

            await database.Set<CommunityMembershipEntity>().Where(m => m.CommunityId == id)
                .ExecuteDeleteAsync(cancellationToken);
            await database.Set<CommunityInviteCodeEntity>().Where(m => m.CommunityId == id)
                .ExecuteDeleteAsync(cancellationToken);
            await database.Set<CommunityChannelEntity>().Where(m => m.CommunityId == id)
                .ExecuteDeleteAsync(cancellationToken);
            await database.Set<CommunityHighlightEntity>().Where(m => m.CommunityId == id)
                .ExecuteDeleteAsync(cancellationToken);
            await database.Set<CommunityEntity>().Where(c => c.Id == id)
                .ExecuteDeleteAsync(cancellationToken);

            _cache.Remove(CommunityCountCacheKey);

            return id;
        }

        public async Task<IEnumerable<CommunityCompetitiveRangeRecord>> GetCompetitiveRanges(MixEnum mix,
            CancellationToken cancellationToken)
        {
            return (await _cache.GetOrCreateAsync(CacheKeys.Mix(nameof(EFCommunitiesRepository), mix, "CompRanges"),
                async cache =>
                {
                    cache.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24);
                    await using var database = await _factory.CreateDbContextAsync(cancellationToken);
                    var memberships = await (from cm in database.Set<CommunityMembershipEntity>()
                        where cm.Role != nameof(CommunityRole.Banned)
                        join c in database.Set<CommunityEntity>() on cm.CommunityId equals c.Id
                        select new { c.Name, cm.UserId }).ToArrayAsync(cancellationToken);

                    var stats = new Dictionary<Guid, PlayerStatsRecord>();
                    foreach (var chunk in memberships.Select(m => m.UserId).Distinct().Chunk(1000))
                    foreach (var stat in await _playerStats.GetStats(mix, chunk, cancellationToken))
                        stats[stat.UserId] = stat;

                    return memberships.GroupBy(m => m.Name)
                        .Select(g =>
                        {
                            var singles = g.Select(m => stats.GetValueOrDefault(m.UserId))
                                .Where(s => s is { SinglesCompetitiveLevel: >= 5 })
                                .Select(s => s!.SinglesCompetitiveLevel).ToArray();
                            var doubles = g.Select(m => stats.GetValueOrDefault(m.UserId))
                                .Where(s => s is { DoublesCompetitiveLevel: >= 5 })
                                .Select(s => s!.DoublesCompetitiveLevel).ToArray();
                            return new CommunityCompetitiveRangeRecord(g.Key,
                                singles.Length > 0 ? singles.Min() : null,
                                singles.Length > 0 ? singles.Max() : null,
                                doubles.Length > 0 ? doubles.Min() : null,
                                doubles.Length > 0 ? doubles.Max() : null);
                        })
                        .Where(r => r.SinglesMin != null || r.DoublesMin != null)
                        .ToArray();
                }))!;
        }

        public async Task<IEnumerable<MyCommunityRoleRecord>> GetUserRoles(Guid userId,
            CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var rows = await (from cm in database.Set<CommunityMembershipEntity>()
                    where cm.UserId == userId
                    join c in database.Set<CommunityEntity>() on cm.CommunityId equals c.Id
                    select new { c.Id, c.Name, c.OwningUserId, cm.Role, cm.Permissions })
                .ToArrayAsync(cancellationToken);

            return rows.Select(r =>
            {
                var stored = Enum.TryParse<CommunityRole>(r.Role, out var parsed)
                    ? parsed
                    : CommunityRole.Member;
                var (role, permissions) = Standing(userId, r.OwningUserId, stored,
                    (CommunityPermission)r.Permissions);
                return new MyCommunityRoleRecord(r.Id, r.Name, role, permissions);
            }).ToArray();
        }

        public async Task<IReadOnlyList<CommunityOnRecord>> GetEverybody(CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var banned = nameof(CommunityRole.Banned);
            var rows = await (from member in database.Set<CommunityMembershipEntity>()
                    where member.Role != banned
                    join community in database.Set<CommunityEntity>() on member.CommunityId equals community.Id
                    join user in database.User on member.UserId equals user.Id
                    select new
                    {
                        community.Id, community.Name, community.PrivacyType, community.IsRegional,
                        community.OwningUserId, member.UserId, member.Role, user.IsPublic, user.CountryName, user.State
                    })
                .ToArrayAsync(cancellationToken);

            return rows.GroupBy(r => (r.Id, r.Name, r.PrivacyType, r.IsRegional))
                .Select(c => new CommunityOnRecord(c.Key.Id, Enum.Parse<CommunityPrivacyType>(c.Key.PrivacyType),
                    new CommunityPeople(c.Key.Name, c.Key.IsRegional, c.Select(r => new CommunityPerson(r.UserId,
                        Standing(r.UserId, r.OwningUserId,
                            Enum.TryParse<CommunityRole>(r.Role, out var role) ? role : CommunityRole.Member,
                            CommunityPermission.None).Role,
                        r.IsPublic, r.CountryName, r.State == null ? null : UsState.From(r.State))).ToArray())))
                .ToArray();
        }

        private static (CommunityRole Role, CommunityPermission Permissions) Standing(Guid userId,
            Guid owningUserId, CommunityRole stored, CommunityPermission storedPermissions)
        {
            if (stored == CommunityRole.Banned) return (CommunityRole.Banned, CommunityPermission.None);
            if (userId != Guid.Empty && userId == owningUserId)
                return (CommunityRole.Creator, CommunityPermission.All);
            return stored == CommunityRole.Admin
                ? (CommunityRole.Admin, storedPermissions)
                : (CommunityRole.Member, CommunityPermission.None);
        }

        public async Task<IEnumerable<CommunityMemberRoleRecord>> GetMemberRoles(Guid communityId,
            CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var rows = await database.Set<CommunityMembershipEntity>()
                .Where(cm => cm.CommunityId == communityId)
                .Select(cm => new { cm.UserId, cm.Role })
                .ToArrayAsync(cancellationToken);

            return rows.Select(r => new CommunityMemberRoleRecord(r.UserId,
                Enum.TryParse<CommunityRole>(r.Role, out var role) ? role : CommunityRole.Member)).ToArray();
        }

        public async Task<IReadOnlyDictionary<Guid, Name>> GetCommunityNames(
            IReadOnlyCollection<Guid> communityIds, CancellationToken cancellationToken)
        {
            if (communityIds.Count == 0) return new Dictionary<Guid, Name>();

            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var rows = await database.Set<CommunityEntity>()
                .Where(c => communityIds.Contains(c.Id))
                .Select(c => new { c.Id, c.Name })
                .ToArrayAsync(cancellationToken);

            return rows.ToDictionary(r => r.Id, r => Name.From(r.Name));
        }

        public async Task<IEnumerable<CommunityMemberRecord>> GetRoster(Name communityName,
            CancellationToken cancellationToken)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var nameString = communityName.ToString();
            var rows = await (from c in database.Set<CommunityEntity>()
                    where c.Name == nameString
                    join cm in database.Set<CommunityMembershipEntity>() on c.Id equals cm.CommunityId
                    join u in database.User on cm.UserId equals u.Id
                    select new { cm.UserId, u.Name, u.ProfileImage, cm.Role, cm.Permissions, u.IsPublic })
                .ToArrayAsync(cancellationToken);

            return rows.Select(r => new CommunityMemberRecord(r.UserId, r.Name,
                new Uri(r.ProfileImage, UriKind.Absolute),
                Enum.TryParse<CommunityRole>(r.Role, out var role) ? role : CommunityRole.Member,
                (CommunityPermission)r.Permissions, r.IsPublic)).ToArray();
        }
    }
}
