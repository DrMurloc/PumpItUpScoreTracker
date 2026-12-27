using System.Text.Json;
using Microsoft.Extensions.Localization;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Components;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Components.CommunityMap;

public sealed record CommunityNumbers(string Json, IReadOnlyList<Chart> Charts, IReadOnlyList<string> Levels, IReadOnlyList<int> Scores)
{
    public static CommunityNumbers Of(CommunityAnswers answers, IReadOnlyList<PlayerHere> players, int turn, DateTimeOffset now, IStringLocalizer<App> l)
    {
        var at = players.Select((player, i) => (player.User.Id, i)).ToDictionary(player => player.Id, player => player.i);
        var wins = new List<SignificantWin>();
        var known = new Dictionary<SignificantWin, int>();
        var sessions = players.SelectMany(player => player.Sessions).OrderByDescending(session => session.At).Select(session => new object?[]
        {
            at[session.Player.UserId], session.At.ToUnixTimeSeconds(), session.IsFirst ? null : session.Upscores,
            answers.Stats.Select(stat => MapNumbers.Sum(stat, session[stat])), session.Wins.Select(IndexOf).ToArray()
        }).ToArray();
        var charts = wins.Select(ChartOf).OfType<Chart>().DistinctBy(chart => chart.Id).ToArray();
        var chartAt = charts.Select((chart, i) => (chart.Id, i)).ToDictionary(chart => chart.Id, chart => chart.i);

        return new CommunityNumbers(JsonSerializer.Serialize(new
        {
            Now = now.ToUnixTimeSeconds(),
            Today = answers.Today.DayNumber - DateOnly.FromDateTime(DateTime.UnixEpoch).DayNumber,
            Turn = turn,
            Stats = answers.Stats.Select(stat => stat.ToString()),
            People = players.Select(player => new object?[] { player.User.Name.ToString(), player.User.ProfileImage.ToString(), player.User.Id, player.IsYou }),
            Sessions = sessions,
            Wins = wins.Select(win => new object?[]
            {
                PictureOf(win), WordsOf(win), ChartOf(win) is { } chart ? chartAt[chart.Id] : null, win.Score?.ToString("N0"), win.Score is { } score ? BandOf(score, answers.Mix) : null,
                win.Level(answers.Mix) == null ? null : win.PoolValue is { } pool ? Math.Floor(pool).ToString("N0") : "",
                answers.Stats.Where(win.Tells).Select(stat => stat.ToString())
            }),
            Charts = charts.Select(chart => new object[] { chart.Id, chart.Song.Name.ToString(), chart.Song.ImagePath.ToString(), SignOf(chart) })
        }, JsonSerializerOptions.Web), charts.DistinctBy(SignOf).ToArray(), wins.Select(win => win.Level(answers.Mix)).OfType<string>().Distinct().ToArray(),
            wins.Select(win => win.Score).OfType<int>().DistinctBy(score => BandOf(score, answers.Mix)).ToArray());

        int IndexOf(SignificantWin win)
        {
            if (known.TryGetValue(win, out var index)) return index;
            wins.Add(win);
            return known[win] = wins.Count - 1;
        }

        Chart? ChartOf(SignificantWin win)
        {
            return win.ChartId is { } id ? answers.Charts.GetValueOrDefault(id) : null;
        }

        string PictureOf(SignificantWin win)
        {
            return win.Level(answers.Mix) ?? win.Picture().ToString();
        }

        string WordsOf(SignificantWin win)
        {
            return win.Level(answers.Mix) ?? (win.InWords(l) is { Length: > 0 } words ? $"{char.ToUpper(words[0])}{words[1..]}" : "");
        }

    }

    public static string BandOf(int score, MixEnum mix)
    {
        return PhoenixScore.From(score).LetterGradeFor(mix).ToString();
    }

    public static string SignOf(Chart chart)
    {
        return $"{chart.Type}-{chart.Level}";
    }
}
