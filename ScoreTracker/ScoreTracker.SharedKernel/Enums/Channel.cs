namespace ScoreTracker.SharedKernel.Enums;

public enum Channel
{
    Original,
    KPop,
    WorldMusic,
    JMusic,
    Xross,
    RiseVol1
}

[ExcludeFromCodeCoverage]
public static class ChannelHelperMethods
{
    public static string GetName(this Channel channel)
    {
        return channel switch
        {
            Channel.Original => "Original",
            Channel.KPop => "K-Pop",
            Channel.WorldMusic => "World Music",
            Channel.JMusic => "J-Music",
            Channel.Xross => "Xross",
            Channel.RiseVol1 => "R!SE Vol.1",
            _ => channel.ToString()
        };
    }

    public static string GetLabelKey(this Channel channel)
    {
        return $"Channel: {channel.GetName()}";
    }

    public static bool NeedsRiseLink(this Channel? channel)
    {
        return channel is Channel.RiseVol1;
    }

    public static bool TryParse(string? value, out Channel channel)
    {
        var trimmed = value?.Trim();
        foreach (var candidate in Enum.GetValues<Channel>())
            if (candidate.ToString().Equals(trimmed, StringComparison.OrdinalIgnoreCase))
            {
                channel = candidate;
                return true;
            }

        channel = default;
        return false;
    }
}
