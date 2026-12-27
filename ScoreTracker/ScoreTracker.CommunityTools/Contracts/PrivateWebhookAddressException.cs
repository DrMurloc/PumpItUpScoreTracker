namespace ScoreTracker.CommunityTools.Contracts;

[ExcludeFromCodeCoverage]
public sealed class PrivateWebhookAddressException : CommunityToolsException
{
    public PrivateWebhookAddressException(string message) : base(message)
    {
    }
}
