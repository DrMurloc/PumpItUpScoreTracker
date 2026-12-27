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

    public static WeekView InGroups(WeekView week, User reader, params (WeekCrowd Crowd, string? Community, User[] Players)[] groups)
    {
        bool Holds(WeekCrowd crowd, Guid player) => groups.Any(group => group.Crowd == crowd && group.Players.Any(each => each.Id == player));

        WeekBoard Among(WeekBoard board, User[] players)
        {
            var rows = board.Rows.Where(row => row.UserId == reader.Id || players.Any(player => player.Id == row.UserId)).ToArray();
            var placed = rows.Select(row => row with { Place = 1 + rows.Count(each => each.Place < row.Place) }).ToArray();
            return board with { Rows = placed, Yours = placed.FirstOrDefault(row => row.UserId == reader.Id) is { } yours ? new WeekStanding(yours.Place) : null };
        }

        var everybody = groups.SelectMany(group => group.Players).Distinct().ToArray();
        return week with
        {
            Groups = groups.Append((WeekCrowd.Known, null, everybody)).Select(group => new WeekGroup(group.Item1, group.Item2, week.Boards.Select(board => Among(board, group.Item3)).ToArray(),
                week.Daily == null ? null : Among(week.Daily.Board, group.Item3), week.Boards.FirstOrDefault(board => board.Rows.Any(row => group.Item3.Any(player => player.Id == row.UserId)))?.Chart.Id)).ToArray(),
            Known = everybody.ToDictionary(player => player.Id, player => new WeekAcquaintance(Holds(WeekCrowd.Rivals, player.Id), Holds(WeekCrowd.Community, player.Id), Holds(WeekCrowd.Country, player.Id)))
        };
    }

    public static WeekView Boards(params WeekBoard[] boards) => new(boards, End, boards.FirstOrDefault()?.Chart.Id);
}
