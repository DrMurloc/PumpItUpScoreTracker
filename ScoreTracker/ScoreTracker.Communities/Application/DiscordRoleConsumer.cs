using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Communities.Contracts.Messages;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Communities.Application;

internal sealed class DiscordRoleConsumer : IConsumer<ReconcileDiscordRolesCommand>,
    IConsumer<ExternalLoginAddedEvent>,
    IConsumer<ExternalLoginRemovedEvent>,
    IConsumer<SweepDiscordRolesCommand>,
    IConsumer<ReconcileGuildMemberCommand>,
    IConsumer<PlayerTitlesChangedEvent>
{
    private readonly ILogger<DiscordRoleConsumer> _logger;
    private readonly IDiscordRoleService _saga;

    public DiscordRoleConsumer(IDiscordRoleService saga, ILogger<DiscordRoleConsumer> logger)
    {
        _saga = saga;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PlayerTitlesChangedEvent> context)
    {
        if (context.Message.Mix != MixEnum.Phoenix2) return;
        try
        {
            await _saga.ReconcileUserEverywhere(context.Message.UserId, context.CancellationToken);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Could not settle Discord roles after a title change for {UserId}",
                context.Message.UserId);
        }
    }

    public Task Consume(ConsumeContext<ExternalLoginAddedEvent> context) =>
        Settle(context.Message.UserId, context.Message.LoginProviderName, "linked",
            context.CancellationToken);

    public Task Consume(ConsumeContext<ExternalLoginRemovedEvent> context) =>
        Settle(context.Message.UserId, context.Message.LoginProviderName, "unlinked",
            context.CancellationToken);

    private async Task Settle(Guid userId, string provider, string what, CancellationToken cancellationToken)
    {
        if (!provider.Equals(DiscordRoleSaga.DiscordProvider, StringComparison.OrdinalIgnoreCase)) return;
        try
        {
            await _saga.ReconcileUserEverywhere(userId, cancellationToken);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Could not settle Discord roles after {UserId} {What} Discord", userId, what);
        }
    }

    public async Task Consume(ConsumeContext<SweepDiscordRolesCommand> context)
    {
        try
        {
            await _saga.SweepAll(context.CancellationToken);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "The Discord role sweep did not finish");
            throw;
        }
    }

    public async Task Consume(ConsumeContext<ReconcileGuildMemberCommand> context)
    {
        var message = context.Message;
        try
        {
            await _saga.ReconcileGuildMember(message.GuildId, message.DiscordUserId,
                context.CancellationToken);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Could not settle Discord roles for {DiscordUserId} joining {GuildId}",
                message.DiscordUserId, message.GuildId);
        }
    }

    public async Task Consume(ConsumeContext<ReconcileDiscordRolesCommand> context)
    {
        var message = context.Message;
        try
        {
            if (message.UserId is { } userId)
                await _saga.ReconcileOne(message.CommunityId, userId, context.CancellationToken);
            else
                await _saga.ReconcileCommunity(message.CommunityId, context.CancellationToken);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Could not settle Discord roles for community {CommunityId} member {UserId}",
                message.CommunityId, message.UserId);
        }
    }
}
