namespace ScoreTracker.CommunityTools.Contracts;

[ExcludeFromCodeCoverage]
public sealed class PlayersAreConnectedException : CommunityToolsException
{
    public PlayersAreConnectedException(string message) : base(message)
    {
    }
}
