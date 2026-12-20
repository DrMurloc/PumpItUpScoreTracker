using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Exceptions;

[ExcludeFromCodeCoverage]
public sealed class WrongScoringModelException : Exception
{
    public WrongScoringModelException(MixEnum mix, string expected) : base(
        $"{mix.GetName()} records a {expected}.")
    {
        Mix = mix;
    }

    public MixEnum Mix { get; }
}
