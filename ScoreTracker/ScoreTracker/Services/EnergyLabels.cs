using ScoreTracker.PlayerProgress.Contracts;

namespace ScoreTracker.Web.Services;

public static class EnergyLabels
{
    public static readonly Energy[] Options = { Energy.Good, Energy.Great, Energy.TopOfMyGame };

    public static string Label(Energy energy)
    {
        return energy switch
        {
            Energy.Great => "Energy: Great",
            Energy.TopOfMyGame => "Top of my game",
            _ => "Energy: Good"
        };
    }

    public static string Hint(Energy energy)
    {
        return energy switch
        {
            Energy.Great => "The middle of your peers.",
            Energy.TopOfMyGame => "A score only one in four of your peers beat.",
            _ => "A score three in four of your peers reach."
        };
    }
}
