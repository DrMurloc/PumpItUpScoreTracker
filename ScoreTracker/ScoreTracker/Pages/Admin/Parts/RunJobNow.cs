using MediatR;
using ScoreTracker.Web.HostedServices;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public sealed record RunJobNowCommand(string Job) : IRequest;

public sealed class RunJobNowHandler(RecurringJobRunner runner) : IRequestHandler<RunJobNowCommand>
{
    public Task Handle(RunJobNowCommand request, CancellationToken cancellationToken)
    {
        return AdminParts.All.SelectMany(part => part.Jobs).Single(job => job.Id == request.Job).Run(runner);
    }
}
