namespace ScoreTracker.Web.Services;

public static class DiscordBotInvite
{
    public const ulong Permissions = 268782592;

    public static string UrlFor(string clientId) =>
        $"https://discord.com/oauth2/authorize?client_id={clientId}" +
        $"&scope=bot+applications.commands&permissions={Permissions}";
}
