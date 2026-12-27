using System.Globalization;
using System.Text.Json;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Pages.Dev;

public sealed class MockedNumbers(JsonElement told, Func<string, Guid> chartCalled)
{
    private const int Half = 50;

    public NumbersSlide? Read(bool isTheCrossover)
    {
        if (MockedDeck.SlideOf(told, "numbers") == null || MockedDeck.FactsOf(told, "stats") is not { } stats) return null;

        var mixes = MixesIn(stats);
        var isRise = mixes.All(mix => mix.Mix == MixEnum.Rise);
        var types = CountsIn(stats, "types");
        return new NumbersSlide(mixes, isTheCrossover || mixes.All(mix => MixProfiles.For(mix.Mix).Platform == Platform.Keyboard))
        {
            PercentOfPlayersWithFewerSteps = Number(stats.GetProperty("moreThan"), "steps") is >= Half and var percent ? percent : null,
            Judged = JudgedIn(stats),
            LongestCombo = LongestComboIn(stats),
            Passes = Number(stats, "passes"),
            Grades = CountsIn(stats, "grades").ToDictionary(grade => PhoenixLetterGradeHelperMethods.TryParse(grade.Key)!.Value, grade => grade.Value),
            PlatesOf = isRise ? MixEnum.Rise : MixEnum.Phoenix2,
            Plates = CountsIn(stats, "plates").ToDictionary(plate => MockedDeck.Named<PhoenixPlate>(plate.Key), plate => plate.Value),
            Time = TimeIn(stats, DaysOfTheirYear()),
            Levels = stats.GetProperty("levels").EnumerateObject().ToDictionary(type => MockedDeck.Named<ChartType>(type.Name),
                type => (IReadOnlyDictionary<int, int>)type.Value.EnumerateObject()
                    .ToDictionary(level => int.Parse(level.Name, CultureInfo.InvariantCulture), level => level.Value.GetInt32())),
            CoOps = types.GetValueOrDefault("CoOp"),
            Songs = Number(stats, "songs"), Charts = Number(stats, "charts"), Artists = Number(stats, "artists"), StepArtists = Number(stats, "stepArtists"),
            PerfectGames = Number(stats, "perfectGames"), WithoutABadOrAMiss = Number(stats, "withoutBadOrMiss"), Points = stats.GetProperty("points").GetInt64()
        };
    }

    private static MixInNumbers[] MixesIn(JsonElement stats)
    {
        var mixes = stats.GetProperty("mixes").EnumerateArray().Select(mix => new MixInNumbers(MockedDeck.Named<MixEnum>(mix.GetProperty("mix").GetString()!),
            Number(mix, "plays"), Number(mix, "steps"), Number(mix, "minutes"))).ToArray();
        mixes[0] = mixes[0] with { Minutes = Number(stats, "minutes") - mixes.Skip(1).Sum(mix => mix.Minutes) };
        return mixes;
    }

    private static JudgedPlays? JudgedIn(JsonElement stats)
    {
        return Known(stats, "judged") is { } judged
            ? new JudgedPlays(Number(judged, "plays"), Number(judged, "perfect"), Number(judged, "great"), Number(judged, "good"), Number(judged, "bad"),
                Number(judged, "miss"))
            : null;
    }

    private LongestCombo? LongestComboIn(JsonElement stats)
    {
        if (Known(stats, "combo") is not { } combo) return null;

        var (type, level) = (MockedDeck.Named<ChartType>(combo.GetProperty("type").GetString()!), Number(combo, "level"));
        return new LongestCombo(Number(combo, "combo"), MixEnum.Phoenix2,
            chartCalled($"{combo.GetProperty("song").GetString()} {(type == ChartType.CoOp ? "Co-op x" : type.GetShortHand())}{level}"));
    }

    private int DaysOfTheirYear()
    {
        return MockedDeck.FactsOf(told, "year") is { } year && Known(year, "days") is { } days ? days.GetArrayLength() : 0;
    }

    private static TimeInNumbers? TimeIn(JsonElement stats, int daysOfTheirYear)
    {
        if (Known(stats, "dated") is not { } dated) return null;

        var (days, sessions, longest, biggest) = (Number(dated, "days"), Number(dated, "sessions"), dated.GetProperty("longest"), dated.GetProperty("biggestDay"));
        var months = stats.GetProperty("months").EnumerateArray().Select(month => new MonthInNumbers(Number(month, "month"), Number(month, "plays"))).ToArray();
        return new TimeInNumbers(Number(dated, "plays"), sessions)
        {
            Days = days >= daysOfTheirYear ? days : null,
            MinutesAtTheArcade = Known(dated, "arcadeMinutes")?.GetInt32(),
            LongestSession = sessions > 1 ? new SessionInNumbers(Number(longest, "minutes"), Number(longest, "plays"), Number(longest, "steps")) : null,
            DayWithTheMostSteps = days > 1
                ? new DayInNumbers(DateOnly.Parse(biggest.GetProperty("day").GetString()!, CultureInfo.InvariantCulture), Number(biggest, "steps"))
                : null,
            Months = months.Length > 1 ? months : []
        };
    }

    private static Dictionary<string, int> CountsIn(JsonElement stats, string name)
    {
        return Known(stats, name)?.EnumerateObject().ToDictionary(count => count.Name, count => count.Value.GetInt32()) ?? [];
    }

    private static JsonElement? Known(JsonElement from, string name)
    {
        return from.TryGetProperty(name, out var found) && found.ValueKind != JsonValueKind.Null ? found : null;
    }

    private static int Number(JsonElement from, string name)
    {
        return from.GetProperty(name).GetInt32();
    }
}
