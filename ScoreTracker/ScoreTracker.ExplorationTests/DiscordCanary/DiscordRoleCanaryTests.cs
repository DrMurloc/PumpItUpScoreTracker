using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ScoreTracker.Data.Clients;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.ExplorationTests.DiscordCanary;

public sealed class DiscordRoleCanaryFactAttribute : FactAttribute
{
    public DiscordRoleCanaryFactAttribute()
    {
        if (!ExploreOptIn.Names(ExploreOptIn.Discord))
            Skip = ExploreOptIn.SkipReason("Discord role canary (writes a role)", ExploreOptIn.Discord);
        else if (!DiscordRoleCanaryTests.Configured)
            Skip = "Discord role canary: set DiscordTest:CanaryGuildId, DiscordTest:CanaryRoleId and " +
                   "DiscordTest:CanaryUserId (AppHost user-secrets) alongside Discord:BotToken. " +
                   "The role must be one the bot may assign and nobody relies on.";
    }
}

[Collection(DiscordCanaryCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class DiscordRoleCanaryTests
{
    private static readonly Lazy<IConfigurationRoot> Configuration = new(() =>
        new ConfigurationBuilder()
            .AddUserSecrets<DiscordRoleCanaryTests>(optional: true)
            .Build());

    private static string? Token =>
        Environment.GetEnvironmentVariable("DISCORD_CANARY_TOKEN") ?? Configuration.Value["Discord:BotToken"];

    private static ulong? GuildId => Snowflake("DiscordTest:CanaryGuildId", "DISCORD_CANARY_GUILD");
    private static ulong? RoleId => Snowflake("DiscordTest:CanaryRoleId", "DISCORD_CANARY_ROLE");
    private static ulong? UserId => Snowflake("DiscordTest:CanaryUserId", "DISCORD_CANARY_USER");

    public static bool Configured =>
        !string.IsNullOrWhiteSpace(Token) && GuildId != null && RoleId != null && UserId != null;

    private static ulong? Snowflake(string key, string variable) =>
        ulong.TryParse(Environment.GetEnvironmentVariable(variable) ?? Configuration.Value[key], out var id)
            ? id
            : null;

    [DiscordRoleCanaryFact]
    public async Task GrantsAndRevokesARoleAgainstRealDiscord()
    {
        using var bot = await Connect();
        try
        {
            var guild = await bot.GetGuild(GuildId!.Value);
            Assert.NotNull(guild);

            Assert.True(guild!.CanManageRoles,
                "The bot has no Manage Roles permission in this server. Re-run the invite URL from " +
                "/Communities — moving roles around cannot fix this one.");

            var roles = await bot.GetGuildRoles(GuildId.Value);
            var role = Assert.Single(roles, r => r.Id == RoleId!.Value);

            Assert.True(role.CanAssign,
                $"The canary role is not assignable ({role.BlockedReason}). Move the bot's role above it.");

            var before = await bot.GetMemberRoles(GuildId.Value, UserId!.Value);
            Assert.NotNull(before);
            Assert.DoesNotContain(RoleId.Value, before!);

            await bot.AddRole(GuildId.Value, UserId.Value, RoleId.Value);
            var granted = await bot.GetMemberRoles(GuildId.Value, UserId.Value);
            Assert.Contains(RoleId.Value, granted!);

            await bot.RemoveRole(GuildId.Value, UserId.Value, RoleId.Value);
            var revoked = await bot.GetMemberRoles(GuildId.Value, UserId.Value);
            Assert.DoesNotContain(RoleId.Value, revoked!);
        }
        finally
        {
            try
            {
                await bot.RemoveRole(GuildId!.Value, UserId!.Value, RoleId!.Value);
            }
            catch (Exception)
            {
            }

            await bot.Stop();
        }
    }

    [DiscordRoleCanaryFact]
    public async Task AStrangerToTheServerReadsBackAsNull()
    {
        using var bot = await Connect();
        try
        {
            Assert.Null(await bot.GetMemberRoles(GuildId!.Value, 1UL));
        }
        finally
        {
            await bot.Stop();
        }
    }

    private static async Task<DiscordBotClient> Connect()
    {
        var bot = new DiscordBotClient(NullLogger<DiscordBotClient>.Instance,
            Options.Create(new DiscordConfiguration { BotToken = Token!, RichScoreMessages = true }), DiscordCanaryTests.Glowing);
        await bot.Start();
        var ready = new TaskCompletionSource();
        bot.WhenReady(() =>
        {
            ready.TrySetResult();
            return Task.CompletedTask;
        });
        await ready.Task.WaitAsync(TimeSpan.FromSeconds(30));
        return bot;
    }
}
