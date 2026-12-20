namespace ScoreTracker.Domain.Exceptions;

[ExcludeFromCodeCoverage]
public sealed class InvalidAvatarException : Exception
{
    public InvalidAvatarException() : base("That is not an avatar you can choose.")
    {
    }
}
