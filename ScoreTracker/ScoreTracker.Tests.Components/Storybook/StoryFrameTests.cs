using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using ScoreTracker.Storybook.Frame;
using ScoreTracker.Tests.ArchitectureTests;
using Xunit;

namespace ScoreTracker.Tests.Components.Storybook;

public sealed class StoryFrameTests : StorybookTestBase
{
    [Theory]
    [Trait("Verifies", "STORY-002")]
    [InlineData(null, "")]
    [InlineData("IconButton", "IconButton")]
    [InlineData("iconbutton", "IconButton")]
    [InlineData("Actions", "Button")]
    [InlineData("TextLink", "TextLink")]
    [InlineData("link", "TextLink")]
    public void APageIsFoundAtTheNameTheCodeUsesAndAtItsTitle(string? name, string page)
    {
        Assert.Equal(page, Stories.Find(name)?.Name);
    }

    [Theory]
    [Trait("Verifies", "STORY-002")]
    [InlineData("BigRedButton")]
    [InlineData("Butto")]
    public void ANameNothingHasFindsNothing(string name)
    {
        Assert.Null(Stories.Find(name));
    }

    [Fact]
    [Trait("Verifies", "STORY-004")]
    public void TheMenuHoldsEveryPageMarksTheOpenOneAndEndsWithTheWayBack()
    {
        var links = Open("Button").FindAll("nav.nav a");

        Assert.Equal(Stories.All.Select(story => story.Href), links.SkipLast(1).Select(a => a.GetAttribute("href")));
        Assert.Equal("Button", Assert.Single(links, a => a.GetAttribute("aria-current") == "page").TextContent.Trim());
        Assert.Equal(("/", "Back to PIU Scores"), (links[^1].GetAttribute("href"), links[^1].TextContent.Trim()));
    }

