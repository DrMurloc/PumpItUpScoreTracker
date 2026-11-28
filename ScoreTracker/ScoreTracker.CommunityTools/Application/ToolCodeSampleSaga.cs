using MediatR;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.CommunityTools.Application;

internal sealed class ToolCodeSampleSaga : IRequestHandler<GetToolCodeSamplesQuery, ToolCodeContext>
{
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IToolKeyRepository _keys;
    private readonly IToolSecretReader _secrets;
    private readonly IToolRepository _tools;

    public ToolCodeSampleSaga(IToolRepository tools, IToolKeyRepository keys, IToolSecretReader secrets,
        ICurrentUserAccessor currentUser)
    {
        _tools = tools;
        _keys = keys;
        _secrets = secrets;
        _currentUser = currentUser;
    }

    public async Task<ToolCodeContext> Handle(GetToolCodeSamplesQuery request,
        CancellationToken cancellationToken)
    {
        var tool = await _tools.GetTool(request.ToolId, cancellationToken);
        if (tool is null || (tool.OwnerUserId != _currentUser.User.Id && !_currentUser.User.IsAdmin))
            throw new ToolNotFoundException();

        var key = (await _keys.GetKeys(request.ToolId, cancellationToken))
            .Where(k => k.RevokedAt is null)
            .OrderByDescending(k => k.CreatedAt)
            .FirstOrDefault();

        var (headerName, _) = await _secrets.GetOutboundHeader(request.ToolId, cancellationToken);

        return new ToolCodeContext(key?.Last4 ?? string.Empty, tool.WebhookUrl?.ToString(), headerName,
            tool.Mixes.ToArray());
    }
}
