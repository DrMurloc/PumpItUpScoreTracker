using System.Globalization;
using System.Text.Json;
using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Web.Pages.Dev;

public sealed class MockedYear(JsonElement facts, JsonElement said, Func<string, Guid> chartCalled)
{
    private const string Scored = "You scored {0} charts this year.";

    private readonly IReadOnlyList<(string Text, IReadOnlyList<JsonElement> Values)> _lines = said.GetProperty("lines")
        .EnumerateArray().Select(line => (line.GetProperty("k").GetString()!,
            (IReadOnlyList<JsonElement>)line.GetProperty("a").EnumerateArray().ToArray())).ToArray();

    private int? ScoredCharts => _lines.Any(line => line.Text == Scored)
        ? _lines.First(line => line.Text == Scored).Values[0].GetProperty("v").GetInt32()
        : null;

    public WhatHappened Read()
    {
        var only = _lines[^1].Text == Scored ? _lines[^2] : _lines[^1];
        var isOnPhoenixAlone = _lines.Any(line => line.Text == Scored) || only.Text.StartsWith("You beat");
        return said.GetProperty("title").GetProperty("k").GetString() switch
        {
            "The Debut" => Debut(),
            "New Ground" when only.Text.StartsWith("You passed") => new WhatHappened.NewGroundOnPhoenix(Count(only, 0), ScoredCharts),
            "New Ground" => new WhatHappened.NewGround(Count(only, 0), Count(only, 1)),
            "The Rebuild" => new WhatHappened.TheRebuild(Count(only, 0), only.Values.Count > 1 ? Count(only, 1) : 0, SoFar("again")),
            "The Holdout" => new WhatHappened.TheHoldout(only.Text.StartsWith("Last seen") && Days("phoenixDays").Count == 0 ? [Day(only, 0)] : Days("phoenixDays"),
                only.Values.Count > 1 ? new PlaysSince(Count(only, 0), Count(only, 1)) : null, ScoredCharts),
            "The Breakthrough" when only.Values.Count == 2 => new WhatHappened.TheBreakthroughOnPhoenix(
                Level(only, 0).Type, Level(only, 0).Level, Level(only, 1).Level, ScoredCharts),
            "The Breakthrough" => Breakthrough(only),
            "The Last Dance" => LastDance(),
            "The Climb" when Text(only, 0) == null => new WhatHappened.TheClimbOnPhoenix(Number(only, 0), Number(only, 1), ScoredCharts),
            "The Climb" => new WhatHappened.TheClimb(Level(only, 0).Type, Level(only, 0).Level, Level(only, 1).Level, Hardest(only)),
            "The Comeback" => Comeback(),
            "The Upgrade" when isOnPhoenixAlone => new WhatHappened.TheUpgradeOnPhoenix(Count(only, 0), ScoredCharts),
            "The Upgrade" => new WhatHappened.TheUpgrade(Count(only, 0), Count(only, 1), Numbers("rematches")),
            "The Grudge Match" => GrudgeMatch(only),
            "The Marathon" => new WhatHappened.TheMarathon(Days("days") is { Count: > 0 } days ? days : AnyDays(Count(only, 0))),
            "The Cameo" => new WhatHappened.TheCameo(Count(_lines[0], 0), _lines[0].Values.Count > 1 ? Count(_lines[0], 1) : null,
                _lines.Count > 1 ? Count(_lines[1], 0) : null, WentBack()),
            _ => new WhatHappened.TheCrossover(Count(only, 0), only.Text.Contains("together"))
        };
    }

    private WhatHappened.TheDebut Debut()
    {
        var first = _lines.FirstOrDefault(line => line.Text.StartsWith("First song"));
        var arrived = _lines.FirstOrDefault(line => line.Text.StartsWith("You're the"));
        var fresh = SoFar("fresh");
        return new WhatHappened.TheDebut(fresh.Length > 2
            ? fresh
            : Days("phoenixDays").Select((day, i) => new SoFar(day, i + 1)).ToArray())
        {
            WasHereBefore = _lines[0].Text.StartsWith("This is the year"),
            FirstPlay = first.Text == null ? null : new FirstPlay(chartCalled(Text(first, 0)!), Day(first, 1)),
            PlaceAmongRisePlayers = arrived.Text == null ? null : Count(arrived, 0)
        };
    }

