using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoreTracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class BigRegions : Migration
    {
        public const string Sql = """
            DECLARE @regions TABLE (Id uniqueidentifier, Name nvarchar(450));
            INSERT INTO @regions VALUES
                ('176294F2-BE66-4C77-9945-402D4658BCFE', N'Latin America (Region)'),
                ('2558E2CD-AA84-4334-9DD4-A713CFC2EF45', N'Europe (Region)'),
                ('C465F0C1-8850-466D-A36B-31C8660F8E46', N'Middle East and Africa (Region)'),
                ('E4510BFF-6FD0-4B31-B40C-C034929BEECB', N'Asia (Region)'),
                ('1B618446-9504-47A7-A9B6-268971C7793B', N'Oceania (Region)');

            DECLARE @lies TABLE (RegionId uniqueidentifier, Country nvarchar(450));
            INSERT INTO @lies SELECT '176294F2-BE66-4C77-9945-402D4658BCFE', Country FROM (VALUES
                (N'Argentina'), (N'Bolivia'), (N'Brazil'), (N'Chile'), (N'Colombia'),
                (N'Costa Rica'), (N'Dominican Republic'), (N'El Salvador'), (N'Guatemala'), (N'Honduras'),
                (N'Jamaica'), (N'Mexico'), (N'Nicaragua'), (N'Peru'), (N'Uruguay')) AS inside (Country);
            INSERT INTO @lies SELECT '2558E2CD-AA84-4334-9DD4-A713CFC2EF45', Country FROM (VALUES
                (N'Austria'), (N'Belgium'), (N'Bulgaria'), (N'Czech Republic'), (N'Denmark'),
                (N'Finland'), (N'France'), (N'Germany'), (N'Greece'), (N'Hungary'),
                (N'Iceland'), (N'Ireland'), (N'Italy'), (N'Netherlands'), (N'Poland'),
                (N'Portugal'), (N'Romania'), (N'Russia'), (N'Scotland'), (N'Spain'),
                (N'Sweden'), (N'Switzerland'), (N'Ukraine'), (N'United Kingdom')) AS inside (Country);
            INSERT INTO @lies SELECT 'C465F0C1-8850-466D-A36B-31C8660F8E46', Country FROM (VALUES
                (N'Algeria'), (N'Bahrain'), (N'Côte d’Ivoire'), (N'Egypt'), (N'Ethiopia'),
                (N'Ghana'), (N'Guinea'), (N'Iran'), (N'Israel'), (N'Jordan'),
                (N'Kenya'), (N'Kuwait'), (N'Malawi'), (N'Morocco'), (N'Nigeria'),
                (N'Oman'), (N'Saudi Arabia'), (N'South Africa'), (N'Tanzania'), (N'Yemen'),
                (N'Zambia')) AS inside (Country);
            INSERT INTO @lies SELECT 'E4510BFF-6FD0-4B31-B40C-C034929BEECB', Country FROM (VALUES
                (N'Bangladesh'), (N'Bhutan'), (N'Cambodia'), (N'China'), (N'Hongkong'),
                (N'India'), (N'Indonesia'), (N'Japan'), (N'Kazakhstan'), (N'Korea'),
                (N'Laos'), (N'Malaysia'), (N'Maldives'), (N'Mongolia'), (N'Myanmar'),
                (N'Nepal'), (N'North Korea'), (N'Pakistan'), (N'Philippines'), (N'Singapore'),
                (N'Sri Lanka'), (N'Taiwan'), (N'Thailand'), (N'Uzbekistan'), (N'Vietnam')) AS inside (Country);
            INSERT INTO @lies SELECT '1B618446-9504-47A7-A9B6-268971C7793B', Country FROM (VALUES
                (N'Australia'), (N'Fiji'), (N'New Zealand'), (N'Papua New Guinea'), (N'Samoa')) AS inside (Country);

            INSERT INTO [scores].[Community]
                ([Id], [Name], [OwningUserId], [PrivacyType], [IsRegional], [DefaultAdminPermissions])
            SELECT region.Id, region.Name, '00000000-0000-0000-0000-000000000000', N'Public', 1, 29
            FROM @regions AS region
            WHERE NOT EXISTS (SELECT 1 FROM [scores].[Community] AS taken WHERE taken.[Name] = region.Name);

            INSERT INTO [scores].[CommunityMembership]
                ([Id], [CommunityId], [UserId], [Role], [Permissions], [JoinedAt])
            SELECT NEWID(), region.[Id], player.[Id], N'Member', 0, TODATETIMEOFFSET(SYSUTCDATETIME(), 0)
            FROM [scores].[User] AS player
            JOIN @lies AS lies ON lies.Country = player.[CountryName]
            JOIN [scores].[Community] AS region ON region.[Id] = lies.RegionId
            WHERE EXISTS (
                SELECT 1 FROM [scores].[CommunityMembership] AS at_home
                JOIN [scores].[Community] AS country ON country.[Id] = at_home.[CommunityId]
                WHERE at_home.[UserId] = player.[Id] AND country.[Name] = player.[CountryName]
                  AND at_home.[Role] <> N'Banned');
            """;

        public const string UndoSql = """
            DECLARE @regions TABLE (Id uniqueidentifier);
            INSERT INTO @regions VALUES
                ('176294F2-BE66-4C77-9945-402D4658BCFE'),
                ('2558E2CD-AA84-4334-9DD4-A713CFC2EF45'),
                ('C465F0C1-8850-466D-A36B-31C8660F8E46'),
                ('E4510BFF-6FD0-4B31-B40C-C034929BEECB'),
                ('1B618446-9504-47A7-A9B6-268971C7793B');

            DELETE FROM [scores].[CommunityMembership] WHERE [CommunityId] IN (SELECT Id FROM @regions);
            DELETE FROM [scores].[CommunityHighlight] WHERE [CommunityId] IN (SELECT Id FROM @regions);
            DELETE FROM [scores].[CommunityChannel] WHERE [CommunityId] IN (SELECT Id FROM @regions);
            DELETE FROM [scores].[Community] WHERE [Id] IN (SELECT Id FROM @regions);
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(Sql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(UndoSql);
        }
    }
}
