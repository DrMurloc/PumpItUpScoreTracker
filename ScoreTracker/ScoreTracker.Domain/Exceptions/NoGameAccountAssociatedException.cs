namespace ScoreTracker.Domain.Exceptions;

[ExcludeFromCodeCoverage]
public sealed class NoGameAccountAssociatedException : Exception
{
    public NoGameAccountAssociatedException() : base(
        "The account authenticated but has no game profile associated with it yet.")
    {
    }
}