    private WhatHappened.TheBreakthrough Breakthrough((string Text, IReadOnlyList<JsonElement> Values) line)
    {
        var (type, now) = Level(line, 1);
        var played = Days("phoenixDays").Concat(Days("days")).Order().ToArray();
        return new WhatHappened.TheBreakthrough(type, Level(line, 0).Level, now, chartCalled($"{Text(line, 2)} {Text(line, 1)}"),
            Hardest(line).Where(hardest => hardest.Level == now).Select(hardest => (DateOnly?)hardest.Day).FirstOrDefault(),
            played.Length > 0 ? played[0] : null, played.Length > 0 ? played[^1] : null);
    }

    private WhatHappened.TheLastDance LastDance()
    {
        var month = Count(_lines[0], 0);
        var isBefore = _lines[0].Text.Contains("before");
        var lastSeen = isBefore || month > WhatHappened.Phoenix2CameOut.Month
            ? new DateOnly(2026, month, 1)
            : WhatHappened.Phoenix2CameOut;
        var left = _lines.FirstOrDefault(line => line.Text.Contains("right where you left them"));
        return new WhatHappened.TheLastDance(lastSeen, left.Text == null ? null : Count(left, 0), ScoredCharts, Days("phoenixDays").Count);
    }

    private WhatHappened.TheComeback Comeback()
    {
        var back = Day(_lines[0], 1);
        var played = Days("phoenixDays").Concat(Days("days")).Append(back).Order().ToArray();
        return new WhatHappened.TheComeback(Count(_lines[0], 0), back, Count(_lines[1], 0), played[0], played[^1]);
    }

    private WhatHappened.TheGrudgeMatch GrudgeMatch((string Text, IReadOnlyList<JsonElement> Values) line)
    {
        var tries = facts.TryGetProperty("tries", out var told) && told.ValueKind == JsonValueKind.String
            ? told.GetString()!
            : new string('F', Count(line, 1)) + new string('P', Count(line, 2));
        return new WhatHappened.TheGrudgeMatch(chartCalled(Text(line, 0)!), tries.Select(run => run == 'P').ToArray());
    }

    private bool WentBack()
    {
        var days = Days("days");
        return days.Count == 0 || Days("phoenixDays").Any(day => day > days[^1]);
    }

    private HardestOfADay[] Hardest((string Text, IReadOnlyList<JsonElement> Values) line)
    {
        var type = Text(line, 0)![..1];
        return List("hardest").Where(told => told[1].GetString() == type)
            .Select(told => new HardestOfADay(DayOf(told[0].GetInt32()), told[2].GetInt32())).ToArray();
    }

    private SoFar[] SoFar(string name)
    {
        return List(name).Select(told => new SoFar(DayOf(told[0].GetInt32()), told[1].GetInt32())).ToArray();
    }

    private IReadOnlyList<DateOnly> Days(string name)
    {
        return Numbers(name).Select(DayOf).ToArray();
    }

    private static DateOnly[] AnyDays(int count)
    {
        return Enumerable.Range(1, count).Select(DayOf).ToArray();
    }

    private int[] Numbers(string name)
    {
        return List(name).Select(number => number.GetInt32()).ToArray();
    }

    private IEnumerable<JsonElement> List(string name)
    {
        return facts.ValueKind == JsonValueKind.Object && facts.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray()
            : [];
    }

    private static DateOnly DayOf(int dayOfTheYear)
    {
        return new DateOnly(2026, 1, 1).AddDays(dayOfTheYear - 1);
    }

    private static string? Text((string Text, IReadOnlyList<JsonElement> Values) line, int place)
    {
        return line.Values[place].TryGetProperty("t", out var text) ? text.GetString() : null;
    }

    private static int Count((string Text, IReadOnlyList<JsonElement> Values) line, int place)
    {
        return line.Values[place].GetProperty("v").GetInt32();
    }

    private static double Number((string Text, IReadOnlyList<JsonElement> Values) line, int place)
    {
        return line.Values[place].GetProperty("v").GetDouble();
    }

    private static DateOnly Day((string Text, IReadOnlyList<JsonElement> Values) line, int place)
    {
        return DateOnly.Parse(line.Values[place].GetProperty("v").GetString()!, CultureInfo.InvariantCulture);
    }

    private static (ScoreTracker.SharedKernel.Enums.ChartType Type, int Level) Level(
        (string Text, IReadOnlyList<JsonElement> Values) line, int place)
    {
        return MockedProofs.LevelCalled(Text(line, place)!);
    }
}
