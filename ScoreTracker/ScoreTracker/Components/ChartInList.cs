using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components;

public sealed record ChartInList(Chart Chart)
{
    public MixEnum? Mix { get; init; }

    public RecordedPhoenixScore? Score { get; init; }

    public PeerStanding? Standing { get; init; }

    public Func<Task<OfficialPlaces>>? OfficialPlaces { get; init; }
}

public sealed record OfficialPlaces(int? Overall, int? InTheFolder);
