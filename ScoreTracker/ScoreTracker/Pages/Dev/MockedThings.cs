using System.Text.Json;
using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Web.Pages.Dev;

public sealed class MockedThings
{
    private readonly Dictionary<string, (string Kind, string Name, int Holders)> _things = new();

    public MockedThings(string folder)
    {
        var file = Path.Combine(folder, "things.json");
        if (!File.Exists(file)) return;

        using var told = JsonDocument.Parse(File.ReadAllText(file));
        foreach (var thing in told.RootElement.GetProperty("things").EnumerateArray())
            _things[thing.GetProperty("id").GetString()!] = (thing.GetProperty("kind").GetString()!,
                thing.GetProperty("name").GetString()!, thing.GetProperty("holders").GetInt32());
    }

    public Dictionary<T, int> HoldersOf<T>(string kind) where T : struct, Enum
    {
        return _things.Values.Where(thing => thing.Kind == kind)
            .ToDictionary(thing => MockedDeck.Named<T>(thing.Name), thing => thing.Holders);
    }

    public string NameOf(string id)
    {
        return _things[id].Name.Replace("{Name}", "{0}");
    }

    public RecapSummary SummaryOf(JsonElement person, Func<string, Guid> chartCalled)
    {
        var held = person.TryGetProperty("has", out var has)
            ? has.EnumerateArray().Select(thing => thing.GetString()!).Where(_things.ContainsKey).Distinct().ToArray()
            : Array.Empty<string>();
        var achievements = held.Where(thing => _things[thing].Kind == "achievement")
            .ToDictionary(thing => MockedDeck.Named<Achievement2026>(_things[thing].Name), _ => new Achieved(null, null, null, null));
        if (person.TryGetProperty("story", out var story))
            achievements[MockedDeck.Named<Achievement2026>(_things[story.GetProperty("thing").GetString()!].Name)] =
                WhatHappened(story.GetProperty("say"), chartCalled(story.GetProperty("chart").GetString()!));

        return new RecapSummary(false)
        {
            Type = MockedGroups.TypeCalled(MockedDeck.Text(person, "type")),
            Year = MockedDeck.Text(person, "year") is { } year ? MockedDeck.Named<KindOfYear2026>(year) : null,
            Badges = held.Where(thing => _things[thing].Kind == "badge").Select(thing => MockedDeck.Named<Badge2026>(_things[thing].Name))
                .ToArray(),
            Achievements = achievements
        };
    }

    private static Achieved WhatHappened(JsonElement said, Guid chart)
    {
        var values = said.GetProperty("a").EnumerateArray().Select(value => value.GetProperty("v").GetInt32()).ToArray();
        return MockedDeck.TextOf(said) switch
        {
            "{0} plays, best {1}." => new Achieved(chart, values[0], null, values[1]),
            "Passed first try. {0} of {1} others did." => new Achieved(chart, values[0], values[1], null),
            "{0}, the same backward." => new Achieved(chart, null, null, values[0]),
            "First in the world, alone." => new Achieved(chart, 1, null, null),
            var text when text.StartsWith("First in the world, tied") => new Achieved(chart, values[0] + 1, null, null),
            _ => new Achieved(chart, values.Length > 0 ? values[0] : null, null, null)
        };
    }
}
