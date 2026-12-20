using System.Text;

namespace ScoreTracker.OfficialMirror.Domain;

internal static class FailureText
{
    public static string Of(Exception exception)
    {
        var text = new StringBuilder();
        for (var e = exception; e != null; e = e.InnerException)
            text.AppendLine($"{e.GetType().FullName}: {e.Message}");
        for (var e = exception; e != null; e = e.InnerException)
            foreach (var frame in (e.StackTrace ?? string.Empty).Split('\n'))
                if (frame.Contains(" ScoreTracker.", StringComparison.Ordinal))
                    text.AppendLine(frame.TrimEnd());
        return text.ToString().TrimEnd();
    }
}
