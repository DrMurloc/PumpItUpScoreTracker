using Discord;
using Discord.Net;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ScoreTracker.Data.Configuration;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Data.Clients;

public sealed class DiscordBotClient : IBotClient
{
    private static readonly TimeSpan ReplacedClientGrace = TimeSpan.FromMinutes(2);

    private readonly DiscordConfiguration _configuration;
    private readonly GlowingStepballs _glowing;
    private readonly SemaphoreSlim _lifecycle = new(1, 1);
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _publishLock = new(1, 1);
    private volatile bool _commandsPublished;
    private Func<ulong, ulong, Task>? _memberJoined;
    private CommandRegistration? _registration;
    private GatewaySession? _session;

    public DiscordBotClient(ILogger<DiscordBotClient> logger, IOptions<DiscordConfiguration> options, GlowingStepballs glowing)
    {
        _logger = logger;
        _glowing = glowing;
        _configuration = options.Value;
    }

    private DiscordSocketClient Client =>
        _session?.Client ?? throw new InvalidOperationException("Client was never started");

    public BotGatewayStatus Status => _session?.State.Status ?? BotGatewayStatus.NotStarted;

    public async Task Start(CancellationToken cancellationToken = default)
    {
        if (_session != null) throw new Exception("Discord client was already started");

        _session = await OpenSession();
    }

