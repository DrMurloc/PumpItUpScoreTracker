using System.Globalization;
using System.Text.Json;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Pages.Dev;

public sealed class MockedStart(JsonElement told, Func<string, Guid> chartCalled)
{
    private const int AnyPlaceAtTheDoor = 1;

    private MixEnum Game => Is("riseOnly") ? MixEnum.Rise : Is("phoenixOnly") ? MixEnum.Phoenix : MixEnum.Phoenix2;

    public HelloSlide? Hello()
    {
        return MockedDeck.SlideOf(told, "hello") == null
            ? null
            : new HelloSlide(MockedDeck.FactsOf(told, "hello")!.Value.GetProperty("nth") is { ValueKind: JsonValueKind.Number } place
                ? place.GetInt32()
                : AnyPlaceAtTheDoor, Is("riseOnly"));
    }

    public NameGotHereFirstSlide? NameGotHereFirst()
    {
        if (MockedDeck.SlideOf(told, "known") is not { } slide) return null;

        var best = MockedDeck.LinesOf(slide).Where(line => MockedDeck.TextOf(line).StartsWith("Best since"))
            .Select(line => line.GetProperty("a").EnumerateArray().ToArray()).FirstOrDefault();
        return new NameGotHereFirstSlide(MockedDeck.FactsOf(told, "known")!.Value.GetProperty("weeks").EnumerateArray()
            .Select(week => new WeekOnTheBoards(DateOnly.Parse(week[0].GetString()!, CultureInfo.InvariantCulture), week[1].GetInt32())).ToArray())
        {
            BestPlace = best?[0].GetProperty("v").GetInt32(),
            ChartOfTheBestPlace = best is [_, var chart] ? chartCalled(chart.GetProperty("t").GetString()!) : null
        };
    }

    public BroughtSlide? Brought()
    {
        if (MockedDeck.SlideOf(told, "brought") is not { } slide) return null;

        var facts = MockedDeck.FactsOf(told, "brought")!.Value;
        var lines = MockedDeck.LinesOf(slide).ToArray();
        return new BroughtSlide(Game, facts.GetProperty("charts").GetInt32())
        {
            Plays = facts.TryGetProperty("plays", out var plays) ? plays.GetInt32() : null,
            Since = MockedDeck.Text(facts, "since") is { } since ? DateOnly.Parse(since, CultureInfo.InvariantCulture) : null,
            IsUndefeated = facts.TryGetProperty("undefeated", out var undefeated) && undefeated.GetBoolean(),
            ChartsByName = NamedIn(facts, lines),
            ChartsOnRise = CountOf(lines, "And "),
            Titles = CountOf(lines, "{0} titles."),
            PerfectGames = CountOf(lines, "{0} Perfect Game")
        };
    }

    public AheadSlide? Ahead()
    {
        return MockedDeck.SlideOf(told, "ahead") is { } slide && MockedDeck.FactsOf(told, "ahead") is { } facts
            ? new AheadSlide(facts.GetProperty("people").GetInt32(), ScoreIn(facts),
                MockedDeck.TextOf(slide.GetProperty("say").GetProperty("title")).StartsWith("Already"))
            : null;
    }

    public ScoreOnAMix? HardestPass()
    {
        return MockedDeck.SlideOf(told, "best") == null ? null : ScoreIn(MockedDeck.FactsOf(told, "best")!.Value);
    }

    public WhatComesNext? Next()
    {
        return MockedDeck.SlideOf(told, "next") == null ? null
            : !Is("new") ? WhatComesNext.Phoenix2
            : Is("riseOnly") ? WhatComesNext.KeepTheWatcherOpen : WhatComesNext.ImportAfterEverySession;
    }

    public InPlaceOfARecap? InItsPlace(bool isLate, bool isYours)
    {
        var hasNone = MockedDeck.SlideOf(told, "empty") ?? MockedDeck.SlideOf(told, "kept");
        if (hasNone == null && !isLate) return null;

        if (!isYours) return new InPlaceOfARecap.SatThisOneOut();

        if (isLate) return new InPlaceOfARecap.TooLate(told.GetProperty("meta").GetProperty("plays").GetInt32());

        return MockedDeck.FactsOf(told, "usual") is { } usual
            ? new InPlaceOfARecap.NothingOnRecord(new UsualImport(usual.GetProperty("plays").GetInt32(), usual.GetProperty("charts").GetInt32(),
                usual.GetProperty("titles").GetInt32()))
            : new InPlaceOfARecap.NothingThisYear(MockedDeck.FactsOf(told, "passes")!.Value.GetInt32(),
                MockedDeck.FactsOf(told, "perfectGames")!.Value.GetInt32(), ScoreIn(MockedDeck.FactsOf(told, "hardest")!.Value));
    }

    private IReadOnlyList<ScoreOnAMix> NamedIn(JsonElement facts, IEnumerable<JsonElement> lines)
    {
        if (!facts.TryGetProperty("songs", out var songs)) return [];

        var named = lines.SelectMany(line => line.GetProperty("a").EnumerateArray()).Where(value => value.TryGetProperty("items", out _))
            .SelectMany(value => value.GetProperty("items").EnumerateArray()).Select(chart => chart.GetProperty("t").GetString()).ToList();
        return songs.EnumerateArray().OrderBy(song => named.IndexOf(song.GetProperty("label").GetString()))
            .Select(song => new ScoreOnAMix(Game, chartCalled(song.GetProperty("label").GetString()!), song.GetProperty("score").GetInt32())).ToArray();
    }

    private static int? CountOf(IEnumerable<JsonElement> lines, string text)
    {
        return lines.Where(line => MockedDeck.TextOf(line).StartsWith(text))
            .Select(line => (int?)line.GetProperty("a")[0].GetProperty("v").GetInt32()).FirstOrDefault();
    }

    private ScoreOnAMix ScoreIn(JsonElement facts)
    {
        return new ScoreOnAMix(Game, chartCalled(facts.GetProperty("chart").GetProperty("label").GetString()!), facts.GetProperty("score").GetInt32());
    }

    private bool Is(string what)
    {
        return told.GetProperty("meta").TryGetProperty(what, out var answer) && answer.GetBoolean();
    }
}
