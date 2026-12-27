using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Pages.Dev;

public sealed partial class MockedProofs(Func<string, Guid> chartCalled)
{
    private static readonly IReadOnlyList<Type> Records = typeof(Proof).Assembly.GetTypes()
        .Where(type => type.IsSubclassOf(typeof(Proof)) && !type.IsAbstract).OrderByDescending(type => type.Name.Length).ToArray();

    private static readonly IReadOnlyDictionary<string, Type> CalledSomethingElse = new Dictionary<string, Type>
    {
        ["A Wild {0} Appeared"] = typeof(BadgeProof.AWildNameAppeared),
        ["{0} in the world"] = typeof(PlainProof.PlaceInTheWorld),
        ["A Perfect Game"] = typeof(PlainProof.PerfectGame),
        ["Top score here"] = typeof(PlainProof.TopScoresOnRise),
        ["Recap: On the board"] = typeof(PlainProof.ChartsPassed),
        ["On record"] = typeof(PlainProof.ChartsPassedOnPhoenix)
    };

    public Proof Read(string name, JsonElement line, double? mostPeople = null)
    {
        var record = RecordCalled(name);
        var isFirstByName = record == typeof(AchievementProof.TechnicallyNumberOneInTheWorld);
        var values = new Queue<JsonElement>(ValuesOf(line, "name").Concat(line.GetProperty("a").EnumerateArray())
            .Where(value => value.GetProperty("as").GetString() is var kind && kind != "person" && !(kind == "place" && isFirstByName)));
        var constructor = record.GetConstructors().Single(c => c.GetParameters().FirstOrDefault()?.ParameterType.IsSubclassOf(typeof(Proof)) != true);
        var level = 0;
        return (Proof)constructor.Invoke(constructor.GetParameters().Select(parameter => parameter switch
        {
            { Name: "MostPeople" } => mostPeople ?? MostPeopleIn(line),
            { Name: "OnlyDated" } => line.GetProperty("k").GetString()!.Contains("dated"),
            { Name: "Days", ParameterType.IsGenericType: true } => SetDaysIn(values),
            _ when parameter.ParameterType == typeof(ChartType) => TypeAndLevel(values.Peek(), out level),
            { Name: "Level" or "Lowest" or "Highest" } => LevelIn(values.Dequeue(), out level),
            _ => values.Count == 0 ? null : Value(values.Dequeue(), parameter)
        }).ToArray());
    }

    public static (ChartType Type, int Level) LevelCalled(string level)
    {
        return (level[0] == 'S' ? ChartType.Single : ChartType.Double, int.Parse(level[1..]));
    }

    private static Type RecordCalled(string name)
    {
        if (CalledSomethingElse.TryGetValue(name, out var record)) return record;

        var bare = NoLetterOrNumber().Replace(name, string.Empty);
        return Records.First(type => bare.StartsWith(type.Name, StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<JsonElement> ValuesOf(JsonElement line, string part)
    {
        return line.TryGetProperty(part, out var said) && said.TryGetProperty("a", out var values)
            ? values.EnumerateArray()
            : [];
    }

    private static double MostPeopleIn(JsonElement line)
    {
        return line.TryGetProperty("then", out var then)
            ? then.EnumerateArray().SelectMany(said => said.GetProperty("a").EnumerateArray())
                .Select(value => value.GetProperty("v").GetDouble() / 100).FirstOrDefault()
            : 0;
    }

    private static List<SetDay> SetDaysIn(Queue<JsonElement> values)
    {
        var days = new List<SetDay>();
        while (values.Count > 0)
            days.Add(new SetDay(values.Dequeue().GetProperty("v").GetInt32(), values.Dequeue().GetProperty("v").GetInt32(),
                Enum.Parse<DayOfWeek>(values.Dequeue().GetProperty("t").GetString()!.TrimEnd('s'))));
        return days;
    }

    private static object TypeAndLevel(JsonElement value, out int level)
    {
        (var type, level) = LevelCalled(value.GetProperty("t").GetString()!);
        return type;
    }

    private static object LevelIn(JsonElement value, out int level)
    {
        level = LevelCalled(value.GetProperty("t").GetString()!).Level;
        return level;
    }

    private object Value(JsonElement value, ParameterInfo parameter)
    {
        var wanted = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
        if (wanted == typeof(Guid)) return chartCalled(value.GetProperty("t").GetString()!);

        if (wanted == typeof(PhoenixLetterGrade))
            return Enum.GetValues<PhoenixLetterGrade>().Single(grade => grade.GetName() == value.GetProperty("t").GetString());

        if (wanted == typeof(string)) return value.GetProperty("t").GetString()!;

        if (wanted == typeof(int)) return value.GetProperty("v").GetInt32();

        return value.GetProperty("v").GetDouble() / (value.GetProperty("as").GetString() == "percent" ? 100 : 1);
    }

    [GeneratedRegex("[^A-Za-z0-9]", RegexOptions.None, 10_000)]
    private static partial Regex NoLetterOrNumber();
}
