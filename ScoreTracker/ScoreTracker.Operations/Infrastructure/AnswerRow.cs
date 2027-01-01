using System.Text.Json;

namespace ScoreTracker.Operations.Infrastructure;

internal readonly record struct AnswerRow(IReadOnlyDictionary<string, int> Columns, JsonElement Values)
{
    public static IEnumerable<AnswerRow> ReadAll(JsonElement answer)
    {
        if (answer.TryGetProperty("error", out _)) throw new JsonException();
        var table = answer.GetProperty("tables")[0];
        var columns = table.GetProperty("columns").EnumerateArray().Select((column, at) => (Name: column.GetProperty("name").GetString()!, At: at)).ToDictionary(column => column.Name, column => column.At);
        return table.GetProperty("rows").EnumerateArray().Select(row => new AnswerRow(columns, row));
    }

    public string Text(string column) => this[column].GetString() ?? "";

    public int Count(string column) => this[column].GetInt32();

    public double Number(string column) => this[column].GetDouble();

    public TimeSpan Milliseconds(string column) => TimeSpan.FromMilliseconds(Number(column));

    public DateTimeOffset Time => this["timestamp"].GetDateTimeOffset();

    private JsonElement this[string column] => Values[Columns[column]];
}
