using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ScoreWorths(IReadOnlyDictionary<PhoenixScore, ScoreWorth> ByScore, MiddleScore? UsualInFolder)
{
    public static ScoreWorths None { get; } = new(new Dictionary<PhoenixScore, ScoreWorth>(), null);
}

[ExcludeFromCodeCoverage]
public sealed record ScoreWorth(double Pumbility, double Gain, int? PlaceInTop50);
