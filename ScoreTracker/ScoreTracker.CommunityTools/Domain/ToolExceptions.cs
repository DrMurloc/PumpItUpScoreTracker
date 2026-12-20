namespace ScoreTracker.CommunityTools.Domain;

[ExcludeFromCodeCoverage]
internal abstract class CommunityToolsException : Exception
{
    protected CommunityToolsException(string message) : base(message)
    {
    }
}

[ExcludeFromCodeCoverage]
internal sealed class ToolListingException : CommunityToolsException
{
    public ToolListingException(string message) : base(message)
    {
    }
}

[ExcludeFromCodeCoverage]
internal sealed class ToolWebhookModeException : CommunityToolsException
{
    public ToolWebhookModeException(string message) : base(message)
    {
    }
}

[ExcludeFromCodeCoverage]
internal sealed class ToolShareException : CommunityToolsException
{
    public ToolShareException(string message) : base(message)
    {
    }
}

[ExcludeFromCodeCoverage]
internal sealed class ToolConsentMismatchException : CommunityToolsException
{
    public ToolConsentMismatchException() : base(
        "This tool now asks for your PIUGame session, not just your scores. " +
        "Nothing was shared — open it again to see what that means.")
    {
    }
}

[ExcludeFromCodeCoverage]
internal sealed class ToolDiscordRequiredException : CommunityToolsException
{
    private ToolDiscordRequiredException(string message) : base(message)
    {
    }

    public static ToolDiscordRequiredException ForPlayer(string toolName)
    {
        return new ToolDiscordRequiredException(
            $"{toolName} can't connect players yet. Its maker still has to link a Discord account, so " +
            "DrMurloc can reach them if anything goes wrong. Nothing was shared.");
    }

    public static ToolDiscordRequiredException ForMaker()
    {
        return new ToolDiscordRequiredException(
            "Link your Discord first, from your tool's settings. It's how DrMurloc reaches you if " +
            "anything goes wrong, for your players or for you.");
    }
}

[ExcludeFromCodeCoverage]
internal sealed class ToolNotFoundException : CommunityToolsException
{
    public ToolNotFoundException() : base("That tool doesn't exist, or isn't yours.")
    {
    }
}
