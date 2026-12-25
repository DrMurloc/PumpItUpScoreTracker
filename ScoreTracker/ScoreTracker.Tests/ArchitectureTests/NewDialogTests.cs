using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Nothing of MudBlazor's stands inside a <c>&lt;Dialog&gt;</c> of the component library (ADR-003, D8). The
///     browser puts that dialog above everything else on the page and makes the rest dead, while MudBlazor draws its
///     lists, menus and messages at the end of the page: they'd open behind the dialog, where nobody can press them.
///     So a dialog moves to the library when everything in it has, and a page's messages move with its first one.
///     <para>
///         What stands in a dialog is followed as far as the source tells: its tags, the components those are made
///         of, the fragments it names from the same file, and, when it has a <c>data-slot</c>, what an
///         <c>&lt;OnDemand&gt;</c> draws there. Beside a dialog, and inside a <c>&lt;MudDialog&gt;</c>, MudBlazor is
///         none of this rule's business. A tag in the library or in its storybook means one of theirs, also when a
///         component of the site has the same name: neither project can reach the site.
///     </para>
/// </summary>
public sealed class NewDialogTests
{
    private const string Site = "ScoreTracker/ScoreTracker/";
    private const string Library = "ScoreTracker/ScoreTracker.Components/";
    private const string Storybook = "ScoreTracker/ScoreTracker.Storybook/";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);
    private static readonly Regex Tag = new(@"<(?<name>[A-Z]\w*)", RegexOptions.None, Patience);
    private static readonly Regex Named = new(@"@(?<name>[A-Z_]\w*)", RegexOptions.None, Patience);
    private static readonly Regex Service = new(@"\b(?:ISnackbar|IDialogService)\b", RegexOptions.None, Patience);

    [Fact]
    public void NothingOfMudBlazorsStandsInsideANewDialog()
    {
        var files = UiSource.Files(".razor").ToDictionary(file => file, SourceTree.ReadAllText);
        Assert.True(files.Values.Any(text => Inside(text, "Dialog").Any()), "The scan finds no <Dialog>, so it guards nothing.");

        var problems = Problems(files).ToArray();
        Assert.True(problems.Length == 0,
            "MudBlazor's lists and messages open behind the library's dialog, where nobody can press them. Move what is in it first:" +
            Environment.NewLine + string.Join(Environment.NewLine, problems));
    }

    [Theory]
    [InlineData("<Dialog Title=\"Score\"><MudSelect T=\"string\" /></Dialog>", "Pages/Page.razor:1 Dialog > MudSelect")]
    [InlineData("<p />\n<Dialog Title=\"@(a > b ? \"x\" : \"y\")\">\n<ChildContent><Form /></ChildContent>\n</Dialog>", "Pages/Page.razor:2 Dialog > Form > Row > MudTextField")]
    [InlineData("<Dialog Title=\"Score\">@Body</Dialog>\n@code {\n    private RenderFragment Body => @<div>\n        <MudChip />\n    </div>;\n}", "Pages/Page.razor:1 Dialog > Body > MudChip")]
    [InlineData("<Dialog Title=\"Score\" Foot=\"@Buttons\" />\n@code {\n    private RenderFragment Buttons => @<MudButton />;\n}", "Pages/Page.razor:1 Dialog > Buttons > MudButton")]
    [InlineData("<Dialog Title=\"One\"><Dialog Title=\"Two\" /><MudMenu /></Dialog>", "Pages/Page.razor:1 Dialog > MudMenu")]
    [InlineData("<Dialog Title=\"Score\"><div data-slot=\"odin\"></div></Dialog>", "Pages/Page.razor:1 Dialog > OnDemand > MudTable")]
    [InlineData("<Dialog Title=\"Score\"><Says /></Dialog>", "Pages/Page.razor:1 Dialog > Says > ISnackbar")]
    [InlineData("@inject ISnackbar Snackbar\n<Dialog Title=\"Score\" />", "Pages/Page.razor:2 Dialog, and ISnackbar on the page")]
    public void HoweverItGotThereItIsFound(string page, string problem)
    {
        Assert.Equal([problem], Problems(With(page)));
    }

    [Theory]
    [InlineData("<MudButton /><Dialog Title=\"Score\"><Plain /></Dialog><MudSelect T=\"string\" />")]
    [InlineData("<MudDialog><DialogContent><MudSelect T=\"string\" /></DialogContent></MudDialog>")]
    [InlineData("<DialogHost><MudButton /></DialogHost>")]
    [InlineData("<div data-slot=\"odin\"></div>")]
    public void BesideItAndInAnOldOneMudBlazorIsFine(string page)
    {
        Assert.Empty(Problems(With(page)));
    }

    [Theory]
    [InlineData(Library, false)]
    [InlineData(Storybook, false)]
    [InlineData(Site, true)]
    public void ANameTwoComponentsHaveIsTheSitesOnlyOnTheSite(string project, bool isFound)
    {
        var problems = Problems(new Dictionary<string, string>
        {
            [$"{project}Page.razor"] = "<Dialog Title=\"Odin\"><Bubble /></Dialog>", [$"{Library}Charts/Bubble.razor"] = "<img />", [$"{Site}Components/Bubble.razor"] = "<MudImage />"
        });

        Assert.Equal(isFound ? [$"{project}Page.razor:1 Dialog > Bubble > MudImage"] : [], problems);
    }

    private static Dictionary<string, string> With(string page)
    {
        return new Dictionary<string, string>
        {
            ["Pages/Page.razor"] = page,
            ["Components/Form.razor"] = "<Plain /><Row />",
            ["Components/Row.razor"] = "<MudTextField />",
            ["Components/Plain.razor"] = "<Button>Save</Button>",
            ["Components/Says.razor"] = "@inject ISnackbar Snackbar",
            ["Components/Pieces.razor"] = "<OnDemand Context=\"name\"><MudTable /></OnDemand>"
        };
    }

    private static IEnumerable<string> Problems(IReadOnlyDictionary<string, string> files)
    {
        foreach (var (file, text) in files)
        foreach (var (inside, line) in Inside(text, "Dialog"))
        {
            if (TrailToMudBlazor(files, file, inside) is { } trail) yield return $"{file}:{line} {trail}";
            else if (Service.Match(text) is { Success: true } service) yield return $"{file}:{line} Dialog, and {service.Value} on the page";
        }
    }

    private static string? TrailToMudBlazor(IReadOnlyDictionary<string, string> files, string page, string inside)
    {
        var pending = new Queue<(string File, string Markup, string Trail)>([(page, inside, "Dialog")]);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        while (pending.TryDequeue(out var at))
        {
            if (at.File != page && Service.Match(at.Markup) is { Success: true } service) return $"{at.Trail} > {service.Value}";
            foreach (var name in Tag.Matches(at.Markup).Select(m => m.Groups["name"].Value).Where(name => name != "Dialog"))
            {
                if (name.StartsWith("Mud", StringComparison.Ordinal)) return $"{at.Trail} > {name}";
                foreach (var file in files.Keys.Where(f => f.EndsWith($"/{name}.razor", StringComparison.Ordinal) && CanReach(at.File, f) && seen.Add(f)))
                    pending.Enqueue((file, files[file], $"{at.Trail} > {name}"));
            }

            foreach (var name in Named.Matches(at.Markup).Select(m => m.Groups["name"].Value).Where(name => seen.Add($"{at.File}#{name}")))
                if (FragmentIn(files[at.File], name) is { } fragment)
                    pending.Enqueue((at.File, fragment, $"{at.Trail} > {name}"));

            if (at.Markup.Contains("data-slot", StringComparison.Ordinal))
                foreach (var (piece, _) in files.Values.SelectMany(text => Inside(text, "OnDemand")).Where(piece => seen.Add(piece.Markup)))
                    pending.Enqueue((page, piece, $"{at.Trail} > OnDemand"));
        }

        return null;
    }

    private static bool CanReach(string from, string component)
    {
        return !component.StartsWith(Site, StringComparison.Ordinal) || !(from.StartsWith(Library, StringComparison.Ordinal) || from.StartsWith(Storybook, StringComparison.Ordinal));
    }

    private static string? FragmentIn(string text, string name)
    {
        var fragment = Regex.Match(text, $@"RenderFragment(?:<[^>\n]*>)?\??\s+{name}\b[^=;{{]*=>(?<drawn>.*?);\s*$", RegexOptions.Singleline | RegexOptions.Multiline, Patience);
        return fragment.Success ? fragment.Groups["drawn"].Value : null;
    }

    private static IEnumerable<(string Markup, int Line)> Inside(string text, string element)
    {
        foreach (Match open in Regex.Matches(text, $@"<{element}(?=[\s/>])", RegexOptions.None, Patience))
        {
            var from = EndOfTag(text, open.Index);
            var to = text[from - 2] == '/' ? from : ClosedAt(text, element, from);
            yield return (text[(open.Index + 1)..to], text.AsSpan(0, open.Index).Count('\n') + 1);
        }
    }

    private static int EndOfTag(string text, int at)
    {
        var (quoted, deep) = (false, 0);
        for (; at < text.Length; at++)
            switch (text[at])
            {
                case '"' when deep == 0: quoted = !quoted; break;
                case '(' when quoted: deep++; break;
                case ')' when quoted: deep--; break;
                case '>' when !quoted: return at + 1;
            }

        return at;
    }

    private static int ClosedAt(string text, string element, int from)
    {
        var deep = 1;
        foreach (Match tag in Regex.Matches(text[from..], $@"</{element}>|<{element}(?=[\s/>])", RegexOptions.None, Patience))
        {
            if (tag.Value[1] == '/') deep--;
            else if (text[EndOfTag(text, from + tag.Index) - 2] != '/') deep++;
            if (deep == 0) return from + tag.Index;
        }

        return text.Length;
    }
}
