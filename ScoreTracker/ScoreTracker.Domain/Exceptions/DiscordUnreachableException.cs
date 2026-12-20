namespace ScoreTracker.Domain.Exceptions;

[ExcludeFromCodeCoverage]
public sealed class DiscordUnreachableException : Exception
{
    public DiscordUnreachableException()
        : base("Discord could not be reached.")
    {
    }
}
