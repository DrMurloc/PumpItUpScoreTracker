using System.Text.Json;
using Microsoft.Extensions.Localization;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Components;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.CommunityMap;

public sealed record CommunityNumbers(string Json, IReadOnlyList<Chart> Charts, IReadOnlyList<string> Levels, IReadOnlyList<int> Scores)
{
    private const double SmallEnoughForCents = 10;

    public IReadOnlyList<Choice<string>> Stats { get; private init; } = [];

    public bool HasSessions { get; private init; }

    public GlowingCharts Glows { get; private init; } = GlowingCharts.None;

    public string? PlayedLately { get; private init; }

    public static CommunityNumbers Of(CommunityAnswers answers, IReadOnlyList<PlayerHere> players, int turn, DateTimeOffset now, GlowingCharts glows, IStringLocalizer<App> l)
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
        var countries = players.Where(player => player.Flag != null).Select(player => (Name: player.Card.Country, player.Flag)).Distinct().ToArray();
        var stats = StatsOf(answers, l).ToArray();

        return new CommunityNumbers(JsonSerializer.Serialize(new
        {
            Now = now.ToUnixTimeSeconds(),
            Today = answers.Today.DayNumber - DateOnly.FromDateTime(DateTime.UnixEpoch).DayNumber,
            Turn = turn,
            Stats = answers.Stats.Select(stat => stat.ToString()),
            Week = stats.ToDictionary(stat => stat.Value, stat => new[] { stat.Figure, stat.Words }),
            Lately = answers.Stats.Select(Lately),
            Days = answers.Group.Counted.Activity.Days.Select(day => answers.Stats.Select(stat => SumOn(stat, day[stat].Sum))),
            Countries = countries.Select(country => new[] { country.Name, country.Flag }),
            People = players.Select(player => new object?[]
            {
                player.User.Name.ToString(), player.User.ProfileImage.ToString(), player.User.Id, player.IsYou, Array.IndexOf(countries, (player.Card.Country, player.Flag))
            }),
            Sessions = sessions,
            Wins = wins.Select(win => new object?[]
            {
                PictureOf(win), WordsOf(win), ChartOf(win) is { } chart ? chartAt[chart.Id] : null, win.Score?.ToString("N0"), win.Score is { } score ? BandOf(score, answers.Mix) : null,
                win.Level(answers.Mix) == null ? null : win.PoolValue is { } pool ? Math.Floor(pool).ToString("N0") : "",
                answers.Stats.Where(win.Tells).Select(stat => stat.ToString())
            }),
            Charts = charts.Select(chart => new object[] { chart.CanonicalPath(), chart.Song.Name.ToString(), chart.Song.ImagePath.ToString(), SignOf(chart, glows) })
        }, JsonSerializerOptions.Web), charts.DistinctBy(chart => SignOf(chart, glows)).ToArray(), wins.Select(win => win.Level(answers.Mix)).OfType<string>().Distinct().ToArray(),
            wins.Select(win => win.Score).OfType<int>().DistinctBy(score => BandOf(score, answers.Mix)).ToArray()) { Glows = glows, Stats = stats, HasSessions = sessions.Length > 0, PlayedLately = Lately(ActivityStat.Played) };

        string? Lately(ActivityStat stat)
        {
            return StatWords.Phrase(stat, answers.Group.Counted.Activity.LastSevenDays[stat].Sum, l);
        }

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

        object SumOn(ActivityStat stat, double sum)
        {
            return stat == ActivityStat.Pumbility && sum > 0
                ? new object[] { Math.Round(sum, sum < SmallEnoughForCents ? 2 : 0), PumbilityFormat.Gain(sum) }
                : sum;
        }
    }

    public static string BandOf(int score, MixEnum mix)
    {
        return PhoenixScore.From(score).LetterGradeFor(mix).ToString();
    }

    private static IEnumerable<Choice<string>> StatsOf(CommunityAnswers answers, IStringLocalizer<App> l)
    {
        var (week, days) = (answers.Group.Counted.Activity.LastSevenDays, answers.Group.Counted.Activity.Days);
        var (played, today) = (week[ActivityStat.Played].Sum, week[ActivityStat.Played].Bright);
        yield return new Choice<string>(nameof(ActivityStat.Played), played == 0 ? l["Communities: played"]
            : today == 0 ? StatWords.Of(ActivityStat.Played, l).Alone(played)
            : StatWords.Alone(played == 1 ? l["Communities: {0} played, {1} today (one)", "{0}", today] : l["{0} played, {1} today", "{0}", today.ToString("N0")]))
        {
            Figure = played == 0 ? null : StatWords.Figure(ActivityStat.Played, played)
        };
        foreach (var stat in answers.Stats.Where(stat => stat != ActivityStat.Played && (week[stat].Sum > 0 || days.Any(day => day[stat].Sum > 0))))
            yield return week[stat].Sum > 0
                ? new Choice<string>(stat.ToString(), StatWords.Of(stat, l).Alone(week[stat].Sum)) { Figure = StatWords.Figure(stat, week[stat].Sum) }
                : new Choice<string>(stat.ToString(), StatWords.Of(stat, l).Bare);
    }

    public static string SignOf(Chart chart, GlowingCharts glows)
    {
        return $"{chart.Type}-{chart.Level}-{glows.Of(chart.Id)}";
    }
}
