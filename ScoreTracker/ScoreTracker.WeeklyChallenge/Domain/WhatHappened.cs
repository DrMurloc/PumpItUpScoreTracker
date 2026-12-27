using ScoreTracker.Domain.Services;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.WeeklyChallenge.Domain;

internal sealed class WhatHappened(Guid? reader, Func<Guid, bool>? knows, DateTimeOffset now)
{
    private static readonly TimeSpan OneImport = TimeSpan.FromMinutes(15);

    private readonly DateOnly _yesterday = PlayDay.Of(now).AddDays(-1);

    public WeekView In(WeekView week)
    {
        return week with
        {
            Boards = week.Boards.Select(On).ToArray(), Daily = week.Daily is { } today ? today with { Board = On(today.Board) } : null,
            SinceYesterday = SinceYesterday(week.Boards.SelectMany(board => board.Rows).Where(row => knows == null || knows(row.UserId))),
            Groups = week.Groups.Select(group => group with
            {
                Boards = group.Boards.Select(On).ToArray(), Daily = group.Daily is { } theirs ? On(theirs) : null, SinceYesterday = SinceYesterday(group.Boards.SelectMany(board => board.Rows))
            }).ToArray(),
            Latest = LatestOn(week.Boards)
        };
    }

    public static WeekView HowItEnded(WeekView week, Guid? reader)
    {
        return week with
        {
            Boards = week.Boards.Select(board => board with { Story = Ahead(board.Rows, FirstOn(board.Rows, reader), reader) }).ToArray(),
            Groups = week.Groups.Select(group => group with { Boards = group.Boards.Zip(week.Boards, AmongEverybody).ToArray() }).ToArray()
        };

        WeekBoard AmongEverybody(WeekBoard theirs, WeekBoard everybodys)
        {
            return theirs.Rows.Count == 0 ? theirs : theirs with { Story = CameIn(everybodys.Rows.First(row => row.UserId == FirstOn(theirs.Rows, reader).UserId)) };
        }
    }

    private WeekBoard On(WeekBoard board)
    {
        return board with { Story = StoryOf(board.Rows), SinceYesterday = board.Rows.Count(IsSinceYesterday) };
    }

    private int SinceYesterday(IEnumerable<WeekRow> rows)
    {
        return rows.Count(row => row.UserId != reader && IsSinceYesterday(row));
    }

    private bool IsSinceYesterday(WeekRow row)
    {
        return row.ScoreSetAt is { } at && PlayDay.Of(at) >= _yesterday;
    }

    private BoardStory? StoryOf(IReadOnlyList<WeekRow> rows)
    {
        if (rows.Count == 0) return null;
        var yours = rows.FirstOrDefault(row => row.UserId == reader);
        var others = rows.Where(row => row != yours && row.ScoreSetAt != null).ToArray();
        var newest = others.Where(row => knows?.Invoke(row.UserId) == true && IsSinceYesterday(row)).MaxBy(row => row.ScoreSetAt) ?? others.MaxBy(row => row.ScoreSetAt);
        var about = yours?.ScoreSetAt != null && !(newest?.ScoreSetAt >= yours.ScoreSetAt) ? yours : newest ?? FirstOn(rows, reader);
        if (yours != null && about != yours)
        {
            if (HasPassed(about, yours)) return Tell(BoardStoryKind.PassedYou, about);
            if (about.Place == rows.FirstOrDefault(row => row.Place > yours.Place)?.Place) return Tell(BoardStoryKind.IsBehindYou, about, Between(about, yours));
        }

        return about.Place == 1 ? Ahead(rows, about, reader) : CameIn(about);
    }

