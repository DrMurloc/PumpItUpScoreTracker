using System.Text.Json;
using System.Text.Json.Serialization;

namespace ScoreTracker.SharedKernel.ValueTypes;

[JsonConverter(typeof(RedactedStringConverter))]
public readonly struct RedactedString
{
    private readonly string _value;

    private RedactedString(string value)
    {
        _value = value;
    }

    public string Reveal()
    {
        return _value ?? string.Empty;
    }

    public override string ToString()
    {
        return "***";
    }

    public static RedactedString From(string value)
    {
        return new RedactedString(value ?? string.Empty);
    }

    public static implicit operator RedactedString(string value)
    {
        return From(value);
    }

    public static implicit operator string(RedactedString value)
    {
        return value.Reveal();
    }

    public sealed class RedactedStringConverter : JsonConverter<RedactedString>
    {
        public override RedactedString Read(ref Utf8JsonReader reader, Type typeToConvert,
            JsonSerializerOptions options)
        {
            return From(reader.GetString() ?? "");
        }

        public override void Write(Utf8JsonWriter writer, RedactedString value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.Reveal());
        }
    }
}
