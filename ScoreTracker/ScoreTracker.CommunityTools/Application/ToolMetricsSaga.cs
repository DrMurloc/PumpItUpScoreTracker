using MediatR;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.CommunityTools.Application;

internal sealed class ToolMetricsSaga : IRequestHandler<RecordToolClickCommand>
{
    private readonly IToolActivityRepository _activity;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IToolRepository _tools;

    public ToolMetricsSaga(IToolActivityRepository activity, IToolRepository tools,
        IDateTimeOffsetAccessor dateTime)
    {
        _activity = activity;
        _tools = tools;
        _dateTime = dateTime;
    }

    public async Task Handle(RecordToolClickCommand request, CancellationToken cancellationToken)
    {
        var tool = await _tools.GetTool(request.ToolId, cancellationToken);
        if (tool is null || tool.Visibility != ToolVisibility.Public) return;

        await _activity.Increment(request.ToolId, ToolActivityKind.DirectoryClicked, _dateTime.Now,
            cancellationToken: cancellationToken);
    }
}
