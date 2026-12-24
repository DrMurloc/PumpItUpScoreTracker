using System.Text.RegularExpressions;

namespace ScoreTracker.Storybook.Frame;

public sealed class PageContents(Story story)
{
    private readonly List<PageSection> _sections = [];

    public event Action? Changed;

    public IReadOnlyList<PageSection> Sections => _sections;

    public PageSection Add(string title)
    {
        var id = Regex.Replace(title.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
        var section = new PageSection(title, id, $"{story.Href}#{id}");
        _sections.Add(section);
        Changed?.Invoke();
        return section;
    }
}

public sealed record PageSection(string Title, string Id, string Href);
