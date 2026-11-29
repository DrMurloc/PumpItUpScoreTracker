using MassTransit;
using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Messages;
using ScoreTracker.Identity.Contracts.Queries;

namespace ScoreTracker.Identity.Application;

internal sealed class DeepScanAllowanceHandlers :
    IRequestHandler<SpendDeepScanCommand, bool>,
    IRequestHandler<GetDeepScansRemainingQuery, int>,
    IConsumer<ResetDeepScansCommand>
{
    public const int MonthlyAllowance = DeepScanAllowance.PerMonth;

    private readonly IUserRepository _users;

    public DeepScanAllowanceHandlers(IUserRepository users)
    {
        _users = users;
    }

    public Task<bool> Handle(SpendDeepScanCommand request, CancellationToken cancellationToken)
    {
        return _users.TrySpendDeepScan(request.UserId, cancellationToken);
    }

    public Task<int> Handle(GetDeepScansRemainingQuery request, CancellationToken cancellationToken)
    {
        return _users.GetDeepScansRemaining(request.UserId, cancellationToken);
    }

    public Task Consume(ConsumeContext<ResetDeepScansCommand> context)
    {
        return _users.ResetDeepScans(MonthlyAllowance, context.CancellationToken);
    }
}
