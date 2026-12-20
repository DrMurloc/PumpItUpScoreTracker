using Discord;
using Microsoft.Extensions.Logging;

namespace ScoreTracker.Data.Clients;

public static class DiscordLogMapping
{
    public static LogLevel ToLogLevel(LogSeverity severity)
    {
        return severity switch
        {
            LogSeverity.Critical => LogLevel.Critical,
            LogSeverity.Error => LogLevel.Error,
            LogSeverity.Warning => LogLevel.Warning,
            LogSeverity.Info => LogLevel.Information,
            LogSeverity.Verbose => LogLevel.Debug,
            LogSeverity.Debug => LogLevel.Trace,
            _ => LogLevel.Information
        };
    }

    public static string Text(LogMessage message)
    {
        return string.IsNullOrEmpty(message.Message)
            ? message.Exception?.Message ?? string.Empty
            : message.Message;
    }
}
