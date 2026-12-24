using System.Text.Json;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Tests.E2E.Storybook.Search;

public static class PhoenixTwoSongs
{
    private static readonly string[][] Rows =
        JsonSerializer.Deserialize<string[][]>(File.ReadAllText(PathTo("songs.json")))!;

    public static IReadOnlyDictionary<Name, Name> KoreanNames { get; } = Rows.Where(row => row[1].Length > 0)
        .ToDictionary(row => Name.From(row[0]), row => Name.From(row[1]));

    public static IReadOnlyList<Chart> ChartsOn(MixEnum mix)
    {
        return Rows.SelectMany(row =>
        {
            var picture = string.Concat(row[0].Where(char.IsLetterOrDigit));
            var song = new Song(row[0], SongType.Arcade, new Uri($"https://piuimages.arroweclip.se/songs/{picture}.png"),
                TimeSpan.FromMinutes(2), row[2].Length > 0 ? row[2] : "Unknown", null);
            return row[3].Split(' ').Select(code => new Chart(Guid.NewGuid(), mix, song,
                ChartTypeHelperMethods.ParseChartTypeShortHand(code[..1]), int.Parse(code[1..]), mix, null, null));
        }).ToArray();
    }

    public static string PathTo(string file)
    {
        return Path.Combine(AppContext.BaseDirectory, "Storybook", "Search", file);
    }
}
