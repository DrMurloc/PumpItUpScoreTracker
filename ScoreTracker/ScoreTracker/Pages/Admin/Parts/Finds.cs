using System.Text;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public enum FindKind
{
    Button,
    Job,
    Page,
    Tool,
    Feature,
    Server,
    Issue,
    Gone
}

public sealed record Find(FindKind Kind, string Name, string What, AdminPart? Part, string? Href)
{
    public string? OldName { get; init; }

    public string? OldNameOfAnyMix => OldName?.Replace("{mix} ", "");

    public string OtherWords { get; init; } = "";

    public IconName Icon => Kind switch
    {
        FindKind.Button => IconName.Try,
        FindKind.Job => IconName.Timer,
        FindKind.Page => IconName.Link,
        FindKind.Tool => IconName.CommunityTools,
        FindKind.Feature => IconName.Settings,
        FindKind.Server => IconName.OfficialPlace,
        FindKind.Issue => IconName.Graph,
        _ => IconName.Veto
    };
}

public sealed record Finds(IReadOnlyList<Find> All)
{
    private const int MostShown = 7;

    public IReadOnlyList<Find> Shown => All.Take(MostShown).ToArray();

    public int More => Math.Max(0, All.Count - MostShown);
}

public sealed class AllThatCanBeFound(IReadOnlyList<ToolInBriefRecord> tools, IReadOnlyList<TransientIssue> issues, IReadOnlyCollection<ToolHealthRecord> health, DateTimeOffset now)
{
    private const string AnyMix = "Phoenix 2 Rise Arcade";

    private readonly Find[] _all =
    [
        .. AdminParts.All.SelectMany(part => part.OneLastPress.Concat(part.Buttons).SelectMany(button => FindsOf(button, part))),
        .. AdminParts.All.SelectMany(part => part.Jobs.SelectMany(job => job.OldNames.Select(old => new Find(FindKind.Button, $"Run {job.Name} now", job.What, part, $"{part.Href}?do={job.Id}") { OldName = old }))),
        .. AdminParts.All.SelectMany(part => part.Jobs.Select(job => new Find(FindKind.Job, job.Name, job.What, part, $"{part.Href}/{job.Id}") { OtherWords = job.Id })),
        .. AdminParts.All.SelectMany(part => part.Pages.Select(page => new Find(FindKind.Page, page.Name, page.What, part, page.Href))),
        .. tools.Select(tool => new Find(FindKind.Tool, tool.Name, tool.Description ?? "A tool without a description", AdminParts.Tools, "/Admin/CommunityTools")),
        .. Enum.GetValues<FeatureToggle>().Select(toggle => new Find(FindKind.Feature, toggle.Info().Title, "A feature: who sees it", AdminParts.Site, "/Admin/Toggles")),
        .. WhatHangs.Servers.Select(server => new Find(FindKind.Server, server.Name, server.What, null, $"/Admin?see={server.Id}")),
        .. issues.Select(issue => new Find(FindKind.Issue, issue.Title(), issue.Seen(now), issue.Part(), issue.Address()) { OtherWords = $"{issue.What(health)} {string.Join(' ', issue.Errors.Select(error => $"{error.Kind} {error.Text}"))}" }),
        .. AdminParts.Gone.Select(gone => new Find(FindKind.Gone, gone.Name, gone.Why, AdminParts.Of(gone.PartId), null) { OldName = gone.Name })
    ];

    public Finds? Find(string typed)
    {
        var words = Plain(typed).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0
            ? null
            : new Finds(_all.Select(find => (Find: find, Place: PlaceOf(find, words))).Where(each => each.Place != null).OrderBy(each => each.Place).Select(each => each.Find).ToArray());
    }

    private static (int Where, int Kind)? PlaceOf(Find find, IReadOnlyList<string> words)
    {
        var (name, old) = (Plain(find.Name), Plain((find.OldName ?? "").Replace("{mix}", AnyMix)));
        var kind = find.Kind switch { FindKind.Button => 0, FindKind.Gone => 2, _ => 1 };
        if (find.Kind != FindKind.Gone && HasAll(name)) return (0, kind);
        if (HasAll(old)) return (1, kind);
        return HasAll($"{name} {old} {Plain(find.What)} {Plain(find.OtherWords)} {Plain(find.Part?.Name ?? "")}") ? (2, kind) : null;

        bool HasAll(string text) => words.All(text.Contains);
    }

    private static IEnumerable<Find> FindsOf(AdminButton button, AdminPart part)
    {
        var find = new Find(FindKind.Button, button.Name, button.What, part, part.HrefOf(button)) { OldName = button.OldName, OtherWords = button.When ?? "" };
        return button.IsNamedAfterItsMix
            ? button.Mixes.Select(mix => find with { Name = button.NameOn(mix), OldName = button.NameOfItsRun(mix), Href = part.HrefOf(button, mix) })
            : [find];
    }

    private static string Plain(string text)
    {
        var plain = new StringBuilder(text.Length);
        foreach (var letter in text.ToLowerInvariant())
            if (char.IsLetterOrDigit(letter)) plain.Append(letter);
            else if (letter is ' ' or '-' or '/') plain.Append(' ');
        return plain.ToString();
    }
}
