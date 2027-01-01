using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlHelper(PqlContext context, GetPqlHelpQuery question)
{
    private const string SignLetters = "<>=!";

    public PqlHelp Answer()
    {
        var (text, caret, wasWritten, runs) = Write();
        var read = context.Read(text);
        if (read.IsTooLong) return ThatIsTooLong(text, read);

        var whole = read.IsFine ? read.Kept : PqlWriter.Write(PqlTree.WithoutTheUnread(read.Tree));
        var finished = context.WhatCounts(PqlTree.WithoutTheUnread(context.Read(whole).Tree));
        var charts = context.Find(finished);
        var isJudgedWhole = caret == null || question.Asked == PqlWish.Charts;
        var wrong = WhatIsWrong(text, read, isJudgedWhole ? null : caret);
        var listed = caret is { } place && !runs ? List(text, place, read) : null;
        return new PqlHelp(text, PqlPainter.Paint(read.Source!, read.Traces))
        {
            WrittenCaret = wasWritten ? caret ?? text.Length : null,
            Ahead = read.Ahead,
            Whole = whole,
            IsWhole = read.IsFine,
            Count = context.HowMany(charts),
            LeftOut = string.Join(" … ", PqlTree.UnreadPlaces(read.Tree)
                .Select(unread => text[unread.From..unread.To].Trim()).Where(words => words.Length > 0)),
            MayGoOn = !isJudgedWhole && new PqlHands(context).MayGoOn(text, caret),
            Levels = Levels(finished, charts),
            Conditions = ConditionsOf(context, whole, finished, context.All),
            Wrong = wrong,
            Surprise = wrong == null && read.IsFine ? PqlSurprises.In(context, text, question.CameByLink) : null,
            Next = listed?.Closers ?? (read.IsFine && whole.Length > 0
                ? PqlOffering.Joiners($"{text.TrimEnd()} ", text.TrimEnd().Length + 1, text.TrimEnd().Length + 1)
                : []),
            List = listed?.Offers is { } offers && (offers.Groups.Count > 0 || offers.Hint != null || offers.Parts.Count > 0)
                ? offers
                : null,
            AllFields = context.Fields.Count,
            Fields = question.Search == null ? null : new PqlFieldList(context, text, question).Fields(),
            Example = string.IsNullOrWhiteSpace(text)
                ? PqlLister.ReadyFilters(context).Select(ready => TheFirstConditionOf(ready.Filter)).FirstOrDefault()
                : null
        };
    }

    private (string Text, int? Caret, bool WasWritten, bool Runs) Write()
    {
        var text = question.Text;
        var caret = question.Caret is { } at ? Math.Clamp(at, 0, text.Length) : (int?)null;
        if (text.Length > PqlReader.MostLetters) return (text, caret, false, false);

        var asked = text;
        if (question.Levels != null) text = new PqlStroke(context).With(text, question.Levels);
        if (question.Add != null) text = PqlPhrases.Join(context, text, question.Add);
        if (question.Levels != null || question.Add != null)
            return (text, caret == null ? null : text.Length, text != asked, false);

        var hands = new PqlHands(context);
        var wasWritten = false;
        if (question.Before is { } before && caret is { } place && hands.Write(before, text, place) is { } written)
            (text, caret, wasWritten) = (written.Text, written.Caret, true);
        if (question.Asked != PqlWish.Charts) return (text, caret, wasWritten, false);

        var (take, runs) = hands.Run(text);
        return (take.Text, take.Caret, true, runs);
    }

    private static PqlHelp ThatIsTooLong(string text, PqlReading read)
    {
        return new PqlHelp(text, text.Length == 0 ? [] : [new PqlHelpPiece(text, PqlInk.Value)])
        {
            Wrong = new PqlHelpProblem([new PqlHelpPlace(0, text.Length)], PqlHelpLine.Of(PqlSays.TooLong), 0, [])
        };
    }

    private string TheFirstConditionOf(string filter)
    {
        return PqlWriter.Write(PqlTree.BetweenTheOuterAnds(context.Read(filter).Tree)[0]);
    }

    private PqlListed? List(string text, int caret, PqlReading read)
    {
        if (question.Pressed is { } pressed && PqlPress.On(context, text,
                new PqlPlace(Math.Clamp(pressed.From, 0, text.Length), Math.Clamp(pressed.To, 0, text.Length)),
                question) is { } press) return press;
        if (question.Pressed is { } missed && missed.From < missed.To && missed.To <= text.Length &&
            !text[missed.From..missed.To].Any(letter => PqlText.IsLetterOrNumber(letter) || SignLetters.Contains(letter)))
            return null;
        var asIfASpaceStoodThere = question.Asked == PqlWish.WhatComesNext && read.IsFine && caret == text.Length &&
                                   text.Length > 0 && !char.IsWhiteSpace(text[^1]);
        return asIfASpaceStoodThere
            ? PqlLister.At(context, $"{text} ", caret + 1, question)
            : PqlLister.At(context, text, caret, question);
    }

    private IReadOnlyList<PqlHelpLevel> Levels(PqlNode? finished, PqlChartSet charts)
    {
        var mixes = context.Mixes;
        var named = PqlLevels.NamedBy(finished, mixes).ToHashSet();
        var others = PqlTree.BetweenTheOuterAnds(finished)
            .Where(part => !PqlLevels.IsAboutLevels(part, mixes, new PqlEngine(mixes, PqlPlayer.Nobody)))
            .Select(part => context.Find(part)).Aggregate(context.All, (one, other) => one.And(other));
        return mixes.Folders
            .Select(folder => (Level: new FilterLevel(folder.Side, folder.Number), Charts: mixes.In(folder)))
            .Select(folder => new PqlHelpLevel(folder.Level, charts.CountWith(folder.Charts),
                others.CountWith(folder.Charts), named.Contains(folder.Level))).ToArray();
    }

    public static IReadOnlyList<PqlHelpCondition> ConditionsOf(PqlContext context, string whole, PqlNode? finished,
        PqlChartSet among)
    {
        var parts = PqlTree.BetweenTheOuterAnds(finished);
        var charts = parts.Select(part => context.Find(part)).ToArray();
        var source = context.Read(whole).Source!;
        return parts.Select((part, i) => new PqlHelpCondition(whole[part.Place.From..part.Place.To], PqlInWords.Of(part),
            PqlPhrases.Drop(source, part.Place),
            context.HowMany(charts.Where((_, other) => other != i).Aggregate(among, (one, other) => one.And(other))))).ToArray();
    }

    private PqlHelpProblem? WhatIsWrong(string text, PqlReading read, int? caret)
    {
        var (from, to) = caret is { } place ? TheConditionAround(read.Source!, place) : (int.MaxValue, int.MinValue);
        var seen = read.Problems.Where(problem => caret == null || problem.Mistake.To < from || problem.Mistake.From > to)
            .ToArray();
        if (seen.Length == 0) return null;
        var proposal = seen[0].Propose(context.Meanings);
        return new PqlHelpProblem(
            seen.Select(problem => new PqlHelpPlace(problem.Mistake.From, problem.Mistake.To)).ToArray(), proposal.Says,
            seen.Length - 1, new PqlMender(context).Mend(text, seen[0], proposal));
    }

    private static (int From, int To) TheConditionAround(PqlSource source, int caret)
    {
        var (from, to) = (0, source.Text.Length);
        foreach (var joiner in source.Pieces.Where(piece => piece.IsAJoiner))
            if (joiner.To < caret) from = joiner.To;
            else if (joiner.From >= caret) return (from, joiner.From);
        return (from, to);
    }
}
