using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

internal sealed class Typed<T>(Func<T, string> write)
{
    private readonly Echoes<T> _echoes = new();
    private T _fromThePage = default!;
    private string? _aside;

    public string Text { get; private set; } = "";

    public string LastPut { get; private set; } = "";

    public int Puts { get; private set; }

    public int Heard { get; private set; }

    public bool IsWriting { get; private set; }

    public int TooMany { get; private set; }

    public string? Wrong { get; private set; }

    public void Take(T fromThePage)
    {
        _fromThePage = fromThePage;
        if (!_echoes.IsNews(fromThePage)) return;
        if (IsWriting) _aside = write(fromThePage);
        else Put(write(fromThePage));
    }

    public void Put(string text)
    {
        Puts++;
        (Text, LastPut, _aside, IsWriting, TooMany) = (text, text, null, false, 0);
    }

    public void Tell(T toThePage) => _echoes.Tell(toThePage);

    public bool Hear(string? typed)
    {
        Heard++;
        TooMany = 0;
        var text = typed ?? "";
        if (text == Text) return false;
        Text = text;
        _aside = null;
        return true;
    }

    public void Hear(WritingEventArgs writing)
    {
        Heard++;
        if (writing.IsTakenBack)
        {
            Put(write(_fromThePage));
            return;
        }

        (IsWriting, TooMany) = (writing.On, writing.TooMany);
        if (TooMany > 0) _aside = null;
        if (!IsWriting && _aside != null) Put(_aside);
    }

    public void Judge(string? wrong)
    {
        if (!IsWriting || wrong == null || Wrong != null) Wrong = wrong;
    }

    public string? TooLong(IStringLocalizer L) => TooMany switch
    {
        0 => null,
        1 => L["That’s one letter too many."].Value,
        _ => L["That’s {0} letters too many.", TooMany.ToString("N0")].Value
    };
}