    public async Task Restart(CancellationToken cancellationToken = default)
    {
        if (_session == null) throw new InvalidOperationException("Client was never started");

        await _lifecycle.WaitAsync(cancellationToken);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var replacement = await OpenSession();
            var replaced = Interlocked.Exchange(ref _session, replacement);
            if (replaced != null) await Retire(replaced.Client);
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    private async Task Retire(DiscordSocketClient client)
    {
        client.SlashCommandExecuted -= OnSlashCommand;
        client.AutocompleteExecuted -= OnAutocomplete;
        client.UserJoined -= OnUserJoined;
        try
        {
            await client.StopAsync();
        }
        catch (Exception e)
        {
            _logger.LogWarning(e, "The replaced Discord client did not stop cleanly");
        }

        _ = DisposeAfterGrace(client);
    }

    private async Task DisposeAfterGrace(DiscordSocketClient client)
    {
        try
        {
            await Task.Delay(ReplacedClientGrace);
            await client.DisposeAsync();
        }
        catch (Exception e)
        {
            _logger.LogWarning(e, "The replaced Discord client did not dispose cleanly");
        }
    }

    private async Task<GatewaySession> OpenSession()
    {
        var state = new GatewayStateTracker();
        var client = new DiscordSocketClient(new DiscordSocketConfig
        {
            LogLevel = LogSeverity.Info,
            GatewayIntents = GatewayIntents.AllUnprivileged | GatewayIntents.GuildMembers,
            AlwaysDownloadUsers = false
        });

        client.Log += msg =>
        {
            _logger.Log(DiscordLogMapping.ToLogLevel(msg.Severity), msg.Exception,
                "Discord.Net {Source}: {Message}", msg.Source, DiscordLogMapping.Text(msg));
            return Task.CompletedTask;
        };
        client.SlashCommandExecuted += OnSlashCommand;
        client.AutocompleteExecuted += OnAutocomplete;
        client.UserJoined += OnUserJoined;
        client.Connected += () =>
        {
            state.Connected();
            return PublishCommands(client);
        };
        client.Disconnected += _ =>
        {
            state.Disconnected();
            return Task.CompletedTask;
        };
        client.Ready += () => PublishCommands(client);
        client.Ready += () =>
        {
            _ = _glowing.MakeMissingAsync(client);
            return Task.CompletedTask;
        };

        state.Starting();
        try
        {
            await client.LoginAsync(TokenType.Bot, _configuration.BotToken);
            await client.StartAsync();
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }

        return new GatewaySession(client, state);
    }

    public async Task Stop(CancellationToken cancellationToken = default)
    {
        var session = Interlocked.Exchange(ref _session, null) ??
                      throw new InvalidOperationException("Client was never started");
        await session.Client.StopAsync();
        await session.Client.DisposeAsync();
    }

    public void WhenReady(Func<Task> execution)
    {
        Client.Ready += execution;
    }

    public void Dispose()
    {
        _session?.Client.Dispose();
        _lifecycle.Dispose();
        _publishLock.Dispose();
    }

    public async Task SendMessages(IEnumerable<string> messages, IEnumerable<ulong> channelIds,
        CancellationToken cancellationToken = default)
    {
        await SendMessages(messages, channelIds, m => m);
    }

    public async Task<bool> CanPostToChannel(ulong channelId, CancellationToken cancellationToken = default)
    {
        var client = Client;
        if (await client.GetChannelAsync(channelId) is not IGuildChannel channel) return false;
        var botUser = await channel.Guild.GetCurrentUserAsync();
        var permissions = botUser.GetPermissions(channel);
        return permissions.ViewChannel && permissions.SendMessages;
    }

    public async Task<BotGuild?> GetGuild(ulong guildId, CancellationToken cancellationToken = default)
    {
        var guild = Client.GetGuild(guildId);
        return guild == null
            ? null
            : await Task.FromResult(new BotGuild(guild.Id, guild.Name,
                guild.CurrentUser?.GuildPermissions.ManageRoles ?? false));
    }

    public async Task<BotUser?> GetUser(ulong userId, CancellationToken cancellationToken = default)
    {
        var client = Client;
        var user = client.GetUser(userId) ?? (IUser?)await client.Rest.GetUserAsync(userId);
        return user == null ? null : new BotUser(user.Id, user.Username, user.GlobalName);
    }

    public async Task<IReadOnlyList<BotGuildRole>> GetGuildRoles(ulong guildId,
        CancellationToken cancellationToken = default)
    {
        var guild = Client.GetGuild(guildId);
        if (guild == null) return Array.Empty<BotGuildRole>();

        var canManage = guild.CurrentUser?.GuildPermissions.ManageRoles ?? false;
        var ceiling = guild.CurrentUser?.Roles.Max(r => (int?)r.Position) ?? -1;
        return await Task.FromResult(guild.Roles
            .OrderByDescending(r => r.Position)
            .Select(r => new BotGuildRole(r.Id, r.Name, ColorOf(r),
                !canManage && !r.IsEveryone && !r.IsManaged
                    ? BotRoleBlockedReason.BotCannotManageRoles
                    : BlockedReasonFor(r, ceiling)))
            .ToArray());
    }

    private static string? ColorOf(SocketRole role) =>
        role.Color.RawValue == 0 ? null : $"#{role.Color.RawValue:X6}";

    private static BotRoleBlockedReason? BlockedReasonFor(SocketRole role, int botCeiling)
    {
        if (role.IsEveryone) return BotRoleBlockedReason.Everyone;
        if (role.IsManaged) return BotRoleBlockedReason.Managed;
        return role.Position >= botCeiling ? BotRoleBlockedReason.AboveBot : null;
    }

    public async Task<IReadOnlyCollection<ulong>?> GetMemberRoles(ulong guildId, ulong userId,
        CancellationToken cancellationToken = default)
    {
        var guild = Client.GetGuild(guildId);
        if (guild == null) return null;

        var member = guild.GetUser(userId) ?? (IGuildUser?)await Client.Rest.GetGuildUserAsync(guildId, userId);
        return member?.RoleIds.ToArray();
    }

    public async Task<IReadOnlyDictionary<ulong, IReadOnlyCollection<ulong>>?> GetGuildMemberRoles(
        ulong guildId, CancellationToken cancellationToken = default)
    {
        var guild = Client.GetGuild(guildId);
        if (guild == null) return null;

        await guild.DownloadUsersAsync();

        var roles = new Dictionary<ulong, IReadOnlyCollection<ulong>>();
        foreach (var member in guild.Users)
            roles[member.Id] = member.Roles.Select(r => r.Id).ToArray();

        return roles;
    }

    public async Task AddRole(ulong guildId, ulong userId, ulong roleId,
        CancellationToken cancellationToken = default)
    {
        var member = await Member(guildId, userId)
                     ?? throw new DiscordRoleRefusedException(BotRoleRefusal.MemberGone, null);
        await Refusable(() => member.AddRoleAsync(roleId));
    }

    public async Task RemoveRole(ulong guildId, ulong userId, ulong roleId,
        CancellationToken cancellationToken = default)
    {
        var member = await Member(guildId, userId);
        if (member != null) await Refusable(() => member.RemoveRoleAsync(roleId));
    }

    private async Task<IGuildUser?> Member(ulong guildId, ulong userId)
    {
        var guild = Client.GetGuild(guildId) ?? throw new DiscordUnreachableException();
        return guild.GetUser(userId) ?? (IGuildUser?)await Client.Rest.GetGuildUserAsync(guildId, userId);
    }

    private static async Task Refusable(Func<Task> write)
    {
        try
        {
            await write();
        }
        catch (HttpException e) when (e.DiscordCode != null)
        {
            var code = (int)e.DiscordCode.Value;
            throw new DiscordRoleRefusedException(RefusalFor(code), code, e);
        }
    }

    private static BotRoleRefusal RefusalFor(int discordCode) => discordCode switch
    {
        50001 => BotRoleRefusal.NoAccess,
        50013 => BotRoleRefusal.NoPermission,
        60003 => BotRoleRefusal.TwoFactorRequired,
        10007 => BotRoleRefusal.MemberGone,
        10011 => BotRoleRefusal.RoleGone,
        _ => BotRoleRefusal.Other
    };

    public void OnMemberJoined(Func<ulong, ulong, Task> onMemberJoined)
    {
        _memberJoined = onMemberJoined;
    }

    public Task RegisterCommands(
        IReadOnlyList<BotCommandDefinition> commands,
        Func<BotInteraction, Task<BotReply>> onInteraction,
        Func<BotAutocompleteRequest, Task<IReadOnlyList<BotOptionChoice>>> onAutocomplete)
    {
        var client = Client;

        _registration = new CommandRegistration(commands,
            commands.ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase), onInteraction, onAutocomplete);

        return client.ConnectionState == ConnectionState.Connected
            ? PublishCommands(client)
            : Task.CompletedTask;
    }

