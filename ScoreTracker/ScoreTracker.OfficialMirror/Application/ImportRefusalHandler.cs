using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;

namespace ScoreTracker.OfficialMirror.Application;

internal sealed class ImportRefusalHandler(IImportConcurrencyGuard guard, IDateTimeOffsetAccessor dateTime)
    : IRequestHandler<GetImportRefusalQuery, ImportStartResult?>
{
    public Task<ImportStartResult?> Handle(GetImportRefusalQuery request, CancellationToken cancellationToken)
    {
        var slot = guard.Look(request.UserId, request.Mix, dateTime.Now);
        return Task.FromResult(slot.Outcome switch
        {
            ImportSlotOutcome.AlreadyRunning => new ImportStartResult(ImportStartOutcome.AlreadyRunning),
            ImportSlotOutcome.CoolingDown => new ImportStartResult(ImportStartOutcome.CoolingDown, slot.RetryAfter),
            _ => null
        });
    }
}
