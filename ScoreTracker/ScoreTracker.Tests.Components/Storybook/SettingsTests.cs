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
            .SelectMany(setting => RecordsIn(setting.PropertyType)).Distinct().Select(record =>
                !story.Records.Any(listed => Open(listed) == record) ? $"{story.Title} asks for a {Settings.NameOf(record)}: name it in its Records"
                : Settings.Of(record).Parameters.FirstOrDefault(setting => string.IsNullOrWhiteSpace(setting.Says)) is { } silent ? $"{Settings.NameOf(record)}.{silent.Name} has no words: put them beside it in [Says(\"…\")]"
                : null)));
        Assert.Equal([typeof(Crumb)], RecordsIn(typeof(IReadOnlyList<Crumb>)));
        Assert.Equal([typeof(ChartItem), typeof(Column<>)], RecordsIn(typeof(IReadOnlyList<Column<ChartItem>>)));
        Assert.Empty(RecordsIn(typeof(Size)));
    }

    private static IEnumerable<(string, string, string)> Listed(Type type) => Settings.Of(type).Parameters.Select(setting => (setting.Name, setting.Type, setting.Default));

    private static IEnumerable<Type> RecordsIn(Type type)
    {
        if (type.IsGenericParameter) return type.GetGenericParameterConstraints().Where(least => least.IsClass).SelectMany(RecordsIn);
        var inside = type.GetGenericArguments().SelectMany(RecordsIn);
        return type.Assembly == typeof(Crumb).Assembly && type.GetMethod("<Clone>$") != null ? inside.Append(Open(type)) : inside;
    }

    private static Type Open(Type type) => type.IsGenericType ? type.GetGenericTypeDefinition() : type;

    [Fact]
    [Trait("Verifies", "STORY-007")]
    public void AComponentAndARecordOfSomeTypeAreListedTheWayOneWritesThem()
    {
        Assert.Equal(("Board", "Board"), (Settings.Of(typeof(Board<>)).Name, Settings.Of(typeof(Board<>)).Heading));
        Assert.Contains(("Rows", "IReadOnlyList<BoardEntry>", "required"), Listed(typeof(Board<>)));
        Assert.Contains(("Columns", "IReadOnlyList<Column<BoardEntry>>", "required"), Listed(typeof(Board<>)));
        Assert.Contains(("You", "BoardEntry?", "null"), Listed(typeof(Board<>)));
        Assert.Contains(("Find", "Func<string, CancellationToken, Task<IReadOnlyList<Found<BoardEntry>>>>?", "null"), Listed(typeof(Board<>)));

        Assert.Equal(("ColumnPicker", "ColumnPicker<T>"), (Settings.Of(typeof(ColumnPicker<>)).Name, Settings.Of(typeof(ColumnPicker<>)).Heading));
        Assert.Contains(("Columns", "IReadOnlyList<Column<T>>", "required"), Listed(typeof(ColumnPicker<>)));

        Assert.Equal(("NumberField", "NumberField<T>"), (Settings.Of(typeof(NumberField<>)).Name, Settings.Of(typeof(NumberField<>)).Heading));
        Assert.Contains(("Min", "T?", "null"), Listed(typeof(NumberField<>)));
        Assert.Contains(("Step", "T", "1"), Listed(typeof(NumberField<>)));
        Assert.Contains(("Quick", "IReadOnlyList<T>?", "null"), Listed(typeof(NumberField<>)));
        Assert.Contains(("ValueChanged", "EventCallback<T?>", "–"), Settings.Of(typeof(NumberField<>)).Events.Select(each => (each.Name, each.Type, "–")));

        Assert.Equal(("Column", "Column<BoardEntry>"), (Settings.Of(typeof(Column<BoardEntry>)).Name, Settings.Of(typeof(Column<BoardEntry>)).Heading));
        Assert.Contains(("Title", "string", "required"), Listed(typeof(Column<BoardEntry>)));
        Assert.Contains(("SortKey", "Func<BoardEntry, object?>?", "null"), Listed(typeof(Column<BoardEntry>)));
    }

    [Fact]
    public void WhatCSharpWritesInItsOwnWayIsWrittenThatWayToo()
    {
        Assert.Equal([("Names", "string[]", "required"), ("Best", "(string, int)?", "null"), ("Anything", "object", "required")], Listed(typeof(Odd)));
    }

    private sealed record Odd
    {
        [Says("Who is on it.")]
        public required string[] Names { get; init; }

        [Says("Who is first, and with what.")]
        public (string Name, int Score)? Best { get; init; }

        [Says("Whatever it is.")]
        public required object Anything { get; init; }
    }

    private sealed class NoNames : ComponentBase
    {
        [Parameter]
        [Says("Who is on it.")]
        public IReadOnlyList<string> Names { get; set; } = [];
    }
}
