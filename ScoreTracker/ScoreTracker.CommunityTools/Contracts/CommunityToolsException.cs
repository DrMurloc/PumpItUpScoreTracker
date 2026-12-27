namespace ScoreTracker.CommunityTools.Contracts;

[ExcludeFromCodeCoverage]
public abstract class CommunityToolsException : Exception
{
    protected CommunityToolsException(string message) : base(message)
    {
    }
}
