using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles.Phoenix2;

public enum PumbilityPool
{
    Total,
    Singles,
    Doubles
}

public sealed class Phoenix2PumbilityTitle : PhoenixTitle
{
    public Phoenix2PumbilityTitle(Name name, PumbilityPool pool, int threshold, Name? tier = null)
        : base(name, $"{Label(pool)} of {threshold:N0}+", "Difficulty", threshold)
    {
        Pool = pool;
        Tier = tier;
    }

    public PumbilityPool Pool { get; }

    public Name? Tier { get; }

    public override bool PopulatesFromDatabase => false;

    private static string Label(PumbilityPool pool)
    {
        return pool switch
        {
            PumbilityPool.Singles => "Single PUMBILITY",
            PumbilityPool.Doubles => "Double PUMBILITY",
            _ => "Total PUMBILITY"
        };
    }
}
