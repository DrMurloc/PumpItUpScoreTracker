using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed record PqlReading(PqlNode? Tree, string Kept, IReadOnlyList<PqlProblem> Problems)
{
    public IReadOnlyList<FilterMistake> Mistakes { get; } =
        Problems.Select(problem => problem.Mistake).ToArray();

    public IReadOnlyList<PqlTrace> Traces { get; init; } = [];

    public IReadOnlyList<PqlEdit> Edits { get; init; } = [];

    public string Ahead { get; init; } = "";

    public PqlSource? Source { get; init; }

    public bool IsTooLong => Source == null;

    public bool EndsInAnOpenQuote => Source?.Pieces.LastOrDefault() is { IsStillOpen: true };

    public bool IsFine => Problems.Count == 0;
}

internal sealed partial class PqlReader
{
    public const int MostLetters = 1000;
    public const int MostConditions = 100;
    public const int MostBrackets = 10;

    private const int DeepestPart = 60;

    private static readonly IReadOnlySet<string> ForLater = new HashSet<string>(StringComparer.Ordinal)
    {
        "from", "where", "return", "returns", "select", "order", "by", "asc", "desc", "limit", "group", "having", "as",
        "each", "me", "my", "now", "today", "null", "empty", "random", "union", "exists", "count", "if", "then", "else",
        "sort", "page", "mix"
    };

    private readonly PqlSource _source;
    private readonly PqlWords _words;
    private readonly bool _isSignedIn;
    private readonly List<PqlProblem> _problems = [];
    private readonly List<PqlTrace> _traces = [];

    private List<PqlEdit> _edits = [];
    private List<PqlPiece> _pieces;
    private int _at;
    private int _conditions;
    private int _depth;
    private PqlSide _side;
    private PqlPlace _dash;
    private string _ahead = "";
    private bool _isInAList;
    private int _startOfTheSpan;

    private PqlReader(PqlSource source, PqlWords words, bool isSignedIn)
    {
        _source = source;
        _words = words;
        _isSignedIn = isSignedIn;
        _pieces = source.Pieces.ToList();
    }

    public static PqlReading Read(string text, PqlWords words, bool isSignedIn)
    {
        return text.Length > MostLetters
            ? new PqlReading(null, text, [TooLong(text.Length)])
            : new PqlReader(new PqlSource(text, words), words, isSignedIn).ReadAll();
    }

    private PqlReading ReadAll()
    {
        var text = _source.Text;
        var end = _pieces.Count;
        while (end > 0 && LeadsNowhere(_pieces[end - 1])) end--;
        if (end < _pieces.Count)
        {
            _edits.Add(new PqlEdit(end > 0 ? _pieces[end - 1].To : 0, _pieces[^1].To, "", IsLate: true));
            _pieces = _pieces[..end];
        }

        if (_pieces.Count == 0) return Finished(null, "");

        if (_pieces[^1].IsStillOpen) _ahead = "'";
        var tree = ReadGroup(isInBrackets: false);
        if (_problems.Count > 0) return Finished(tree, text);

        var kept = new PqlSource(PqlWriter.Apply(text, _edits.Concat(PqlWriter.BracketsOf(tree))), _words);
        var tidy = PqlWriter.Tidy(kept);
        if (tidy.Length > MostLetters || _conditions > MostConditions || PqlWriter.DepthOf(kept.Pieces) > MostBrackets)
            _problems.Add(TooLong(text.Length));
        return Finished(tree, tidy);
    }

    private PqlReading Finished(PqlNode? tree, string kept)
    {
        return new PqlReading(tree, kept, _problems.OrderBy(problem => problem.Mistake.From)
            .ThenByDescending(problem => problem.Mistake.To).ToArray())
        {
            Traces = _traces, Edits = _edits, Ahead = _ahead, Source = _source
        };
    }

    private static PqlProblem TooLong(int letters)
    {
        return new PqlProblem(new FilterMistake(FilterMistakeKind.TooLong, 0, letters),
            _ => new PqlProposal(PqlHelpLine.Of(PqlSays.TooLong), []));
    }

    private static bool LeadsNowhere(PqlPiece piece)
    {
        return piece.IsAJoiner || piece.Word == "not" || piece.Kind == PqlPieceKind.Comma;
    }

    private PqlPiece? Peek(int ahead = 0)
    {
        return PieceAt(_at + ahead);
    }

    private PqlPiece? PieceAt(int index)
    {
        return index >= 0 && index < _pieces.Count ? _pieces[index] : null;
    }

    private PqlLevelText? ALevelAt(int place)
    {
        return PqlLevelText.At(_source.View, place, _words.HasTheOldScale);
    }

