using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles.Phoenix;

public sealed class PhoenixBasicTitle : PhoenixTitle
{
    public PhoenixBasicTitle(Name name, string description) : base(name, description, "Misc.")
    {
    }

    public PhoenixBasicTitle(Name name, string description, Name category, Name? ladder = null, int rung = 0) :
        base(name, description, category)
    {
        if (ladder != null) OnRail(ladder.Value, rung);
    }
}