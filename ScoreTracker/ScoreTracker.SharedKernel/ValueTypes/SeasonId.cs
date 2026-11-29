using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using ScoreTracker.Domain.Exceptions;

namespace ScoreTracker.SharedKernel.ValueTypes;

[JsonConverter(typeof(SeasonIdConverter))]
public readonly record struct SeasonId : IComparable<SeasonId>, IFormattable
{
    private const int FirstYear = 2026;
    private const int LastYear = 3276;

    public static readonly SeasonId AllTime = new(0);

    private readonly short _value;

    private SeasonId(short value)
    {
        _value = value;
    }

    public short Value => _value;

    public bool IsAllTime => _value == 0;

    public int Year => IsAllTime
        ? throw new InvalidSeasonIdException("all-time has no year")
        : _value / 10;

    public int Quarter => IsAllTime
        ? throw new InvalidSeasonIdException("all-time has no quarter")
        : _value % 10;

    public static SeasonId From(int year, int quarter)
    {
        if (year < FirstYear || year > LastYear)
            throw new InvalidSeasonIdException($"year {year} is outside {FirstYear}–{LastYear}");
        if (quarter is < 1 or > 4)
            throw new InvalidSeasonIdException($"quarter {quarter} is not 1–4");

        return new SeasonId((short)(year * 10 + quarter));
    }

    public static SeasonId From(short value)
    {
        if (value == 0) return AllTime;
        if (value < 0) throw new InvalidSeasonIdException($"{value} is negative");

        return From(value / 10, value % 10);
    }

    public static bool TryFrom(short value, out SeasonId season)
    {
        try
        {
            season = From(value);
            return true;
        }
        catch (InvalidSeasonIdException)
        {
            season = AllTime;
            return false;
        }
    }

    public static implicit operator short(SeasonId season)
    {
        return season._value;
    }

    public int CompareTo(SeasonId other)
    {
        return _value.CompareTo(other._value);
    }

    public override string ToString()
    {
        return _value.ToString(CultureInfo.InvariantCulture);
    }

    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        return ToString();
    }

    public sealed class SeasonIdConverter : JsonConverter<SeasonId>
    {
        public override SeasonId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return From(reader.GetInt16());
        }

        public override void Write(Utf8JsonWriter writer, SeasonId value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue(value._value);
        }
    }
}