    private int LastEnd => _at > 0 ? _pieces[Math.Min(_at, _pieces.Count) - 1].To : 0;

    private static bool Ends(PqlPiece? piece)
    {
        return piece == null || piece.EndsACondition;
    }

    private void SeekTo(int place)
    {
        while (Peek() is { } passed && passed.To <= place) _at++;
        if (Peek() is not { } cut || cut.From >= place) return;
        _pieces =
        [
            .._pieces[.._at], new PqlPiece(PqlPieceKind.Other, cut.From, place, ""), .._source.CutFrom(place)
        ];
        _at++;
    }

    private void Wrong(FilterMistakeKind kind, int from, int to, PqlHelpLine says, params PqlFix[] fixes)
    {
        _problems.Add(new PqlProblem(new FilterMistake(kind, from, to), _ => new PqlProposal(says, fixes)));
    }

    private void StopsTooEarly(FilterMistakeKind kind, int from, int to, PqlHelpLine says, params PqlFix[] fixes)
    {
        _problems.Add(new PqlProblem(new FilterMistake(kind, from, to), _ => new PqlProposal(says, fixes))
            { StopsTooEarly = Peek() == null });
    }

    private PqlFix Fix(int from, int to, string by, string? words = null)
    {
        var before = PqlText.IsLetterAt(by, 0) && PqlText.IsLetterAt(_source.View, from - 1) ? " " : "";
        var after = PqlText.IsLetterAt(by, by.Length - 1) && PqlText.IsLetterAt(_source.View, to) ? " " : "";
        return new PqlFix(words ?? by, [new PqlEdit(from, to, before + by + after)]);
    }

    private PqlFix[] AndOrOr(int from, int to)
    {
        return [Fix(from, to, PqlJoin.And), Fix(from, to, PqlJoin.Or)];
    }

    private T? Try<T>(Func<T?> read) where T : class
    {
        var (at, pieces, conditions, problems, ahead) = (_at, _pieces, _conditions, _problems.Count, _ahead);
        var edits = _edits.ToArray();
        var got = read();
        if (got != null && _problems.Count == problems) return got;
        _at = at;
        _pieces = pieces;
        _conditions = conditions;
        _ahead = ahead;
        _problems.RemoveRange(problems, _problems.Count - problems);
        _edits = [..edits];
        return null;
    }

    private void SkipToTheNextJoiner()
    {
        for (var depth = 0; Peek() is { } piece; _at++)
        {
            if (depth == 0 && Ends(piece)) return;
            if (piece.Kind == PqlPieceKind.Open) depth++;
            if (piece.Kind == PqlPieceKind.Close) depth--;
        }
    }

    private PqlUnread Unread(int from)
    {
        return new PqlUnread { Place = new PqlPlace(from, Math.Max(from, LastEnd)) };
    }

    private int AfterSpaces(int place)
    {
        var at = place;
        while (at < _source.View.Length && char.IsWhiteSpace(_source.View[at])) at++;
        return at;
    }

    private int BeforeSpaces(int place)
    {
        var at = place;
        while (at > 0 && char.IsWhiteSpace(_source.View[at - 1])) at--;
        return at;
    }

    private PqlNode ReadGroup(bool isInBrackets)
    {
        var items = new List<PqlNode>();
        var joins = new List<PqlJoin>();
        var from = Peek()!.From;
        do
        {
            var join = joins.Count > 0 ? joins[^1] : null;
            var start = Peek()!.From;
            var before = _problems.Count;
            var part = ReadPart(items.Count > 0 ? items[^1] : null, join);
            if (join is { IsMissing: true }) AskForTheJoiner(join, start, part, before);
            items.Add(part);
            ReadWhatGoesOn(items, joins);
        } while (ReadTheJoiner(items, joins, isInBrackets));

        return items.Count == 1 && !isInBrackets
            ? items[0]
            : new PqlGroup(items, joins) { Place = new PqlPlace(from, Math.Max(items[^1].Place.To, from)) };
    }

