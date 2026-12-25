using System.Text.Json;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Pages.Dev;

public sealed class MockedPlays(JsonElement told, Func<string, Guid> chartCalled)
{
    private const int AnyDayOfTheMonth = 15;
    private const int TooFarApartToTell = 100;
    private const double RoundedDown = .5;

    private static readonly IReadOnlyDictionary<string, MixEnum> Mixes =
        OlderMixes.CameOutIn.Keys.ToDictionary(mix => mix.GetName().Split(" / N")[0]);

    public GrudgeSlide? Grudge()
    {
        if (MockedDeck.SlideOf(told, "grudge") == null) return null;

        var facts = MockedDeck.FactsOf(told, "grudge")!.Value;
        return new GrudgeSlide(Label(facts.GetProperty("chart")),
            facts.GetProperty("tries").GetString()!.Select(run => run == 'P').ToArray());
    }

    public RiseSlide? Rise()
    {
        if (MockedDeck.SlideOf(told, "rise") is not { } slide) return null;

        var facts = MockedDeck.FactsOf(told, "rise")!.Value;
        var hardest = facts.GetProperty("hardest");
        return new RiseSlide(Number(facts, "charts"), Number(facts, "perfect"),
            new ScoreOnRise(Label(hardest.GetProperty("chart")), MixEnum.Rise, Number(hardest, "score")))
        {
            TopScores = Number(facts, "top"),
            HardestTopScores = facts.GetProperty("tops").EnumerateArray().Select(top => new TopScore(
                new ScoreOnRise(Label(top[0]), MixEnum.Rise, top[1].GetInt32()), top[2].GetInt32())).ToArray(),
            PlayedBothWays = facts.TryGetProperty("both", out var both)
                ? new BothWays(both.GetInt32(), Number(facts, "feet"), Number(facts, "hands"), Both(facts, "feetWon"),
                    Both(facts, "handsWon"))
                : null,
            PassedChartsAreToldElsewhere = MockedDeck.LinesOf(slide).All(line => MockedDeck.TextOf(line) != "{0} charts on Rise so far.")
        };
    }

    public OlderMixesSlide? OlderPumps()
    {
        if (MockedDeck.SlideOf(told, "every") is not { } slide) return null;

        return new OlderMixesSlide(MockedDeck.FactsOf(told, "every")!.Value.GetProperty("mixes").EnumerateArray()
            .Select(mix => new SongsOfAMix(Mixes[mix[0].GetString()!], mix[2].GetInt32())).ToArray())
        {
            IsOnRise = MockedDeck.LinesOf(slide).Any(line => MockedDeck.TextOf(line).StartsWith("Rise has")),
            TwoSongs = MockedDeck.LinesOf(slide).Where(line => MockedDeck.TextOf(line).StartsWith("One day")).Select(TwoSongsOf)
                .FirstOrDefault()
        };
    }

    public CoOpSlide? CoOps()
    {
        if (MockedDeck.SlideOf(told, "coop") is not { } slide) return null;

        var facts = MockedDeck.FactsOf(told, "coop")!.Value;
        var pointsAway = MockedDeck.LinesOf(slide).Where(line => MockedDeck.TextOf(line).Contains("points away"))
            .Select(line => (int?)Number(line.GetProperty("a")[0], "v")).FirstOrDefault();
        return new CoOpSlide(ByPlayers(facts, "by"))
        {
            Rung = facts.GetProperty("rung") is { ValueKind: JsonValueKind.Number } rung ? rung.GetInt32() + 1 : null,
            Rating = pointsAway is { } points ? CoOpLadder.Rungs[0].Rating - points - RoundedDown : Number(facts, "rating")
        };
    }

    public static Dictionary<int, int> ByPlayers(JsonElement facts, string name)
    {
        return facts.GetProperty(name).EnumerateObject()
            .ToDictionary(kind => int.Parse(kind.Name[1..]), kind => kind.Value.GetInt32());
    }

    private TwoSongsOfADay TwoSongsOf(JsonElement line)
    {
        var values = line.GetProperty("a");
        return new TwoSongsOfADay(new DateOnly(RecapEditions.Year2026.From.Year, Number(values[0], "v"), AnyDayOfTheMonth),
            SongOf(values[1], values[2]), SongOf(values[3], values[4]),
            line.TryGetProperty("then", out var then) ? Number(then[0].GetProperty("a")[0], "v") : TooFarApartToTell);
    }

    private SongOfAMix SongOf(JsonElement song, JsonElement year)
    {
        return new SongOfAMix(chartCalled(song.GetProperty("t").GetString()!),
            OlderMixes.CameOutIn.First(mix => mix.Value == Number(year, "v")).Key);
    }

    private FeetAndHands[] Both(JsonElement facts, string name)
    {
        return facts.GetProperty(name).EnumerateArray()
            .Select(both => new FeetAndHands(Label(both[0]), both[1].GetInt32(), both[2].GetInt32())).ToArray();
    }

    private Guid Label(JsonElement chart)
    {
        return chartCalled(chart.GetProperty("label").GetString()!);
    }

    private static int Number(JsonElement from, string name)
    {
        return from.GetProperty(name).GetInt32();
    }
}
