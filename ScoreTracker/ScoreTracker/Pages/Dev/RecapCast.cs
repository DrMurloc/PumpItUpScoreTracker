using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Recaps;

namespace ScoreTracker.Web.Pages.Dev;

public sealed partial class RecapCast(string folder)
{
    public const string Self = "self";
    private const string Player = "0";

    private readonly Dictionary<Guid, Chart> _charts = new();
    private readonly Lazy<IReadOnlyDictionary<string, string>> _jackets = new(() => JacketsIn(folder));

    public OpenedRecap? Open(string who, string viewer)
    {
        return Seen(who, viewer) is { } seen
            ? new OpenedRecap(RecapEditions.Year2026, seen, seen.Deck!, _charts.Values)
            : null;
    }

    public SeenRecap? Seen(string who, string viewer)
    {
        using var cast = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "cast.json")));
        return cast.RootElement.TryGetProperty(who, out var told)
            ? new SeenRecap(IdOf(Player), viewer == Self, PeopleSeenBy(viewer, told),
                new RecapDeck(Array.Empty<PlainFacts>()) { Cover = CoverOf(told), Goodbye = GoodbyeOf(told) })
            : null;
    }

    private static CoverSlide? CoverOf(JsonElement told)
    {
        if (SlideOf(told, "cover") == null) return null;

        var mixes = told.GetProperty("facts").GetProperty("games").EnumerateArray().Select(game => MixCalled(game.GetString()))
            .ToArray();
        return new CoverSlide(mixes, told.GetProperty("meta").GetProperty("year").GetString() == "The Crossover"
                                     || mixes.All(mix => mix is MixEnum.Rise or MixEnum.RiseArcade));
    }

    private GoodbyeSlide? GoodbyeOf(JsonElement told)
    {
        if (SlideOf(told, "bye") is not { } slide) return null;

        var facts = told.GetProperty("facts").GetProperty("bye");
        var song = facts.GetProperty("song");
        return new GoodbyeSlide(facts.GetProperty("passes").GetInt32(), song.ValueKind == JsonValueKind.Null
            ? null
            : new LastSong(DateOnly.Parse(slide.GetProperty("say").GetProperty("lines")[0].GetProperty("a")[0]
                .GetProperty("v").GetString()!, CultureInfo.InvariantCulture), ChartOf(song)));
    }

    private static JsonElement? SlideOf(JsonElement told, string id)
    {
        return told.GetProperty("slides").EnumerateArray().Select(slide => (JsonElement?)slide)
            .FirstOrDefault(slide => slide!.Value.GetProperty("id").GetString() == id);
    }

    private static Dictionary<Guid, RecapPerson> PeopleSeenBy(string viewer, JsonElement told)
    {
        return told.GetProperty("people").EnumerateObject()
            .Where(person => person.Name == Player || viewer == Self
                             || person.Value.GetProperty("seen").GetProperty(viewer).GetBoolean())
            .Select(person => new RecapPerson(IdOf(person.Name),
                (person.Name == Player ? told : person.Value).GetProperty("name").GetString()!,
                person.Value.GetProperty("face").GetString() is { Length: > 0 } face ? InTheKit($"faces/{face}.webp") : null))
            .ToDictionary(person => person.Id);
    }

    private Guid ChartOf(JsonElement chart)
    {
        var id = new Guid(_charts.Count + 1, 0, 0, new byte[8]);
        var name = chart.GetProperty("name").GetString()!;
        var jacket = _jackets.Value.GetValueOrDefault(Bare(name));
        _charts[id] = new Chart(id, MixEnum.Phoenix2,
            new Song(name, SongType.Arcade, jacket == null ? new Uri(string.Empty, UriKind.Relative) : InTheKit($"jackets/{jacket}.jpg"),
                TimeSpan.Zero, name, null), Enum.Parse<ChartType>(chart.GetProperty("type").GetString()!),
            DifficultyLevel.From(chart.GetProperty("level").GetInt32()), MixEnum.Phoenix2, null, null);
        return id;
    }

    private static Guid IdOf(string person)
    {
        return new Guid(int.Parse(person), 0, 0, new byte[8]);
    }

    private static MixEnum MixCalled(string? name)
    {
        return Enum.GetValues<MixEnum>().Single(mix => mix.GetName() == name);
    }

    private static Uri InTheKit(string file)
    {
        return new Uri($"/Dev/Recap/kit?handler=Picture&file={file}", UriKind.Relative);
    }

    private static IReadOnlyDictionary<string, string> JacketsIn(string folder)
    {
        using var jackets = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "jackets.json")));
        var byName = new Dictionary<string, string>();
        foreach (var jacket in jackets.RootElement.EnumerateObject())
            byName.TryAdd(Bare(jacket.Name), jacket.Value.GetString()!);
        return byName;
    }

    private static string Bare(string song)
    {
        var name = KindOfCut().Replace(Guests().Replace(song, string.Empty).ToLowerInvariant(), "$1");
        return string.Concat(name.Where(letter => letter is (>= 'a' and <= 'z') or (>= '0' and <= '9') or >= '\u3040'));
    }

    [GeneratedRegex(@" \(?(?:feat|ft)\.? .*?(?=\)| - |$)\)?", RegexOptions.IgnoreCase, 1_000)]
    private static partial Regex Guests();

    [GeneratedRegex(" - (short cut|full song|remix) -", RegexOptions.None, 1_000)]
    private static partial Regex KindOfCut();
}
