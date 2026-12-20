using System.Text;

namespace ScoreTracker.Data.Clients;

public static class DiscordMessageSplitter
{
    public const int MaxContentLength = 2000;

    public static IReadOnlyList<string> Split(string message)
    {
        if (message.Length <= MaxContentLength) return new[] { message };

        var parts = new List<string>();
        var current = new StringBuilder();
        foreach (var line in message.Split('\n'))
        {
            var offset = 0;
            do
            {
                var segment = line.Substring(offset, Math.Min(MaxContentLength, line.Length - offset));
                var separatorLength = current.Length > 0 ? 1 : 0;
                if (current.Length + separatorLength + segment.Length > MaxContentLength)
                {
                    parts.Add(current.ToString());
                    current.Clear();
                    separatorLength = 0;
                }

                if (separatorLength > 0) current.Append('\n');
                current.Append(segment);
                offset += MaxContentLength;
            } while (offset < line.Length);
        }

        if (current.Length > 0) parts.Add(current.ToString());
        return parts;
    }
}
