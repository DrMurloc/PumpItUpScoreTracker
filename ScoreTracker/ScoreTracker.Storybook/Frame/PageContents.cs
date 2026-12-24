namespace ScoreTracker.Storybook.Frame;

public sealed class PageContents(Story story)
{
    private readonly List<PageSection> _sections = [];

    public event Action? Changed;

    public Story Story => story;

    public IReadOnlyList<PageSection> Sections => _sections;

    public PageSection Add(string title)
    {
        var words = new string(title.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : ' ').ToArray());
        var id = string.Join('-', words.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var section = new PageSection(title, id, $"{story.Href}#{id}");
        _sections.Add(section);
        Changed?.Invoke();
        return section;
    }
}

public sealed record PageSection(string Title, string Id, string Href);
