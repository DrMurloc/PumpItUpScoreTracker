namespace ScoreTracker.Domain.Exceptions;

[ExcludeFromCodeCoverage]
public sealed class RivalNotAvailableException : Exception
{
    public RivalNotAvailableException() : base("That player isn't available to add as a rival.")
    {
    }
}
