using System.Collections.Generic;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Tests.Components;

public sealed class FakeFeatureToggles : IFeatureToggleReader
{
    private readonly Dictionary<FeatureToggle, FeatureState> _states = new();

    public bool IsOnFor(FeatureToggle toggle, User? person)
    {
        return (_states.TryGetValue(toggle, out var state) ? state : FeatureState.Dark).IsOnFor(person);
    }

    public void Set(FeatureToggle toggle, FeatureState state)
    {
        _states[toggle] = state;
    }
}
