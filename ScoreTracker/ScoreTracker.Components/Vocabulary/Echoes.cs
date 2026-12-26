namespace ScoreTracker.Components;

internal sealed class Echoes<T>
{
    private const int MostUnanswered = 20;

    private readonly List<T> _told = [];
    private (T Value, bool Is) _handed;

    public void Tell(T value)
    {
        if (_told.Count == MostUnanswered) _told.RemoveAt(0);
        _told.Add(value);
    }

    public bool IsNews(T handed)
    {
        if (_handed.Is && EqualityComparer<T>.Default.Equals(handed, _handed.Value)) return false;
        _handed = (handed, true);
        var answered = _told.LastIndexOf(handed) + 1;
        _told.RemoveRange(0, answered == 0 ? _told.Count : answered);
        return answered == 0;
    }
}
