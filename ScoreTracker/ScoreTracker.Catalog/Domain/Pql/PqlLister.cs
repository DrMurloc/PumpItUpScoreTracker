using System.Text.RegularExpressions;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed partial class PqlLister
{
    private const int MostRows = 12;
    private const int MostRecent = 3;
    private const int MostMeanings = 9;
    private const string OpenBracket = "(";
    private const string Not = "not";

    private readonly PqlCaret _caret;
    private readonly PqlContext _context;
    private readonly HashSet<string> _enterCanTake = [];
    private readonly HashSet<string> _ids = [];
    private readonly bool _isAsked;
    private readonly bool _isFinger;
    private readonly GetPqlHelpQuery _question;
    private readonly string _text;

    private List<PqlHelpOffer> _rows = [];

    private PqlLister(PqlContext context, string text, PqlCaret caret, GetPqlHelpQuery question)
    {
        _context = context;
        _text = text;
        _caret = caret;
        _question = question;
        _isFinger = question.IsFinger;
        _isAsked = question.Asked is PqlWish.List or PqlWish.WhatComesNext;
    }

    public static PqlListed At(PqlContext context, string text, int caret, GetPqlHelpQuery question)
    {
        if (context.Read(text).Source is not { } source) return new PqlListed(new PqlHelpOffers(PqlShape.Rows, []));
        var place = PqlReader.CaretIn(source, caret, context.Words, context.ReadsThePlayer);
        var standsOnSomething = place is
            {
                Typed: "", At: PqlCaretAt.ASign or PqlCaretAt.AValue or PqlCaretAt.AList
            } && place.From >= caret && place.To > place.From;
        if (standsOnSomething &&
            PqlPress.On(context, text, new PqlPlace(place.From, place.To), question) is { } pressed) return pressed;
        return new PqlLister(context, text, place, question).List();
    }

    private PqlListed List()
    {
        if (_caret.Field is { } field && ((field.AboutThePlayer && !_context.IsSignedIn) || !_context.Words.Offers(field)))
            return Listed(PqlShape.Rows, []);
        return _caret.At switch
        {
            PqlCaretAt.AField => WhereAConditionStarts(),
            PqlCaretAt.AWord or PqlCaretAt.NextInLetters => InAWord(),
            PqlCaretAt.BehindAnUnknownName => BehindAnUnknownName(),
            PqlCaretAt.ASign => BehindAField(),
            PqlCaretAt.BehindAFieldInLetters => BehindAFieldInLetters(),
            PqlCaretAt.Next => BehindACondition(),
            _ => Field.TakesInSomeWay(_caret.Op) ? WhatItCouldBe() : Listed(PqlShape.Rows, [])
        };
    }

    private void Add(PqlHelpOffer offer, PqlTake? take = null, PqlThen then = PqlThen.GoesOn, string? typed = null,
        int lead = 0, bool startsRight = false)
    {
        if (!_ids.Add(offer.Id)) return;
        var letters = typed ?? _caret.Typed;
        if (letters.Length > 0 && offer.Found == null)
        {
            var (place, startsAWord) = PqlOffering.TypedIn(offer.Main, letters, lead);
            offer = offer with { Typed = place };
            if (startsAWord) _enterCanTake.Add(offer.Id);
        }

        if (startsRight) _enterCanTake.Add(offer.Id);
        _rows.Add(take is { } to ? offer.Taking(to, then) : offer);
    }

    private PqlHelpGroup Group(PqlSays? title = null)
    {
        var group = new PqlHelpGroup(title is { } says ? PqlHelpLine.Of(says) : null, _rows);
        _rows = [];
        return group;
    }

    private PqlListed Listed(PqlShape shape, IEnumerable<PqlHelpGroup> groups, PqlHelpLine? head = null,
        PqlHelpLine? hint = null, IReadOnlyList<PqlHelpOffer>? closers = null)
    {
        var all = groups.Where(group => group.Offers.Count > 0).ToArray();
        var lit = !string.IsNullOrWhiteSpace(_caret.Typed) && !_caret.IsWhole
            ? all.SelectMany(group => group.Offers).FirstOrDefault(offer => _enterCanTake.Contains(offer.Id))?.Id
            : null;
        return new PqlListed(new PqlHelpOffers(shape, all) { Head = head, Hint = hint, Lit = lit }, closers);
    }

    private static PqlListed Lit(PqlListed listed, string? lit)
    {
        return listed with { Offers = listed.Offers with { Lit = lit } };
    }

    private PqlHelpGroup Ways(bool hasTheGuide = false)
    {
        var ways = new[]
        {
            new PqlHelpOffer("all", PqlOfferKind.AllFields, ""), new PqlHelpOffer("guide", PqlOfferKind.Guide, "")
        };
        return new PqlHelpGroup(null, hasTheGuide ? ways : ways[..1]);
    }

    private void AddField(PqlField field, int from, string lead = "", string? by = null)
    {
        var found = by == null ? null : new PqlFound(by, PqlOffering.TypedIn(by, _caret.Typed).Place);
        Add(PqlOffering.AField(_context, field, lead) with { Found = found }, PqlPhrases.Put(_text, from, _caret.To, lead + field.Name), lead: lead.Length,
            startsRight: by != null && PqlOffering.TypedIn(by, _caret.Typed).StartsAWord);
    }

    private void AddCondition(string filter, int from, string lead = "", string? typed = null, bool startsRight = false,
        PqlHelpLine? says = null, PqlMeaning? means = null, PqlOfferKind kind = PqlOfferKind.Condition)
    {
        var take = PqlPhrases.Put(_text, from, _caret.To, lead + filter);
        Add(new PqlHelpOffer($"is:{filter}", kind, lead + filter)
        {
            Says = says, Means = means == null ? [] : [means]
        }.Counted(CountOf(take.Text)), take, PqlThen.IsDone, typed, lead.Length, startsRight);
    }

    private int CountOf(string text)
    {
        return _context.FindTheFinishedPart(text).Count;
    }

    private PqlListed WhereAConditionStarts()
    {
        if (_caret.Lead is { IsNot: false })
        {
            foreach (var condition in WhatToLeaveOut()) AddCondition(condition, _caret.Start);
            return Listed(PqlShape.Fields, [Group(PqlSays.LeaveOut), Ways()]);
        }

        foreach (var field in _context.Fields
                     .Select(field => (Field: field, Place: PqlFieldHelp.PlaceOf(field, _context.IsSignedIn, _context.OffersEveryMix)))
                     .Where(field => field.Place != null).OrderBy(field => field.Place))
            AddField(field.Field, _caret.From);
        var lit = _isFinger ? null : _rows.FirstOrDefault()?.Id;
        var first = Group(PqlSays.FilterBy);
        if (string.IsNullOrWhiteSpace(_text))
        {
            AddReadyFilters();
            var ready = Group(PqlSays.StartWithOneOfThese);
            foreach (var filter in _question.Recent.Take(MostRecent))
                AddReady($"recent:{filter}", filter,
                    new PqlHelpOffer("", PqlOfferKind.Ready, "") { Means = PqlInWords.EachConditionOf(_context, filter) });
            return Lit(Listed(PqlShape.Fields, [first, ready, Group(PqlSays.UsedLast), Ways(hasTheGuide: true)]), lit);
        }

        Add(new PqlHelpOffer("open", PqlOfferKind.Joiner, OpenBracket)
        {
            Says = PqlHelpLine.Of(PqlSays.TheseBelongTogether)
        }, PqlPhrases.OpenABracket(_text, _caret.Caret, _caret.Caret, OpenBracket));
        if (_caret.Lead == null) AddNot(_caret.Caret);
        return Lit(Listed(PqlShape.Fields, [first, Ways(), Group()]), lit);
    }

    private void AddNot(int from)
    {
        Add(new PqlHelpOffer(Not, PqlOfferKind.Joiner, Not) { Says = PqlHelpLine.Of(PqlSays.AllButWhatComesNext) },
            PqlPhrases.Put(_text, from, _caret.To, Not));
    }

    private IEnumerable<string> WhatToLeaveOut()
    {
        return new[]
            {
                (PqlFields.Passed, "passed = false"), (PqlFields.Played, "played = false"),
                (PqlFields.Level, "level <> CoOp"), (PqlFields.SongType, "songType <> 'Remix'"),
                (PqlFields.Debut, "debut = false")
            }.Where(each => _context.Fields.Contains(each.Item1)).Select(each => each.Item2)
            .Where(filter => filter != "level <> CoOp" ||
                             _context.Mixes.Folders.Any(folder => folder.Side == ChartTypeCategory.CoOp));
    }

    private void AddReady(string id, string filter, PqlHelpOffer offer)
    {
        Add(offer with { Id = id, Main = filter, Count = CountOf(filter), LeadsNowhere = CountOf(filter) == 0 },
            new PqlTake(filter, filter.Length), PqlThen.IsDone);
    }

    private void AddReadyFilters()
    {
        foreach (var (filter, says) in ReadyFilters(_context))
            AddReady($"ready:{filter}", filter, new PqlHelpOffer("", PqlOfferKind.Ready, "") { Says = says });
    }

    public static IEnumerable<(string Filter, PqlHelpLine Says)> ReadyFilters(PqlContext context)
    {
        var all = context.OffersEveryMix ? ReadyOverTheMixes(context.IsSignedIn) : ReadyOnOneMix(context);
        return all.Where(ready => context.CountOf(ready.Filter) > 0);
    }

    private static IReadOnlyList<(string Filter, PqlHelpLine Says)> ReadyOverTheMixes(bool isSignedIn)
    {
        var uprated = ($"change = '{PqlLife.Uprated}'", PqlHelpLine.Of(PqlSays.ReadyUprated));
        return isSignedIn
            ?
            [
                ("level between S20-S23 and passed = false", PqlHelpLine.Of(PqlSays.ReadyNotPassed, "S20", "S23")),
                ("passedOn = 'XX' and passed = false", PqlHelpLine.Of(PqlSays.ReadyPassedOnXx)), uprated,
                ("savedIn = 'To Do' and passed = false", PqlHelpLine.Of(PqlSays.ReadyOnTheToDoList))
            ]
            :
            [
                ("level between 15-17 and songType = 'Arcade'", PqlHelpLine.Of(PqlSays.ReadyArcade, "15", "17")), uprated,
                ("debutMix < 'Exceed'", PqlHelpLine.Of(PqlSays.ReadyFromBeforeExceed))
            ];
    }

    private static IReadOnlyList<(string Filter, PqlHelpLine Says)> ReadyOnOneMix(PqlContext context)
    {
        var newest = context.Words.ValuesOf(PqlFields.Version)!.All.LastOrDefault();
        return context.IsSignedIn
            ?
            [
                ("level between S20-S23 and passed = false", PqlHelpLine.Of(PqlSays.ReadyNotPassed, "S20", "S23")),
                ($"version = {PqlText.Quote(newest ?? "")} and played = false",
                    PqlHelpLine.Of(PqlSays.ReadyNotPlayedYet, newest ?? "")),
                ("savedIn = 'To Do' and passed = false", PqlHelpLine.Of(PqlSays.ReadyOnTheToDoList))
            ]
            :
            [
                ("level between 15-17 and songType = 'Arcade'", PqlHelpLine.Of(PqlSays.ReadyArcade, "15", "17")),
                ("debut = true", PqlHelpLine.Of(PqlSays.ReadyNewInThisMix)),
                ("skill = 'Twists' and level between S16-S18",
                    PqlHelpLine.Of(PqlSays.ReadyWithTwists, "S16", "S18", "Twists"))
            ];
    }

    private PqlListed InAWord()
    {
        var isBehind = _caret.At == PqlCaretAt.NextInLetters;
        var words = _caret.Typed.Trim();
        var said = PqlText.Same(words);
        var leavesOut = _caret.Lead != null;
        var from = isBehind ? _caret.From : _caret.Start;
        var lead = isBehind ? $"{PqlJoin.And} " : "";
        var isAWordOfTheLanguage = said is PqlJoin.And or PqlJoin.Or or Not or "no" or "without";
        if (isBehind && !leavesOut)
            foreach (var joiner in PqlOffering.Joiners(_text, _caret.From, _caret.To))
                if (joiner.Main.StartsWith(said, StringComparison.Ordinal))
                    Add(joiner, new PqlTake(joiner.Text!, joiner.Caret));

        var before = isBehind && !leavesOut && !_caret.IsClosed ? LevelsInFront() : null;
        var levels = isAWordOfTheLanguage ? null : LevelsMeantBy(words, leavesOut);
        if (levels is { } meant)
        {
            if (before != null && meant.Values != null) AddOneMore(before, meant.Values);
            foreach (var filter in meant.Filters)
                AddCondition(filter, from, lead, string.Concat(words.Where(letter => !char.IsWhiteSpace(letter))),
                    startsRight: meant.Asks == null);
        }

        if ((!isAWordOfTheLanguage || said == "no") && (levels == null || levels.Value.Asks != null))
            AddWhatItMeans(words, from, lead, before, leavesOut);
        if (leavesOut && words.Length > 0) AddWhatIsLeftOut(words, from, lead, isBehind);
        if (!isBehind && !leavesOut && said.Length > 0 && Not.StartsWith(said, StringComparison.Ordinal))
            AddNot(_caret.From);

        var isNothing = _rows.Count == 0;
        var areJoiners = !isNothing && _rows.All(row => row.Kind == PqlOfferKind.Joiner);
        var asks = levels?.Asks;
        var head = isNothing ? PqlHelpLine.Of(PqlSays.NothingHere, words) : asks;
        var title = head != null ? (PqlSays?)null
            : areJoiners ? PqlSays.AndNow : leavesOut ? PqlSays.LeaveOut : PqlSays.FilterBy;
        var listed = Listed(PqlShape.Fields, [Group(title), Ways()], head);
        return isAWordOfTheLanguage || asks != null ? Lit(listed, null) : listed;
    }

    private void AddOneMore(PqlTrace levels, IReadOnlyList<PqlValue> more)
    {
        var all = new PqlCondition(levels.Field, PqlOp.In, [..levels.Values, ..more]);
        PqlLevels.Shorten(all);
        AddCondition(PqlWriter.Write(all), levels.Place.From, startsRight: true);
    }

    private void AddWhatItMeans(string words, int from, string lead, PqlTrace? levelsInFront, bool leavesOut)
    {
        foreach (var meant in _context.Meanings.Of(PqlOffering.BetweenItsQuotes(words), leavesOut, isTyping: true))
        {
            if (_rows.Count >= MostRows) return;
            if (levelsInFront != null && meant.Condition is { Field.Kind: PqlKind.Level } more)
                AddOneMore(levelsInFront, more.Values);
            else if (meant.Condition != null)
            {
                var isALevel = meant.Field == PqlFields.Level;
                AddCondition(meant.Written, from, lead, startsRight: meant.IsSure || meant.Starts,
                    says: isALevel ? null : PqlOffering.TheField(meant.Field),
                    means: isALevel ? PqlInWords.Of(meant.Condition) : null);
            }
            else if (!leavesOut) AddField(meant.Field, _caret.From, lead, meant.By);
        }
    }

    private void AddWhatIsLeftOut(string words, int from, string lead, bool isBehind)
    {
        var letters = PqlText.Squeeze(words);
        foreach (var field in _context.Fields.Where(field =>
                     field.Kind == PqlKind.YesNo &&
                     (field.Name.StartsWith(letters, StringComparison.OrdinalIgnoreCase) ||
                      PqlText.Squeeze(field.Label).StartsWith(letters, StringComparison.Ordinal))))
        {
            var filter = $"{field.Name} = {PqlFields.No}";
            AddCondition(filter, from, lead, says: PqlOffering.TheField(field));
            var row = _rows.Single(offer => offer.Id == $"is:{filter}");
            _rows.Remove(row);
            _rows.Insert(0, row);
        }

        if (_caret.Lead is not { IsNot: true } || isBehind) return;
        foreach (var meant in _context.Meanings.Of(words))
            if (meant is { Condition: null, Near: < 3 } && _rows.Count < MostRows - 2)
                AddField(meant.Field, _caret.From, by: meant.By);
    }

    private PqlTrace? LevelsInFront()
    {
        return _context.Read(_text[.._caret.From]).Traces.LastOrDefault() is
        {
            HasFailed: false, Field.Kind: PqlKind.Level, Op: PqlOp.Is or PqlOp.In or PqlOp.Between
        } levels
            ? levels
            : null;
    }

    private (IReadOnlyList<string> Filters, IReadOnlyList<PqlValue>? Values, PqlHelpLine? Asks)? LevelsMeantBy(
        string words, bool leavesOut)
    {
        if (!words.Any(char.IsAsciiDigit)) return null;
        var read = _context.Read(leavesOut ? $"no {words}" : words);
        if (read is { IsFine: true, Tree: PqlCondition { Field.Kind: PqlKind.Level, Trace.FieldPlace: null } condition })
        {
            if (!_context.OffersEveryMix && PqlLevels.NamesAnOldLevel(condition)) return null;
            var filters = new List<string> { PqlWriter.Write(condition) };
            if (condition is { Op: PqlOp.Is, Values: [{ IsASpan: false, First.Level: { Number: < 3 } level }] })
                filters.AddRange(PqlOffering.EachLevel(_context.Mixes, PqlFields.Level)
                    .Where(other => other.Side == level.Side && other.Number != level.Number &&
                                    other.Number.ToString()!.StartsWith(level.Number.ToString()!, StringComparison.Ordinal))
                    .Select(other => PqlWriter.Write(new PqlCondition(PqlFields.Level, PqlOp.Is,
                        [new PqlValue(PqlAtom.Of(other))]))));
            return (filters.Take(MostMeanings).ToArray(),
                condition.Op is PqlOp.Is or PqlOp.In or PqlOp.Between ? condition.Values : null, null);
        }

        if (read.Problems is not [var problem]) return null;
        var kind = problem.Mistake.Kind;
        var number = OneNumberOrASpan().Match(PqlText.Plain(words));
        if (!(kind is FilterMistakeKind.WhichSide || (kind == FilterMistakeKind.NoFieldBeforeIt && number.Success) ||
              (kind == FilterMistakeKind.StillToCome && read.Traces.Count == 0))) return null;
        var proposal = problem.Propose(_context.Meanings);
        var meant = proposal.Fixes.Where(fix => fix.Out == null).Select(fix => fix.Words).OfType<string>()
            .Concat(!number.Success || leavesOut
                ? []
                : _context.Meanings.OfANumber(number.Groups[1].Value,
                    number.Groups[2].Success ? number.Groups[2].Value : null))
            .Distinct().Take(MostMeanings).ToArray();
        return meant.Length == 0 ? null : (meant, null, proposal.Says);
    }

    private PqlListed BehindAnUnknownName()
    {
        var name = _text[_caret.Name.From.._caret.Name.To].Trim();
        foreach (var field in _context.Meanings.FieldsNear(name, onlyYesOrNo: false))
        {
            var text = _text[.._caret.Name.From] + field.Name + _text[_caret.Name.To..];
            Add(PqlOffering.AField(_context, field), new PqlTake(text, _caret.Caret + text.Length - _text.Length), typed: "");
        }

        return Listed(PqlShape.Fields, [Group(), Ways()], PqlHelpLine.Of(PqlSays.NothingHere, name));
    }

    private PqlHelpGroup SignsStartingWith(string typed)
    {
        var field = _caret.Field!;
        var hasValues = _context.Words.ValuesOf(field) != null;
        var signs = typed.Length == 0
            ? PqlOffering.SignsOf(field)
            : PqlOffering.SignsOf(field)
                .Concat(hasValues ? new[] { PqlOp.Contains, PqlOp.NotContains, PqlOp.Like, PqlOp.NotLike } : [])
                .Where(op => PqlOffering.FitsASign(op, typed));
        foreach (var op in signs)
        {
            var written = PqlOps.Written[op];
            Add(new PqlHelpOffer($"sign:{written}", PqlOfferKind.Sign, written)
                {
                    Says = PqlOffering.SignMeans(field, op), Place = PqlOffering.PlaceOf(field, op)
                },
                op.TakesAList()
                    ? PqlPhrases.OpenABracket(_text, _caret.From, _caret.To, $"{written} (")
                    : PqlPhrases.Put(_text, _caret.From, _caret.To, written), startsRight: typed.Length > 0);
        }

        return Group();
    }

    private PqlHelpGroup AnswersStartingWith(string typed)
    {
        var field = _caret.Field!;
        foreach (var answer in new[] { PqlFields.Yes, PqlFields.No })
        {
            var isYes = answer == PqlFields.Yes;
            if (typed.Length > 0 && !answer.StartsWith(typed, StringComparison.Ordinal) &&
                !$"= {answer}".StartsWith(typed, StringComparison.Ordinal) &&
                !(isYes ? "yes" : "no").StartsWith(typed, StringComparison.Ordinal)) continue;
            var take = PqlPhrases.Put(_text, _caret.From, _caret.To, $"= {answer}");
            Add(new PqlHelpOffer($"is:{answer}", PqlOfferKind.Answer, $"= {answer}")
                {
                    Says = PqlOffering.TheAnswer(field, isYes)
                }.Counted(CountOf(take.Text)), take, PqlThen.IsDone, typed, startsRight: typed.Length > 0);
        }

        return Group();
    }

    private PqlListed BehindAField()
    {
        var field = _caret.Field!;
        var signs = SignsStartingWith("");
        var answers = field.Kind == PqlKind.YesNo ? AnswersStartingWith("") : new PqlHelpGroup(null, []);
        return Lit(Listed(PqlShape.Signs, _isFinger ? [answers, signs] : [signs, answers], PqlOffering.TheField(field),
            PqlHelpLine.Of(PqlSays.WhatTheFieldHolds, field.Name)), _isFinger ? null : "sign:=");
    }

    private PqlListed BehindAFieldInLetters()
    {
        var field = _caret.Field!;
        var typed = _caret.Typed.Trim();
        var said = PqlText.Same(typed);
        var signs = SignsStartingWith(said);
        PqlHelpGroup values;
        if (field.Kind == PqlKind.YesNo) values = AnswersStartingWith(said);
        else
        {
            foreach (var filter in ValuesMeantBy(field, typed))
            {
                var take = PqlPhrases.Put(_text, _caret.From, _caret.To, filter);
                Add(new PqlHelpOffer($"is:{filter}", PqlOfferKind.Condition, filter).Counted(CountOf(take.Text)), take,
                    PqlThen.IsDone, typed);
            }

            values = Group();
        }

        var startsASign = signs.Offers.Any(sign => sign.Main.StartsWith(said, StringComparison.Ordinal));
        return Listed(PqlShape.Rows, startsASign ? [signs, values] : [values, signs], PqlOffering.TheField(field),
            signs.Offers.Count + values.Offers.Count > 0
                ? null
                : PqlHelpLine.Of(PqlSays.WhatGoesBetween, field.Name, typed));
    }

    private IReadOnlyList<string> ValuesMeantBy(PqlField field, string typed)
    {
        var said = PqlText.Same(PqlOffering.BetweenItsQuotes(typed));
        if (said.Length == 0) return [];
        var all = new List<string>();
        var read = _context.Read($"{field.Name} {typed}");
        string Bare(string filter) => filter[(field.Name.Length + 1)..];
        if (read is { IsFine: true, Tree: PqlCondition condition } && condition.Field == field)
        {
            all.Add(Bare(PqlWriter.Write(condition)));
            if (condition.Op == PqlOp.Is && field.HasAnOrder && condition.Values[0] is { IsNone: false, IsAWholeSide: false })
                all.AddRange(new[] { PqlOp.AtLeast, PqlOp.AtMost }
                    .Select(op => $"{PqlOps.Written[op]} {PqlWriter.Write(field, condition.Values[0])}"));
        }
        else if (read.Problems.FirstOrDefault() is { Mistake.Kind: FilterMistakeKind.WhichSign } asks)
            all.AddRange(asks.Propose(_context.Meanings).Fixes.Select(fix => Bare(fix.Words!)));

        if (_context.Words.ValuesOf(field) != null)
            all.AddRange(_context.Mixes.Listed(field)
                .Where(value => PqlText.Same(value) is var name &&
                                (name.StartsWith(said, StringComparison.Ordinal) || name.Split(' ', '-')
                                    .Any(word => word.StartsWith(said, StringComparison.Ordinal))))
                .Select(value => $"= {PqlWriter.Write(field, _context.ValueOf(field, value))}"));
        if (_context.Words.NamesOf(field) != null)
            all.AddRange(NamesHolding(field, said).OrderByDescending(name => name.Folded.StartsWith(said, StringComparison.Ordinal))
                .ThenByDescending(name => _context.CountCalled(field, name.Folded)).Take(MostNames)
                .Select(name => $"= {PqlText.Quote(name.Written)}"));
        return all.Distinct().Take(MostMeanings).ToArray();
    }

    private IEnumerable<PqlName> NamesHolding(PqlField field, string said)
    {
        return _context.Words.NamesOf(field)!.All.Where(name => name.Folded.Contains(said, StringComparison.Ordinal));
    }

    private PqlListed BehindACondition()
    {
        var (text, caret) = (_text, _caret.Caret);
        var joiners = PqlOffering.Joiners(text, caret, caret);
        if (!_isFinger && !_isAsked) return Listed(PqlShape.Rows, [], closers: joiners);
        foreach (var joiner in joiners) Add(joiner, new PqlTake(joiner.Text!, joiner.Caret));
        if (TheConditionInFront() is { } condition)
        {
            var sign = PqlOps.Written[condition.Op is PqlOp.IsNot or PqlOp.NotIn ? PqlOp.NotIn : PqlOp.In];
            var values = string.Join(", ", condition.Values.Select(value => PqlWriter.Write(condition.Field, value)));
            var head = $"{text[..condition.Place.From]}{condition.Field.Name} {sign} ({values}, ";
            var tail = text[Math.Max(caret, condition.Place.To)..];
            Add(new PqlHelpOffer("more", PqlOfferKind.Joiner, ",") { Says = PqlHelpLine.Of(PqlSays.OneMoreValue) },
                new PqlTake(head + (string.IsNullOrWhiteSpace(tail) ? "" : $"){PqlPhrases.SpaceBefore(tail)}{tail}"),
                    head.Length));
        }

        var end = text[..caret].TrimEnd().Length;
        if (_caret.Depth > 0 && !text[caret..].TrimStart().StartsWith(')'))
            Add(new PqlHelpOffer("close", PqlOfferKind.Joiner, ")") { Says = PqlHelpLine.Of(PqlSays.ThatIsAllOfThem) },
                PqlPhrases.Put(text, end, end, ")"));
        return Lit(Listed(PqlShape.Rows, [Group()], closers: joiners), null);
    }

    private PqlTrace? TheConditionInFront()
    {
        var last = _context.Read(_text).Traces
            .LastOrDefault(trace => !trace.HasFailed && trace.Place.To <= _caret.Caret);
        return last != null && last.Field.Kind != PqlKind.YesNo && !last.Op.AsksForAPiece() &&
               (last.Op.Opposite() != null || last.Op == PqlOp.Between) &&
               string.IsNullOrWhiteSpace(_text[last.Place.To.._caret.Caret])
            ? last
            : null;
    }

    [GeneratedRegex(@"^\s*([0-9]+(?:[.:][0-9]+)*)(?:\s*[-~]\s*([0-9]+(?:[.:][0-9]+)*))?\s*\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex OneNumberOrASpan();
}
