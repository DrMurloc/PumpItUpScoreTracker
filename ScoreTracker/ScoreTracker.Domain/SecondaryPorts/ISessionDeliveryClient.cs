using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface ISessionDeliveryClient
{
    Task DeliverSession(Guid userId, MixEnum mix, RedactedString sid, string gameTag,
        CancellationToken cancellationToken = default);
}
