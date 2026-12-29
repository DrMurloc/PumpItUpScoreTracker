using Discord;

namespace ScoreTracker.Data.Clients;

public static class DiscordPosts
{
    public static Task<IUserMessage> PostAsync(this IMessageChannel channel, string text)
    {
        return channel.SendMessageAsync(text, allowedMentions: AllowedMentions.None);
    }

    public static Task<IUserMessage> PostAsync(this IMessageChannel channel, MessageComponent components)
    {
        return channel.SendMessageAsync(components: components, flags: MessageFlags.ComponentsV2,
            allowedMentions: AllowedMentions.None);
    }
}
