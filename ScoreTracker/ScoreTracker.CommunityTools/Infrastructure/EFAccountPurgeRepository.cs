using Microsoft.EntityFrameworkCore;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.CommunityTools.Infrastructure;

internal sealed class EFAccountPurgeRepository : IAccountPurgeRepository
{
    internal static readonly Type[] UserOwned =
    {
        typeof(ToolShareEntity),
        typeof(ToolBlockEntity),
        typeof(ToolSharePreferenceEntity),
        typeof(WebhookDeliveryEntity)
    };

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;
    private readonly IToolRepository _tools;

    public EFAccountPurgeRepository(IDbContextFactory<ChartAttemptDbContext> factory, IToolRepository tools)
    {
        _factory = factory;
        _tools = tools;
    }

    public async Task DeleteAllForUser(Guid userId, CancellationToken cancellationToken = default)
    {
        foreach (var tool in await _tools.GetToolsOwnedBy(userId, cancellationToken))
            await _tools.DeleteTool(tool.Id, cancellationToken);

        await UserDataPurge.DeleteAll(_factory, UserOwned, userId, cancellationToken);
    }
}
