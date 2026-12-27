namespace ScoreTracker.Domain.Exceptions;

[ExcludeFromCodeCoverage]
public sealed class InvalidStateException : Exception
{
    public InvalidStateException(string code) : base($"Invalid state: {code} is no state of the United States")
    {
    }
}
