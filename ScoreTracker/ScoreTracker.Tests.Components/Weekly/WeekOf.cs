using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.WeeklyChallenge.Contracts;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components.Weekly;

internal static class WeekOf
{
    public static readonly DateTimeOffset End = new(2026, 11, 30, 5, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset Friday = new(2026, 11, 27, 12, 0, 0, TimeSpan.Zero);

    public static User Player(string name, bool isPublic = true, string? country = null) =>
        new(Guid.NewGuid(), name, isPublic, $"{name} #1234", new Uri($"https://piu.test/{name}.png"), country);

    public static Chart Chart(ChartType type, int level, string song = "Conflict", MixEnum mix = MixEnum.Phoenix2) => new(Guid.NewGuid(), mix,
        new Song(song, SongType.Arcade, new Uri("https://piu.test/art.png"), TimeSpan.FromMinutes(2), "Artist", Bpm.From(160, 160)), type, level, mix, null, 900);

    public static WeekRow Row(int place, User? player, int score, PhoenixPlate? plate = PhoenixPlate.SuperbGame, bool isBroken = false, DateTimeOffset? at = null, bool isImported = true) =>
        new(place, player?.Id ?? Guid.NewGuid(), player, score, plate, isBroken, at, isImported);

    public static TodaysStep Daily(WeekBoard board, bool isLimbo = false, params PastStep[] last) => new(board, isLimbo, Friday.AddHours(2.5), last);

    public static WeekView Boards(params WeekBoard[] boards) => new(boards, End, boards.FirstOrDefault()?.Chart.Id);
}