    private static BoardStory Ahead(IReadOnlyList<WeekRow> rows, WeekRow first, Guid? reader)
    {
        var beside = rows.Where(row => row.Place == 1 && row != first).ToArray();
        if (beside.FirstOrDefault(row => row.UserId == reader) is { } you) return Tell(BoardStoryKind.SharesFirstPlace, you) with { With = first.Player, At = first.ScoreSetAt };
        if (beside.Length > 0) return Tell(BoardStoryKind.SharesFirstPlace, first) with { With = beside[0].Player };
        return rows.FirstOrDefault(row => row.Place > 1) is { } next ? Tell(BoardStoryKind.LeadsBy, first, Between(first, next)) : Tell(BoardStoryKind.IsTheOnlyOne, first);
    }

    private static WeekRow FirstOn(IReadOnlyList<WeekRow> rows, Guid? reader)
    {
        return rows.FirstOrDefault(row => row.Place == 1 && row.UserId == reader) ?? rows[0];
    }

    private static BoardStory CameIn(WeekRow row)
    {
        return Tell(BoardStoryKind.CameIn, row, row.Place);
    }

    private static BoardStory Tell(BoardStoryKind kind, WeekRow about, int number = 0)
    {
        return new BoardStory(kind, about.UserId, about.Player, number) { At = about.ScoreSetAt };
    }

    private static int Between(WeekRow one, WeekRow other)
    {
        return Math.Abs(one.Score - other.Score);
    }

    private static bool HasPassed(WeekRow they, WeekRow you)
    {
        return you.ScoreSetAt < they.ScoreSetAt && they.Score > you.Score && (they.ScoreBefore == null || they.ScoreBefore < you.Score);
    }

    private IReadOnlyList<DayOfNews> LatestOn(IReadOnlyList<WeekBoard> boards)
    {
        var entries = boards.SelectMany(board => board.Rows.Where(row => row.ScoreSetAt != null).Select(row => new NewsOnABoard(board.Chart, row, board.Rows.Count, KindOf(row, board.Rows))))
            .OrderByDescending(entry => entry.Row.ScoreSetAt).ToLookup(entry => knows == null || entry.Row.UserId == reader || knows(entry.Row.UserId));
        var news = AsImports(entries[true]).ToLookup(each => PlayDay.Of(each.At));
        var strangers = entries[false].CountBy(entry => PlayDay.Of(entry.Row.ScoreSetAt!.Value)).ToDictionary();
        return news.Select(day => day.Key).Union(strangers.Keys).OrderDescending()
            .Select(day => new DayOfNews(day, day >= _yesterday, news[day].ToArray(), strangers.GetValueOrDefault(day))).ToArray();
    }

    private static IEnumerable<PlayerNews> AsImports(IEnumerable<NewsOnABoard> newestFirst)
    {
        var imports = new List<(DateTimeOffset At, List<NewsOnABoard> Boards)>();
        var last = new Dictionary<Guid, (DateTimeOffset At, List<NewsOnABoard> Boards)>();
        foreach (var entry in newestFirst)
        {
            var (player, at) = (entry.Row.UserId, entry.Row.ScoreSetAt!.Value);
            if (!last.TryGetValue(player, out var import) || import.At - at > OneImport) imports.Add(last[player] = import = (at, []));
            import.Boards.Add(entry);
        }

        return imports.Select(import => new PlayerNews(import.Boards[0].Row.UserId, import.Boards[0].Row.Player, import.At, import.Boards));
    }

    private NewsKind? KindOf(WeekRow row, IReadOnlyList<WeekRow> board)
    {
        if (board.FirstOrDefault(each => each.UserId == reader) is { } yours && HasPassed(row, yours)) return NewsKind.PassedYou;
        var others = board.Where(each => each != row).ToArray();
        if (others.Any(other => HadAtMost(other) >= row.Score)) return null;
        if (row.ScoreBefore == null) return others.All(other => HadAtMost(other) == null) ? NewsKind.FirstOnIt : NewsKind.TookFirstPlace;
        return others.Any(other => other.ScoreSetAt <= row.ScoreSetAt && other.Score > row.ScoreBefore) ? NewsKind.TookFirstPlace : null;

        int? HadAtMost(WeekRow other) => other.ScoreSetAt > row.ScoreSetAt ? other.ScoreBefore : (int)other.Score;
    }
}
