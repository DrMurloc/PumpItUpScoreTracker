using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Events
{
    [ExcludeFromCodeCoverage]
    public sealed record ImportStatusErrorEvent(Guid UserId, string Error, MixEnum Mix, ImportFailure? Failure = null) : INotification

    {
    }
}