    private async Task PublishCommands(DiscordSocketClient client)
    {
        var registration = _registration;
        if (registration == null || _commandsPublished) return;

        await _publishLock.WaitAsync();
        try
        {
            if (_commandsPublished) return;
            await client.BulkOverwriteGlobalApplicationCommandsAsync(registration.Commands
                .Select(DiscordCommandTranslator.ToProperties).Cast<ApplicationCommandProperties>().ToArray());
            _commandsPublished = true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Could not publish the bot command tree; the next gateway connect retries");
        }
        finally
        {
            _publishLock.Release();
        }
    }

    private async Task OnUserJoined(SocketGuildUser member)
    {
        var joined = _memberJoined;
        if (joined == null || member.IsBot) return;
        try
        {
            await joined(member.Guild.Id, member.Id);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error handling a member joining guild {GuildId}", member.Guild.Id);
        }
    }

    private async Task OnSlashCommand(SocketSlashCommand command)
    {
        var registration = _registration;
        if (registration == null ||
            !registration.Definitions.TryGetValue(command.CommandName, out var definition)) return;
        var (path, options) = DiscordCommandTranslator.ResolveInvocation(command);
        var ephemeral = DiscordCommandTranslator.IsEphemeral(definition, path);
        try
        {
            await command.DeferAsync(ephemeral);
            var reply = await registration.OnInteraction(BuildInteraction(command, path, options));
            await Followup(command, reply, ephemeral);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error executing /{Command} {Path}", command.CommandName, string.Join(' ', path));
            try
            {
                await command.FollowupAsync("Something went wrong running that command.", ephemeral: ephemeral);
            }
            catch (Exception followupError)
            {
                _logger.LogWarning(followupError, "Could not send the command error follow-up");
            }
        }
    }

    private async Task OnAutocomplete(SocketAutocompleteInteraction interaction)
    {
        var registration = _registration;
        if (registration == null || !registration.Definitions.ContainsKey(interaction.Data.CommandName)) return;
        try
        {
            var (path, options) = DiscordCommandTranslator.ResolveAutocomplete(interaction);
            var focused = interaction.Data.Current;
            var request = new BotAutocompleteRequest(path, focused.Name,
                focused.Value?.ToString() ?? string.Empty, options,
                interaction.User.Id, interaction.Channel.Id, (interaction.Channel as IGuildChannel)?.GuildId);
            var choices = await registration.OnAutocomplete(request);
            await interaction.RespondAsync(choices.Take(25)
                .Select(c => new AutocompleteResult(c.Name, c.Value)));
        }
        catch (Exception e)
        {
            _logger.LogWarning(e, "Autocomplete failed for /{Command}", interaction.Data.CommandName);
            try
            {
                await interaction.RespondAsync(Array.Empty<AutocompleteResult>());
            }
            catch (Exception respondError)
            {
                _logger.LogWarning(respondError, "Could not send empty autocomplete response");
            }
        }
    }

    private sealed record CommandRegistration(
        IReadOnlyList<BotCommandDefinition> Commands,
        IReadOnlyDictionary<string, BotCommandDefinition> Definitions,
        Func<BotInteraction, Task<BotReply>> OnInteraction,
        Func<BotAutocompleteRequest, Task<IReadOnlyList<BotOptionChoice>>> OnAutocomplete);

