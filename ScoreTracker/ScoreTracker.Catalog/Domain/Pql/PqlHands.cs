using System.Text.RegularExpressions;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed partial class PqlHands(PqlContext context)
{
    public PqlTake? Write(string before, string after, int caret)
    {
        var (head, tail) = (after[..caret], after[caret..]);
        if (before == after || !before.EndsWith(tail, StringComparison.Ordinal)) return null;
        var was = before[..^tail.Length];
        var same = 0;
        while (same < was.Length && same < head.Length && was[same] == head[same]) same++;
        var (typed, gone) = (head[same..], was[same..]);
        if (typed.Length > 0 && typed.All(PqlText.IsLetterOrNumber) && string.IsNullOrWhiteSpace(gone)) return null;

        var source = Source(before);
        var inQuotes = source.Pieces.FirstOrDefault(piece =>
            piece.Kind == PqlPieceKind.Text && piece.From < was.Length &&
            (piece.To > was.Length || (piece.IsStillOpen && piece.To >= was.Length)));
        var plain = PqlText.Plain(typed);
        PqlTake? Changed(string to, int? place = null) =>
            to + tail == after && (place ?? to.Length) == caret ? null : new PqlTake(to + tail, place ?? to.Length);

        if (typed.Length == 0) return WithoutItsOtherHalf(before, after, caret, gone, inQuotes, was.Length);
        if (inQuotes != null && plain[^1] is not ('\'' or '"' or ')')) return null;
        if (inQuotes == null && typed.Length == 2 && typed[0] == '.' && char.IsWhiteSpace(typed[1]) &&
            gone.Length == 1 && char.IsWhiteSpace(gone[0])) return Changed($"{head[..^2]} ");
        if (!string.IsNullOrWhiteSpace(gone) && plain is "(" or "'")
        {
            var around = head[..same] + (plain == "(" ? $"({gone})" : PqlText.Quote(gone));
            return new PqlTake(around + tail, around.Length);
        }

        var goesOn = !string.IsNullOrWhiteSpace(tail);
        if (plain == "'" && goesOn) return AQuote(before, head, tail, caret, source, inQuotes != null, was.Length);
        if (plain == "(" && goesOn) return new PqlTake($"{head}){tail}", caret);
        if (plain == ")" && tail.StartsWith(')') && IsBalanced(before))
        {
            var mended = Mended(was);
            return new PqlTake(mended + tail, mended.Length + 1);
        }

        if (inQuotes != null) return null;
        if (typed == " " && was.EndsWith(", ", StringComparison.Ordinal)) return new PqlTake(before, was.Length);
        if (AnAnswerThatGoesOn().Match(head) is { Success: true } back &&
            PqlFields.ByName.GetValueOrDefault(back.Groups[2].Value)?.Kind == PqlKind.YesNo)
        {
            var sign = back.Groups[3].Value;
            return Changed(
                $"{head[..back.Index]}{back.Groups[1].Value}not {back.Groups[2].Value} {(sign == "is " ? "= " : sign)}");
        }

        if (!char.IsWhiteSpace(plain[^1]) && plain[^1] is not (',' or ')')) return null;
        return AListFromAComma(head, tail, was, plain) ?? Changed(Mended(head));
    }

    public (PqlTake Take, bool Runs) Run(string text)
    {
        var read = context.Read(text);
        if (read.IsFine) return (new PqlTake(read.Kept, read.Kept.Length), true);
        var first = read.Problems[0];
        if (!first.StopsTooEarly) return (new PqlTake(text, Math.Min(first.Mistake.To, text.Length)), false);
        var bare = text.TrimEnd();
        var isAttached = bare.EndsWith('(') || bare.EndsWith('-') ||
                         (read.EndsInAnOpenQuote && !char.IsWhiteSpace(text[^1]));
        var written = bare + (isAttached ? "" : " ");
        return (new PqlTake(written, written.Length), false);
    }

    public bool MayGoOn(string text, int? caret)
    {
        if (caret is not { } place || place == 0) return false;
        var source = Source(text[..place]);
        if (source.Pieces.LastOrDefault() is not { } last || last.To < place) return false;
        if (last.IsStillOpen) return true;
        if (last.Kind == PqlPieceKind.Text) return false;
        var trace = context.Read(text[..place]).Traces.LastOrDefault();
        if (trace is not { HasFailed: false } || trace.Place.To < place) return char.IsAsciiDigit(text[place - 1]);
        if (trace.Field.HoldsNames) return MayBecomeAnotherName(trace, text[..place]);
        if (trace.Field.Kind == PqlKind.Level)
            return trace.Values.LastOrDefault() is { } value &&
                   TheOneWrittenLast(value).Level is { } level && level.Number is null or < 10;
        var decimals = last.Written.Split('.').Skip(1).FirstOrDefault()?.Length ?? 0;
        return trace.Field.Kind == PqlKind.Number && char.IsAsciiDigit(text[place - 1]) &&
               (decimals == 0 || decimals < trace.Field.Decimals);
    }

    private static PqlAtom TheOneWrittenLast(PqlValue value)
    {
        return value.Ends is { } ends && ends.First.To > ends.Last.To ? value.First : value.Last ?? value.First;
    }

    private PqlSource Source(string text)
    {
        return context.Read(text).Source ?? new PqlSource(text, context.Words);
    }

    private PqlTake? WithoutItsOtherHalf(string before, string after, int caret, string gone, PqlPiece? inQuotes,
        int place)
    {
        var tail = after[caret..];
        if (gone.Length != 1 || tail.Length == 0) return null;
        var isAPair = (PqlText.Plain(gone)[0], PqlText.Plain(tail[..1])[0]) switch
        {
            ('\'', '\'') => inQuotes != null && inQuotes.From == place - 1 && inQuotes.To == place + 1,
            ('(', ')') => !IsBalanced(after),
            _ => false
        };
        return isAPair ? new PqlTake(after[..caret] + tail[1..], caret) : null;
    }

    private static PqlTake? AQuote(string before, string head, string tail, int caret, PqlSource source,
        bool isInQuotes, int place)
    {
        var isInFrontOfAnother = PqlText.Plain(tail[..1]) == "'";
        if (isInQuotes) return isInFrontOfAnother ? new PqlTake(before, place + 1) : null;
        var opensAgain = source.Pieces.Any(piece =>
            piece is { Kind: PqlPieceKind.Text, IsStillOpen: false } && piece.To == place);
        return new PqlTake($"{head}'{(isInFrontOfAnother && !opensAgain ? " " : "")}{tail}", caret);
    }

    private PqlTake? AListFromAComma(string head, string tail, string was, string plain)
    {
        var afterAComma = plain == " " && was.Length > 0 && PqlText.Plain(was[^1..]) == ",";
        var hasASpace = afterAComma || EndsWithACommaAndASpace().IsMatch(plain);
        if (!hasASpace && !plain.EndsWith(',')) return null;
        var bare = head[..^(hasASpace ? 2 : 1)];
        var read = context.Read(bare);
        if (read.Traces.LastOrDefault() is not { HasFailed: false } last || last.Place.To != bare.Length ||
            read.Mistakes.Any(mistake => mistake.To > last.Place.From) ||
            last.Field.Kind == PqlKind.YesNo || last.Op is not (PqlOp.Is or PqlOp.IsNot or PqlOp.Between) ||
            (last.Field.Kind == PqlKind.Number && !hasASpace) ||
            (last.Field.Kind == PqlKind.Text && context.Words.NamesOf(last.Field)!
                .GoesOnFrom($"{bare[(last.SignPlace?.To ?? last.Place.From)..].Trim()},"))) return null;
        var values = string.Join(", ", last.Values.Select(value => PqlWriter.Write(last.Field, value)));
        var sign = PqlOps.Written[last.Op == PqlOp.IsNot ? PqlOp.NotIn : PqlOp.In];
        var front = PqlWriter.Apply(bare[..last.Place.From],
            read.Edits.Where(edit => !edit.IsLate && edit.To <= last.Place.From));
        var written = $"{front}{last.Field.Name} {sign} ({values}, ";
        return new PqlTake($"{written}{(string.IsNullOrWhiteSpace(tail) ? "" : ")")}{tail}", written.Length);
    }

    private bool IsBalanced(string text)
    {
        var depth = 0;
        foreach (var piece in Source(text).Pieces)
        {
            if (piece.Kind == PqlPieceKind.Open) depth++;
            if (piece.Kind == PqlPieceKind.Close && --depth < 0) return false;
        }

        return depth == 0;
    }

    private string Mended(string head)
    {
        var read = context.Read(head);
        if (read.Source is not { } source) return head;
        var last = read.Traces.LastOrDefault();
        var edits = read.Edits.Where(edit => !edit.IsLate);
        if (source.Pieces.LastOrDefault() is { Kind: PqlPieceKind.Text } open &&
            (open.IsStillOpen || (MayBeAnApostrophe(source, open) && open.To >= head.TrimEnd().Length)))
            return PqlWriter.Apply(head, edits.Where(edit => last == null || edit.To <= last.Place.From));
        if (last == null || !IsStillGoingOn(source, last, head)) return PqlWriter.Apply(head, edits);
        return PqlWriter.Apply(head,
            edits.Where(edit => edit.From < last.Place.From || edit.From == last.SignPlace?.From));
    }

    private bool IsStillGoingOn(PqlSource source, PqlTrace last, string head)
    {
        var bare = head.TrimEnd();
        var isTouching = last.Place.To >= bare.Length - (bare.EndsWith(',') || bare.EndsWith(')') ? 1 : 0);
        var next = source.Pieces.FirstOrDefault(piece => piece.From >= last.Place.To);
        var isLoose = !isTouching && last.Field.Kind == PqlKind.Text && next is { EndsACondition: false } &&
                      next.Kind != PqlPieceKind.Comma && !EndsInAQuote(head[..last.Place.To]);
        return isLoose || (last.SignPlace is { } sign && context.Words.NamesOf(last.Field) is { } names &&
                           names.GoesOnFrom(head[Math.Min(sign.To, head.Length)..].Trim())) ||
               (isTouching && char.IsWhiteSpace(head[^1]) && MayBecomeAnotherName(last, head));
    }

    private bool MayBecomeAnotherName(PqlTrace trace, string head)
    {
        if (trace.Values.LastOrDefault() is not { } last) return false;
        var from = trace.SignPlace?.To ?? trace.FieldPlace?.To ?? trace.Place.From;
        var typed = head[Math.Min(from, head.Length)..].Trim();
        if (trace.Op.TakesAList()) typed = typed.Split(',')[^1].TrimStart('(').Trim();
        if (EndsInAQuote(typed)) return false;
        if (last.IsAWholeSide) return true;
        if (trace.Field.Kind == PqlKind.Text || trace.Op.AsksForAPiece())
            return context.Words.NamesOf(trace.Field) is not { } names || !names.Knows(typed) ||
                   names.GoesOnFrom(typed);
        return context.Words.ValuesOf(trace.Field) is { } values &&
               values.Said.Any(said => said.StartsWith($"{PqlText.Same(typed)} ", StringComparison.Ordinal));
    }

    private static bool EndsInAQuote(string text)
    {
        return text.Length > 0 && text[^1] is '\'' or '"' or '’' or '”';
    }

    private static bool MayBeAnApostrophe(PqlSource source, PqlPiece piece)
    {
        return !piece.IsNeat && source.Text[piece.From] == '\'' && piece.To - piece.From > 2 &&
               source.View[piece.To - 2] == source.View[piece.From];
    }

    [GeneratedRegex(@"(^|[\s(])([a-z]+) = false (=|<|<>|is )\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex AnAnswerThatGoesOn();

    [GeneratedRegex(@",\s\z", RegexOptions.CultureInvariant)]
    private static partial Regex EndsWithACommaAndASpace();
}
