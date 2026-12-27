namespace ScoreTracker.Web.Services;

public static class CommunityToolLinks
{
    public const string PiuTracker = "https://piutracker.app";

    public const string PiuScoresDiscord = "https://discord.gg/AvS5PxnvSN";

    public const string ScoresWatcherName = "PIU Scores Watcher";

    public const string ScoresWatcherInstaller =
        "https://github.com/DrMurloc/PiuScoresWatcher/releases/latest/download/PiuScoresWatcher-win-Setup.exe";

    public const string ScoresWatcherPrivacy =
        "https://github.com/DrMurloc/PiuScoresWatcher/blob/main/docs/PRIVACY.md";

    public static string DiscordAccount(string id) => $"https://discord.com/users/{id}";

    public static string Anchor(string url, string text)
    {
        return $"<a href=\"{url}\" target=\"_blank\" rel=\"noopener noreferrer\" " +
               $"class=\"mud-link mud-primary-text mud-link-underline-hover\">{text}</a>";
    }

    public static string InternalAnchor(string href, string text)
    {
        return $"<a href=\"{href}\" class=\"mud-link mud-primary-text mud-link-underline-hover\">{text}</a>";
    }
}