    private sealed record GatewaySession(DiscordSocketClient Client, GatewayStateTracker State);

    private static BotInteraction BuildInteraction(SocketSlashCommand command, IReadOnlyList<string> path,
        IReadOnlyDictionary<string, string> options)
    {
        var guildUser = command.User as IGuildUser;
        var canManage = guildUser != null && command.Channel is IGuildChannel guildChannel &&
                        guildUser.GetPermissions(guildChannel).ManageChannel;
        var display = guildUser?.DisplayName ?? command.User.GlobalName ?? command.User.Username;
        return new BotInteraction(path, options, command.Channel.Id,
            (command.Channel as IGuildChannel)?.GuildId, command.User.Id, display, canManage,
            command.UserLocale, guildUser?.GuildPermissions.ManageGuild ?? false);
    }

    private async Task Followup(SocketSlashCommand command, BotReply reply, bool ephemeral)
    {
        var replace = await _glowing.ReplacingAsync();
        if (reply.Card != null)
        {
            var (components, fallback) = DiscordRichMessageRenderer.Render(reply.Card, replace);
            if (_configuration.RichScoreMessages)
                try
                {
                    await command.FollowupAsync(components: components, flags: MessageFlags.ComponentsV2,
                        ephemeral: ephemeral);
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Rich command follow-up failed — falling back to plain text");
                }

            await command.FollowupAsync(TrimToLimit(replace(fallback)), ephemeral: ephemeral);
            return;
        }

        await command.FollowupAsync(TrimToLimit(replace(reply.Text ?? "​")), ephemeral: ephemeral);
    }

    private static string TrimToLimit(string message)
    {
        if (string.IsNullOrEmpty(message)) return "​";
        return message.Length <= 2000 ? message : message[..1999] + "…";
    }

    public async Task SendRichMessages(IEnumerable<RichBotMessage> messages, IEnumerable<ulong> channelIds,
        CancellationToken cancellationToken = default)
    {
        var client = Client;
        var replace = await _glowing.ReplacingAsync(cancellationToken);
        var rendered = messages
            .Select(m => DiscordRichMessageRenderer.Render(m, replace))
            .ToArray();

        foreach (var channelId in channelIds)
            try
            {
                if (await client.GetChannelAsync(channelId) is not IMessageChannel channel)
                {
                    _logger.LogWarning("Channel {ChannelId} was not found", channelId);
                    continue;
                }

                await SendRichToChannel(channel, rendered, replace, channelId);
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Could not send rich messages to channel {ChannelId}", channelId);
            }
    }

    private async Task SendRichToChannel(IMessageChannel channel,
        IEnumerable<(MessageComponent Components, string FallbackText)> rendered, Func<string, string> replace, ulong channelId)
    {
        foreach (var (components, fallbackText) in rendered)
        {
            if (_configuration.RichScoreMessages)
                try
                {
                    await channel.SendMessageAsync(components: components,
                        flags: MessageFlags.ComponentsV2);
                    continue;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex,
                        "Rich send to channel {ChannelId} failed — falling back to plain text", channelId);
                }

            foreach (var part in DiscordMessageSplitter.Split(replace(fallbackText)))
                await channel.SendMessageAsync(part);
        }
    }

    private async Task SendMessages(IEnumerable<string> messageEntities, IEnumerable<ulong> channelIds,
        Func<string, string> messageRetrieval,
        Action<string, IUserMessage>? process = default)
    {
        var replacedMessages = messageEntities.Select(await _glowing.ReplacingAsync()).ToList();

        var client = Client;
        foreach (var channelId in channelIds)
            try
            {
                if (await client.GetChannelAsync(channelId) is not IMessageChannel channel)
                {
                    _logger.LogWarning("Channel {ChannelId} was not found", channelId);
                    continue;
                }

                await SendPlainToChannel(channel, replacedMessages, messageRetrieval, process, channelId);
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Could not send messages to channel {ChannelId}", channelId);
            }
    }

    private async Task SendPlainToChannel(IMessageChannel channel, IEnumerable<string> messages,
        Func<string, string> messageRetrieval, Action<string, IUserMessage>? process, ulong channelId)
    {
        foreach (var message in messages)
            try
            {
                foreach (var part in DiscordMessageSplitter.Split(messageRetrieval(message)))
                {
                    var userMessage = await channel.SendMessageAsync(part);
                    if (process != null) process(message, userMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not send message to channel {ChannelId}. Message: {Message}",
                    channelId, message);
            }
    }
}