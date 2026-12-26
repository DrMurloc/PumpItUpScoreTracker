namespace ScoreTracker.Components;

internal sealed class Echoes
{
    private const int MostUnanswered = 20;

    private readonly List<string> _told = [];
    private string? _handed;

    public void Tell(string text)
    {
        if (_told.Count == MostUnanswered) _told.RemoveAt(0);
        _told.Add(text);
    }

    public bool IsNews(string handed)
    {
        if (handed == _handed) return false;
        _handed = handed;
        var answered = _told.LastIndexOf(handed) + 1;
        _told.RemoveRange(0, answered == 0 ? _told.Count : answered);
        return answered == 0;
    }
}
