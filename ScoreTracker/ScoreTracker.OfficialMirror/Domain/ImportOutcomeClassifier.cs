using System.Net.Sockets;
using ScoreTracker.OfficialMirror.Contracts;

namespace ScoreTracker.OfficialMirror.Domain;

internal static class ImportOutcomeClassifier
{
    public static ImportOutcome For(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
            if (IsRemote(current))
                return ImportOutcome.PiuGameError;

        return ImportOutcome.PiuScoresError;
    }

    private static bool IsRemote(Exception exception)
    {
        return exception
            is HttpRequestException
            or SocketException
            or IOException
            or TimeoutException
            or TaskCanceledException;
    }
}
