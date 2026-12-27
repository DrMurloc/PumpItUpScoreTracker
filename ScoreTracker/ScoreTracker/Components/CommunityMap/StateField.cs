using Microsoft.AspNetCore.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.CommunityMap;

public abstract class StateField : ComponentBase
{
    [Inject] private FeatureGate Features { get; set; } = null!;

    [Parameter] [EditorRequired] public string? Country { get; set; }

    [Parameter] [EditorRequired] public UsState? State { get; set; }

    [Parameter] public EventCallback<UsState?> StateChanged { get; set; }

    protected bool IsAsked => Country == Places.UnitedStates && Features.IsOn(FeatureToggle.CommunityMap);
}
