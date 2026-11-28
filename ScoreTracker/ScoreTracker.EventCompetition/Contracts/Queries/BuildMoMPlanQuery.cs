using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.EventCompetition.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record BuildMoMPlanQuery(
    Guid BoardId,
    MoMEnergy Energy = MoMEnergy.Good,
    MoMPush Push = MoMPush.Steady,
    int RestSeconds = 35,
    bool IncludeProjected = false) : IQuery<MoMPlanView?>;
