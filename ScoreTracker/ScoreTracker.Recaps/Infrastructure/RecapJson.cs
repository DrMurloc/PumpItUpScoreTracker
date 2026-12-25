using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Infrastructure;

internal static class RecapJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { SayWhichRecordItIs } }
    };

    public static string Write<T>(T value)
    {
        return JsonSerializer.Serialize(value, Options);
    }

    public static T? Read<T>(string json)
    {
        return JsonSerializer.Deserialize<T>(json, Options);
    }

    public static T? ReadWhereItStillCan<T>(string json) where T : class
    {
        try
        {
            return Read<T>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void SayWhichRecordItIs(JsonTypeInfo written)
    {
        var contracts = typeof(RecapDeck).Assembly;
        if (!written.Type.IsAbstract || written.Type.Assembly != contracts) return;

        written.PolymorphismOptions = new JsonPolymorphismOptions { TypeDiscriminatorPropertyName = "is" };
        foreach (var record in contracts.GetTypes().Where(t => !t.IsAbstract && t.IsSubclassOf(written.Type)))
            written.PolymorphismOptions.DerivedTypes.Add(new JsonDerivedType(record, record.Name));
    }
}
