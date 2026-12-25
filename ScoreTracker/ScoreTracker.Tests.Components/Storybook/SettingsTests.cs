using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Storybook;

public sealed class SettingsTests : StorybookTestBase
{
    [Fact]
    [Trait("Verifies", "STORY-007")]
    public void ARecordIsListedTheWayOneWritesIt()
    {
        Assert.Equal([("Text", "string", "required"), ("Href", "string", "required")], Listed(typeof(Crumb)));
        Assert.Equal([("Label", "string", "required"), ("Value", "string or RenderFragment", "null"), ("Href", "string?", "null"), ("Help", "HelpText?", "null"), ("Copy", "string?", "null")],
            Listed(typeof(ScoreTracker.Components.Fact)));
        Assert.Equal([("Label", "string", "required"), ("Value", "string?", "required"), ("Other", "StatOther?", "null"), ("Picture", "RenderFragment?", "null")], Listed(typeof(StatItem)).Take(4));
        Assert.Contains(("OnPress", "Action?", "null"), Listed(typeof(StatItem)));
        Assert.Contains(("Tone", "Tone", "Plain"), Listed(typeof(StatItem)));
    }

    [Fact]
    public void ARecordStandsUnderItsComponentWithoutTheBracketsOfATag()
    {
        var page = Open("FactRows");

        Assert.Equal(["<FactRows>", "Fact"], page.FindAll("#api h2").Select(heading => heading.TextContent));
        Assert.Equal(["Label", "string", "required", "What it is"], page.Find("#api-Fact tbody tr").Children.Select(cell => cell.TextContent));
    }

    [Fact]
    public void WhatIsEmptyWhenNobodySetsItSaysSo()
    {
        Assert.Equal([("Names", "IReadOnlyList<string>", "empty")], Listed(typeof(NoNames)));
        Assert.Contains(("Cause", "StageBreakCause", "default"), Listed(typeof(StageEnd)));
    }

    [Fact]
    [Trait("Verifies", "STORY-007")]
    public void ARecordASettingAsksForIsOnThePageOfItsComponentWithWordsForEachOfItsOwn()
    {
        Problems.None(Stories.All.SelectMany(story => story.Components.SelectMany(component => Settings.PropertiesOf(component))
            .Select(setting => RecordIn(setting.PropertyType)).OfType<Type>().Distinct().Select(record =>
                !story.Records.Contains(record) ? $"{story.Title} asks for a {record.Name}: name it in its Records"
                : Settings.Of(record).Parameters.FirstOrDefault(setting => string.IsNullOrWhiteSpace(setting.Says)) is { } silent ? $"{record.Name}.{silent.Name} has no words: put them beside it in [Says(\"…\")]"
                : null)));
        Assert.Equal(typeof(Crumb), RecordIn(typeof(IReadOnlyList<Crumb>)));
        Assert.Null(RecordIn(typeof(Size)));
    }

    private static IEnumerable<(string, string, string)> Listed(Type type) => Settings.Of(type).Parameters.Select(setting => (setting.Name, setting.Type, setting.Default));

    private static Type? RecordIn(Type type)
    {
        var one = type.IsGenericType ? type.GetGenericArguments()[0] : type;
        return one.Assembly == typeof(Crumb).Assembly && one.GetMethod("<Clone>$") != null ? one : null;
    }

    private sealed class NoNames : ComponentBase
    {
        [Parameter]
        [Says("Who is on it.")]
        public IReadOnlyList<string> Names { get; set; } = [];
    }
}
