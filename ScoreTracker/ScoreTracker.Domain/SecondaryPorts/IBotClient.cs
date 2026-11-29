using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.SecondaryPorts
{
    public interface IBotClient : IDisposable
    {
        public Task Start(CancellationToken cancellationToken = default);
        public Task Stop(CancellationToken cancellationToken = default);

        public BotGatewayStatus Status { get; }

        public Task Restart(CancellationToken cancellationToken = default);

        public Task SendMessage(string message, ulong channelId, CancellationToken cancellationToken = default)
        {
            return SendMessages(new[] { message }, new[] { channelId }, cancellationToken);
        }

        public Task SendMessages(IEnumerable<string> messages, IEnumerable<ulong> channelIds,
            CancellationToken cancellationToken = default);

        public Task SendRichMessages(IEnumerable<RichBotMessage> messages, IEnumerable<ulong> channelIds,
            CancellationToken cancellationToken = default);

        public Task<bool> CanPostToChannel(ulong channelId, CancellationToken cancellationToken = default);

        public Task RegisterCommands(
            IReadOnlyList<BotCommandDefinition> commands,
            Func<BotInteraction, Task<BotReply>> onInteraction,
            Func<BotAutocompleteRequest, Task<IReadOnlyList<BotOptionChoice>>> onAutocomplete);

        public void WhenReady(Func<Task> execution);

        public Task<BotGuild?> GetGuild(ulong guildId, CancellationToken cancellationToken = default);

        public Task<BotUser?> GetUser(ulong userId, CancellationToken cancellationToken = default);

        public Task<IReadOnlyList<BotGuildRole>> GetGuildRoles(ulong guildId,
            CancellationToken cancellationToken = default);

        public Task<IReadOnlyCollection<ulong>?> GetMemberRoles(ulong guildId, ulong userId,
            CancellationToken cancellationToken = default);

        public Task<IReadOnlyDictionary<ulong, IReadOnlyCollection<ulong>>?> GetGuildMemberRoles(
            ulong guildId, CancellationToken cancellationToken = default);

        public Task AddRole(ulong guildId, ulong userId, ulong roleId,
            CancellationToken cancellationToken = default);

        public Task RemoveRole(ulong guildId, ulong userId, ulong roleId,
            CancellationToken cancellationToken = default);

        public void OnMemberJoined(Func<ulong, ulong, Task> onMemberJoined);
    }
}
