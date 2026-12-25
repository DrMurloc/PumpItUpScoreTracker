using System.Reflection;
using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using ScoreTracker.Storybook.Frame;
using Xunit;

namespace ScoreTracker.Tests.Components.Storybook;

public sealed class EveryComponentTests : StorybookTestBase
{
    private const int MostSettings = 12;

    private static readonly IReadOnlyDictionary<string, string> OneNameOneType = new Dictionary<string, string>
    {
        ["Title"] = "string", ["Label"] = "string", ["Note"] = "string", ["Help"] = "HelpText", ["Mix"] = "MixEnum",
        ["Load"] = "Load", ["Busy"] = "bool", ["Progress"] = "double", ["Disabled"] = "bool", ["Why"] = "string",
        ["Off"] = "bool", ["Picked"] = "bool", ["Empty"] = "string", ["NoneWords"] = "string", ["Error"] = "string",
        ["Optional"] = "bool", ["RememberAs"] = "string", ["Href"] = "string"
    };

    private static IEnumerable<Type> Library => typeof(LibraryFiles).Assembly.GetExportedTypes()
        .Where(type => typeof(ComponentBase).IsAssignableFrom(type) && !type.IsAbstract);

    [Fact]
    [Trait("Verifies", "STORY-002")]
    [Trait("Verifies", "STORY-007")]
    public void EveryComponentHasAPageAnExampleAndWordsForEachOfItsFewSettings()
    {
        var examples = Stories.All.ToDictionary(story => story, story => ExamplesOn(Open(story.Name)).ToArray());

        Assert.NotEmpty(Library);
        Problems.None(Library.SelectMany(component =>
        {
            var page = Stories.All.SingleOrDefault(story => story.Components.Contains(component));
            return Missing(component, page, page == null ? [] : examples[page]);
        }));
    }

    [Fact]
    public void AStateShowsAComponentAndSoDoesCodeThatIsOnlyRead()
    {
        Assert.Contains("<HelpTip />", ExamplesOn(Open("HelpTip")));
        Assert.Contains(ExamplesOn(Open("Usage")), text => text.Contains("<OnDemand Context=\"name\">", StringComparison.Ordinal));
        Assert.DoesNotContain("<Button />", ExamplesOn(Open("Panel")));
    }

    [Theory]
    [InlineData(typeof(NoWords), "NoWords.Loud has no words: put them beside it in [Says(\"…\")]")]
    [InlineData(typeof(Thirteen), "Thirteen has 13 settings, and 12 is the most: it's two components")]
    public void ASettingWithoutWordsAndOneTooManyAreFound(Type component, string problem)
    {
        Assert.Equal([problem], Missing(component, Stories.All[0], [$"<{Settings.NameOf(component)} />"]));
    }

    [Fact]
    public void AComponentWithoutAPageOrAnExampleIsFound()
    {
        Assert.Equal(["Fine has no page: give it one in Stories"], Missing(typeof(Fine), null, []));
        Assert.Equal(["Fine isn't in any example on its page"], Missing(typeof(Fine), Stories.All[0], ["<Finer />"]));
        Assert.Empty(Missing(typeof(Fine), Stories.All[0], ["<Fine Loud=\"true\" />"]));
    }

    [Fact]
    public void ASettingNamedInTheTableMeansOneThingEverywhere()
    {
        Problems.None(Library.SelectMany(component => Settings.Of(component).Parameters
            .Where(setting => OneNameOneType.TryGetValue(setting.Name, out var type) && setting.Type.TrimEnd('?') != type)
            .Select(setting => $"{Settings.NameOf(component)}.{setting.Name} is {setting.Type}, and everywhere else it's {OneNameOneType[setting.Name]}")));
    }

    private static IEnumerable<string> ExamplesOn(IRenderedFragment page)
    {
        return page.FindComponents<Example>().Select(example => ExampleFile.TextOf(example.Instance.Of))
            .Concat(page.FindComponents<Snippet>().Select(snippet => ExampleFile.TextOf(snippet.Instance.Of)))
            .Concat(page.FindComponents<State>().SelectMany(state => state.FindComponents<ComponentBase>()).Select(drawn => $"<{Settings.NameOf(drawn.Instance.GetType())} />"));
    }

    private static IEnumerable<string> Missing(Type component, Story? page, IReadOnlyList<string> examples)
    {
        if (page == null)
        {
            yield return $"{Settings.NameOf(component)} has no page: give it one in Stories";
            yield break;
        }

        if (!examples.Any(text => Regex.IsMatch(text, $@"<{Settings.NameOf(component)}[\s/>]")))
            yield return $"{Settings.NameOf(component)} isn't in any example on its page";

        var settings = Settings.Of(component);
        foreach (var setting in settings.Parameters.Concat(settings.Content).Concat(settings.Events)
                     .Where(setting => string.IsNullOrWhiteSpace(setting.Says)))
            yield return $"{Settings.NameOf(component)}.{setting.Name} has no words: put them beside it in [Says(\"…\")]";
        if (settings.Parameters.Count > MostSettings)
            yield return $"{Settings.NameOf(component)} has {settings.Parameters.Count} settings, and {MostSettings} is the most: it's two components";
    }

    private class Fine : ComponentBase
    {
        [Parameter]
        [Says("Louder than the rest.")]
        public bool Loud { get; set; }
    }

    private sealed class NoWords : ComponentBase
    {
        [Parameter]
        public bool Loud { get; set; }
    }

    private sealed class Thirteen : ComponentBase
    {
        [Parameter] [Says("1")] public int A { get; set; }
        [Parameter] [Says("2")] public int B { get; set; }
        [Parameter] [Says("3")] public int C { get; set; }
        [Parameter] [Says("4")] public int D { get; set; }
        [Parameter] [Says("5")] public int E { get; set; }
        [Parameter] [Says("6")] public int F { get; set; }
        [Parameter] [Says("7")] public int G { get; set; }
        [Parameter] [Says("8")] public int H { get; set; }
        [Parameter] [Says("9")] public int I { get; set; }
        [Parameter] [Says("10")] public int J { get; set; }
        [Parameter] [Says("11")] public int K { get; set; }
        [Parameter] [Says("12")] public int L { get; set; }
        [Parameter] [Says("13")] public int M { get; set; }
        [Parameter] [Says("What stands in it isn't a setting.")] public RenderFragment? ChildContent { get; set; }
        [Parameter] [Says("What it sends isn't one either.")] public EventCallback OnClick { get; set; }
    }
}
