using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Boards;
using ScoreTracker.Web.Components.Recaps.Words;
using ScoreTracker.Web.Components.Recaps.Year2026.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Groups;

public sealed class BoardsOfTheYear(OpenedRecap recap, IStringLocalizer<App> L)
{
    public const string OfFlags = "flags";
    public const string OfCommunities = "crew";
    private const int FirstRows = 5;
    private const double ShortestBar = .03;

    private readonly int _coOps = recap.Shared.CoOpsByPlayers.Values.Sum();

    public IReadOnlyList<KindOfGroup> Kinds()
    {
        var kinds = new List<KindOfGroup>();
        if (recap.Deck.Flag is { } flag && recap.Shared.Flags is var flags && flags.IsRanked(flag.Country))
            kinds.Add(new KindOfGroup(OfFlags, "flags", L["Flags"], flags.EveryGroupIsTopThreeAtSomething
                    ? new Sentence(L["Every flag with five players or more is top three at something."])
                    : null, RankedAmong.Flags,
                Boards(flags, flag.Country, (country, row) => row with { Name = RecapWords.Typeset(country), Flag = country })));
        if (recap.Deck.Community is { } community && recap.Shared.Communities is { Groups: > 0 } communities)
            kinds.Add(new KindOfGroup(OfCommunities, "teams", L["Communities"],
                new Sentence(L["{0} communities with five players or more."], communities.Groups), RankedAmong.Communities,
                Boards(communities, community.CommunityId, Named)));
        return kinds;
    }

    public PlaceOnABoard? PlaceOf(string country, GroupBoard2026 board)
    {
        if (recap.Shared.Flags.PlaceOf(country, board) is not { } own) return null;

        var others = recap.Shared.Flags.Boards[board].Take(FirstRows).Where(standing => standing != own).ToArray();
        var ahead = others.TakeWhile(standing => standing.Place < own.Place).ToArray();
        var over = ahead.TakeLast(1).ToArray();
        var most = recap.Shared.Flags.Boards[board][0].Figure;
        return new PlaceOnABoard(board, Row(board, own, most), over.Select(standing => Row(board, standing, most)).ToArray(),
            others.Skip(ahead.Length).Take(2 - over.Length).Select(standing => Row(board, standing, most)).ToArray());

        RowOnABoard Row(GroupBoard2026 on, Standing<string> standing, double longest)
        {
            return RowOf(on, standing, longest) with { Name = RecapWords.Typeset(standing.Group), Flag = standing.Group };
        }
    }

    private RowOnABoard Named(Guid community, RowOnABoard row)
    {
        if (recap.NameOfCommunity(community) is { } name) return row with { Name = name };

        if (row.IsYours) return row with { Name = L["Your community"] };

        return row with { Name = recap.IsYours ? L["A private community"] : L["A community"], HasNoName = true };
    }

    private IReadOnlyList<BoardOfGroups> Boards<TGroup>(GroupBoards<TGroup> standings, TGroup own,
        Func<TGroup, RowOnABoard, RowOnABoard> named) where TGroup : notnull
    {
        return standings.Boards.OrderBy(board => standings.PlaceOf(own, board.Key)?.Place ?? int.MaxValue)
            .ThenBy(board => board.Key)
            .Select(board => new BoardOfGroups(L.NameOf(board.Key), L.MeaningOf(board.Key),
                RowsOf(board.Key, board.Value, own).Select(row => named(row.Group, row.Row)).ToArray())).ToArray();
    }

    private IEnumerable<(TGroup Group, RowOnABoard Row)> RowsOf<TGroup>(GroupBoard2026 board,
        IReadOnlyList<Standing<TGroup>> standings, TGroup own) where TGroup : notnull
    {
        var yours = standings.FirstOrDefault(standing => standing.Group.Equals(own));
        var rows = standings.Take(FirstRows).Where(standing => standing != yours).ToList();
        if (yours != null)
        {
            var behind = rows.FindIndex(standing => standing.Place >= yours.Place);
            rows.Insert(behind < 0 ? rows.Count : behind, yours);
        }

        return rows.Select((standing, i) => (standing.Group, RowOf(board, standing, rows[0].Figure) with
        {
            IsYours = standing == yours, SaysWhatIsCounted = yours == null && i == 0
        }));
    }

    private RowOnABoard RowOf<TGroup>(GroupBoard2026 board, Standing<TGroup> standing, double longest)
    {
        var figure = L.FigureOn(board, standing.Figure, _coOps);
        return new RowOnABoard(standing.Place, string.Empty, AroundANumber.In(recap.Words.Say(figure.Text, figure.With)),
            Math.Max(ShortestBar, longest > 0 ? standing.Figure / longest : 0));
    }
}

public sealed record PlaceOnABoard(GroupBoard2026 Board, RowOnABoard Own, IReadOnlyList<RowOnABoard> Over,
    IReadOnlyList<RowOnABoard> Under);