    [Fact]
    [Trait("Verifies", "STORY-004")]
    public void ThePageSaysWhereItIsAndItsSectionsAreBesideIt()
    {
        var page = Open("Button");

        Assert.Equal("Components / Buttons", page.Find(".crumbs").TextContent);
        Assert.Equal(page.FindAll("#examples > section").Select(section => $"/Components/Button#{section.Id}"),
            page.FindAll(".toc .of-examples a").Select(a => a.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "STORY-004")]
    public void TheNeighboursAreUnderThePage()
    {
        Assert.Equal(["/Components/HelpTip", "/Components/IconButton"],
            Open("Button").FindAll(".pager a").Select(a => a.GetAttribute("href")));
        Assert.Equal(["/Components/Usage"], Open("").FindAll(".pager a").Select(a => a.GetAttribute("href")));
    }

    [Theory]
    [MemberData(nameof(Pages))]
    [Trait("Verifies", "STORY-006")]
    public void TheCodeUnderAnExampleIsTheFileThatDrawsIt(string page)
    {
        foreach (var example in Open(page).FindComponents<Example>().Where(example => !example.Instance.NoCode))
        {
            var file = $"ScoreTracker/{example.Instance.Of.FullName!.Replace("ScoreTracker.Storybook.", "ScoreTracker.Storybook/").Replace("Examples.", "Examples/").Replace($".{example.Instance.Of.Name}", $"/{example.Instance.Of.Name}")}.razor";

            Assert.Equal(SourceTree.ReadAllText(file).ReplaceLineEndings("\n").TrimEnd(),
                example.Find("[data-pane=razor] code").TextContent);
        }
    }

    [Fact]
    public void EveryExampleFileIsOnAPage()
    {
        var shown = Stories.All.SelectMany(story => Open(story.Name).FindComponents<Example>()).Select(example => example.Instance.Of)
            .Concat(Stories.All.Where(story => story.Playground != null).SelectMany(story => InPlayground(story.Playground!)));

        Assert.Equal(typeof(Stories).Assembly.GetTypes().Where(type => type.Namespace?.StartsWith("ScoreTracker.Storybook.Examples.", StringComparison.Ordinal) == true
                && typeof(Microsoft.AspNetCore.Components.ComponentBase).IsAssignableFrom(type)).OrderBy(type => type.FullName),
            shown.OrderBy(type => type.FullName));
    }

    [Fact]
    [Trait("Verifies", "STORY-003")]
    public void ALiveExampleShowsHowItLoadsUntilTheConnectionIsUp()
    {
        var waits = Open("Button").Find(".ex .live");

        Assert.Equal("true", waits.GetAttribute("aria-busy"));
        Assert.True(waits.HasAttribute("inert"));
        Assert.Equal("Import scores", waits.QuerySelector(".piu-btn")!.TextContent);
    }

    [Fact]
    [Trait("Verifies", "STORY-003")]
    public async Task ALiveExampleAnswersOnceItIsUpAndKeepsWhatWasPressed()
    {
        this.RenderInteractive();
        var pairs = Open("Icon").FindComponents<LiveExample>().Single(each => each.FindAll("[aria-label=Favorite]").Count > 0);

        await pairs.Find("[aria-label=Favorite]").ClickAsync(new MouseEventArgs());
        await pairs.Find("[aria-label=Pin]").ClickAsync(new MouseEventArgs());

        Assert.Null(pairs.Find(".live").GetAttribute("aria-busy"));
        Assert.Equal(["true", "true", "false", "false"],
            pairs.FindAll("[aria-pressed]").Select(button => button.GetAttribute("aria-pressed")));
        Assert.Contains("A favorite", pairs.Markup);
    }

    [Fact]
    [Trait("Verifies", "STORY-007")]
    public void EverySettingIsListedAsTheComponentHasIt()
    {
        var rows = Open("Button").FindAll("#api-Button table:first-of-type")[0].QuerySelectorAll("tbody tr")
            .Select(row => row.Children.Select(cell => cell.TextContent).ToArray()).ToArray();

        Assert.Equal(["Kind", "Kind", "Secondary", "Secondary outlined, Primary solid, Quiet words only."], rows[0]);
        Assert.Equal(["Icon", "IconName?", "null", "In front of the words. The waiting mark takes its place, so nothing jumps."], rows[3]);
        Assert.Equal(["Name", "Type", "Default", "What it does"],
            Open("Icon").FindAll("#api-Icon th").Select(cell => cell.TextContent));
        Assert.Equal("required", Open("Icon").Find("#api-Icon tbody tr").Children[2].TextContent);
    }

    [Fact]
    public void WhatAClassDoesStandsInTheSameTables()
    {
        var page = Open("Layout");

        Assert.Equal(["<PageFrame>", "<div class=\"piu-row\">", "<div class=\"piu-stack\">", "<div class=\"piu-grid\">", "<div class=\"piu-split\">",
                "<div class=\"piu-rail\">", "<hr class=\"piu-rule\">", "data-show"],
            page.FindAll("#api h2").Select(heading => heading.TextContent));
        Assert.Equal(["data-align", "center, baseline, start", "center", "How things of different heights line up."],
            page.FindAll("#api-piu-row tbody tr")[1].Children.Select(cell => cell.TextContent));
        Assert.Equal(page.FindAll("#api .api-part").Select(part => $"/Components/Layout#{part.Id}"),
            page.FindAll(".toc .of-api a").Select(a => a.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "STORY-009")]
    [Trait("Verifies", "LANG-009")]
    public void ThePageIsInEnglishAndAnExampleDeclaresTheReadersLanguage()
    {
        var was = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ko-KR");
            var document = RenderComponent<StoryDocument>(p => p.Add(d => d.Story, Stories.Find("TextLink")!));

            Assert.Contains("<html lang=\"en\"", document.Markup);
            Assert.All(Open("TextLink").FindAll(".ex-stage, .duo-stage"), stage => Assert.Equal("ko", stage.GetAttribute("lang")));
        }
        finally
        {
            CultureInfo.CurrentUICulture = was;
        }
    }

    [Fact]
    public void TheDocumentLoadsTheLibrarysFilesAndItsOwn()
    {
        var document = RenderComponent<StoryDocument>(p => p.Add(d => d.Story, Stories.Find("Button")!));

        Assert.Equal(LibraryFiles.Styles.Select(file => LibraryFiles.Folder + file).Append("_content/ScoreTracker.Storybook/storybook.css"),
            document.FindAll("link[rel=stylesheet]").Select(link => link.GetAttribute("href")!).Where(href => !href.StartsWith("https:", StringComparison.Ordinal)));
        Assert.Equal(LibraryFiles.Scripts.Select(file => LibraryFiles.Folder + file).Prepend("_content/ScoreTracker.Storybook/picked.js")
                .Append("_content/ScoreTracker.Storybook/storybook.js").Append("_framework/blazor.web.js").Append("js/reconnect.js"),
            document.FindAll("script").Select(script => script.GetAttribute("src")));
        Assert.Contains("<title>Button · PIU Scores components</title>", document.Markup);
    }

    private static IEnumerable<Type> InPlayground(Playground playground)
    {
        return playground.Knobs.SelectMany(knob => (playground.LookOf(knob) == KnobLook.Switch ? ["true", "false"] : knob.Options.DefaultIfEmpty(knob.Start)).Select(option =>
            {
                var turned = new Turned(playground.Knobs) { [knob.Name] = option };
                return playground.Shown(turned).Values.OfType<Type>();
            })).SelectMany(files => files).Distinct();
    }
}
