using ScoreTracker.Domain.Services;

namespace ScoreTracker.PlayerProgress.Contracts;

public enum Energy
{
    Good,

    Great,

    TopOfMyGame
}

[ExcludeFromCodeCoverage]
public static class EnergyRungs
{
    public static readonly IReadOnlyCollection<double> All = new[]
    {
        Energy.Good.Quantile(), Energy.Great.Quantile(), Energy.TopOfMyGame.Quantile()
    };

    public static double Quantile(this Energy energy)
    {
        return energy switch
        {
            Energy.Good => PeerEstimator.LowerQuartile,
            Energy.TopOfMyGame => PeerEstimator.UpperQuartile,
            _ => PeerEstimator.Median
        };
    }
}