    private void AskForTheJoiner(PqlJoin join, int start, PqlNode part, int before)
    {
        var gap = join.Place;
        string By(string joiner) => gap.To > gap.From ? $" {joiner} " : $"{joiner} ";
        if (_problems.Count == before)
        {
            var words = part is PqlCondition condition
                ? PqlWriter.Write(condition)
                : _source.Written(part.Place.From, part.Place.To);
            Wrong(FilterMistakeKind.AndOrOr, start, part.Place.To, PqlHelpLine.Of(PqlSays.BothOrOne),
                new[] { PqlJoin.And, PqlJoin.Or }
                    .Select(joiner => new PqlFix($"{joiner} {words}", [new PqlEdit(gap.From, gap.To, By(joiner))]))
                    .ToArray());
            return;
        }

        _problems[before].Reshape(fix => fix switch
        {
            { Edits: [{ By: "" } cut] } => new PqlFix(PqlJoin.And, [cut with { By = PqlJoin.And }]),
            { Edits: [var first, ..] } => fix with
            {
                Words = first.From == start ? $"{PqlJoin.And} {fix.Words}" : fix.Words,
                Edits = [new PqlEdit(gap.From, gap.To, By(PqlJoin.And)), ..fix.Edits]
            },
            _ => fix
        });
    }

    private bool ReadTheJoiner(List<PqlNode> items, List<PqlJoin> joins, bool isInBrackets)
    {
        PqlJoin? join = null;
        while (true)
        {
            var piece = Peek();
            if (piece == null || (piece.Kind == PqlPieceKind.Close && isInBrackets))
            {
                if (join != null) Rewrite(new PqlPlace(items[^1].Place.To, join.Place.To), "", isLate: true);
                return false;
            }

            if (piece.IsAJoiner)
            {
                var read = ReadJoiners(piece);
                if (join is { IsMissing: false } && join.IsAnd != read.IsAnd)
                    Wrong(FilterMistakeKind.AndOrOr, join.Place.From, read.Place.To,
                        PqlHelpLine.Of(PqlSays.BothOrOne), AndOrOr(join.Place.From, read.Place.To));
                if (join is { IsMissing: false }) Rewrite(read.Place, "");
                else if (join != null) Rewrite(join.Place, GapInPlaceOf(join.Place));
                if (join is not { IsMissing: false }) join = read;
                continue;
            }

            switch (piece.Kind)
            {
                case PqlPieceKind.Dot:
                    _edits.Add(new PqlEdit(piece.From, piece.To, GapInPlaceOf(new PqlPlace(piece.From, piece.To))));
                    _at++;
                    continue;
                case PqlPieceKind.Hash:
                    ReadNote(piece);
                    continue;
                case PqlPieceKind.Close:
                    Wrong(FilterMistakeKind.NothingToClose, piece.From, piece.To,
                        PqlHelpLine.Of(PqlSays.NoBracketToClose), PqlFix.Cut(piece.From, piece.To));
                    _at++;
                    continue;
                case PqlPieceKind.Comma or PqlPieceKind.Semicolon when join == null:
                    _at++;
                    join = new PqlJoin(true, new PqlPlace(piece.From, piece.To), IsMissing: true);
                    continue;
            }

            joins.Add(join ?? new PqlJoin(true, new PqlPlace(piece.From, piece.From), IsMissing: true));
            return true;
        }
    }

    private PqlJoin ReadJoiners(PqlPiece first)
    {
        var isAnd = first.JoinsWithAnd!.Value;
        var last = first;
        _at++;
        for (; Peek() is { IsAJoiner: true } next; _at++)
        {
            if (next.JoinsWithAnd != isAnd)
                Wrong(FilterMistakeKind.AndOrOr, first.From, next.To, PqlHelpLine.Of(PqlSays.BothOrOne),
                    AndOrOr(first.From, next.To));
            last = next;
        }

        var join = new PqlJoin(isAnd, new PqlPlace(first.From, last.To));
        if (last == first && first.Kind == PqlPieceKind.Word) return join;
        var written = first.Kind == PqlPieceKind.Word ? _source.Written(first.From, first.To) : join.Written;
        _edits.Add(new PqlEdit(first.From, last.To, Apart(first.From, written, last.To)));
        return join;
    }

    private string Apart(int from, string word, int to)
    {
        var before = from > 0 && !char.IsWhiteSpace(_source.View[from - 1]) ? " " : "";
        var after = to < _source.View.Length && !char.IsWhiteSpace(_source.View[to]) ? " " : "";
        return $"{before}{word}{after}";
    }

    private string GapInPlaceOf(PqlPlace place)
    {
        return PqlText.IsLetterAt(_source.View, place.From - 1) && PqlText.IsLetterAt(_source.View, place.To) ? " " : "";
    }

    private void ReadNote(PqlPiece hash)
    {
        var end = _source.EndOfLine(hash.From);
        SeekTo(end);
        Wrong(FilterMistakeKind.CannotBeUsedYet, hash.From, end, PqlHelpLine.Of(PqlSays.DoesNotBelongHere, hash.Written),
            PqlFix.Cut(hash.From, end));
    }
}
