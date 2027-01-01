using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlSurprises
{
    private const int MostWaysOut = 2;
    private const int MostTried = 8;

    private readonly bool _cameByLink;
    private readonly IReadOnlyList<PqlCondition> _conditions;
    private readonly PqlContext _context;
    private readonly PqlChartSet _found;
    private readonly PqlReading _read;
    private readonly string _text;
    private readonly IReadOnlyList<PqlNode> _top;
    private readonly PqlNode _tree;

    private PqlSurprises(PqlContext context, string text, PqlReading read, bool cameByLink)
    {
        _context = context;
        _text = text;
        _read = read;
        _cameByLink = cameByLink;
        _tree = read.Tree!;
        _found = context.Find(_tree);
        _conditions = PqlTree.ConditionsOf(_tree).ToArray();
        _top = PqlTree.BetweenTheOuterAnds(_tree);
    }

    public static PqlHelpSurprise? In(PqlContext context, string text, bool cameByLink)
    {
        var read = context.Read(text);
        return read is { IsFine: true, Tree: not null }
            ? new PqlSurprises(context, text, read, cameByLink).InOrder().FirstOrDefault()
            : null;
    }

    private IEnumerable<PqlHelpSurprise> InOrder()
    {
        return new[]
        {
            IsAboutYou, AnotherWayToReadIt, () => NotCoversSeveral(_tree), () => TwoAnswers(_tree), EveryChartFits,
            AnotherMixHasIt, NobodyHasItYet, LevelsHadNames, NothingLikeItHere, NothingFits, OtherTypesCameAlong,
            SomeAreLeftOut, SomeChangeSpeed, ExactlyThisNumber, AsksAboutYou
        }.Select(look => look()).OfType<PqlHelpSurprise>();
    }

    private static PqlHelpLine Line(PqlSays says, params int[] charts)
    {
        return new PqlHelpLine(says) { Numbers = charts.Select(number => (decimal)number).ToArray() };
    }

    private PqlHelpMend With(PqlCondition condition, string by)
    {
        return _context.Mend(PqlMendWords.Itself, by, Replaced(condition.Place, by));
    }

    private string Replaced(PqlPlace place, string by)
    {
        return _text[..place.From] + by + _text[place.To..];
    }

    private PqlHelpSurprise? IsAboutYou()
    {
        if (!_context.LeavesOutThePlayer) return null;
        var fields = _conditions.Where(condition => condition.Field.AboutThePlayer).Select(condition => condition.Field.Name)
            .Distinct().ToArray();
        return fields.Length == 0 ? null : new PqlHelpSurprise(PqlHelpLine.Of(PqlSays.IsAboutYou, fields), []);
    }

    private PqlHelpSurprise? AnotherWayToReadIt()
    {
        if (!PqlWriter.MixesAndWithOr(_tree)) return null;
        var seen = new List<PqlChartSet> { _found };
        var ways = new List<PqlHelpMend>();
        foreach (var andsComeFirst in new[] { false, true })
        {
            var brackets = PqlWriter.BracketsAround(_tree, andsComeFirst);
            var filter = PqlWriter.Tidy(new PqlSource(PqlWriter.Apply(_text, _read.Edits.Concat(brackets)),
                _context.Words));
            var read = _context.Read(filter);
            if (!read.IsFine) continue;
            var charts = _context.Find(read.Tree);
            if (seen.Any(charts.IsTheSameAs)) continue;
            seen.Add(charts);
            ways.Add(_context.Mend(PqlMendWords.Itself, filter, filter));
        }

        return ways.Count switch
        {
            0 => null,
            1 => new PqlHelpSurprise(Line(PqlSays.ReadLeftToRight, _found.Count, ways[0].Count!.Value), ways),
            _ => new PqlHelpSurprise(Line(PqlSays.ReadLeftToRightOfThree, _found.Count), ways)
        };
    }

    private PqlHelpSurprise? NotCoversSeveral(PqlNode node)
    {
        if (node is PqlNot { Of: PqlGroup { HasItsBrackets: false, Items.Count: > 1 } group } not)
        {
            var first = group.Items[0];
            var by = PqlTree.Bare(first) is PqlCondition condition &&
                     (condition.Field.Kind == PqlKind.YesNo || condition.Op.Opposite() != null)
                ? PqlWriter.Write(PqlMeanings.TurnedRound(condition))
                : $"(not {_text[first.Place.From..first.Place.To]})";
            var filter = _context.Read(Replaced(new PqlPlace(not.Place.From, first.Place.To), by)).Kept;
            if (_context.Read(filter) is { IsFine: true } read && _context.Find(read.Tree) is var charts &&
                !charts.IsTheSameAs(_found))
                return new PqlHelpSurprise(Line(PqlSays.NotCoversAllThatFollows, charts.Count),
                    [_context.Mend(PqlMendWords.Itself, by, filter)]);
        }

        return Inside(node).Select(NotCoversSeveral).OfType<PqlHelpSurprise>().FirstOrDefault();
    }

    private static IEnumerable<PqlNode> Inside(PqlNode node)
    {
        return node switch
        {
            PqlNot not => [not.Of],
            PqlGroup group => group.Items,
            _ => []
        };
    }

    private PqlHelpSurprise? TwoAnswers(PqlNode node)
    {
        if (node is PqlGroup { Mixes: false, Joins.Count: > 0 } group && TwoAnswersIn(group) is { } surprise)
            return surprise;
        return Inside(node).Select(TwoAnswers).OfType<PqlHelpSurprise>().FirstOrDefault();
    }

    private PqlHelpSurprise? TwoAnswersIn(PqlGroup group)
    {
        var bothHaveToFit = group.Joins[0].IsAnd;
        var perField = group.Items.Select(PqlTree.Bare).OfType<PqlCondition>()
            .Where(condition => HasOneAnswer(condition.Field) && (bothHaveToFit
                ? condition.Op is PqlOp.Is or PqlOp.In or PqlOp.Between
                : condition.Op is PqlOp.IsNot or PqlOp.NotIn))
            .GroupBy(condition => condition.Field).Select(those => those.ToArray()).Where(those => those.Length > 1);
        foreach (var those in perField)
        {
            var charts = those.Select(_context.Find)
                .Aggregate((one, other) => bothHaveToFit ? one.And(other) : one.Or(other));
            if (charts.Count != (bothHaveToFit ? 0 : _context.All.Count)) continue;
            var field = those[0].Field;
            var either = new PqlCondition(field, bothHaveToFit ? PqlOp.In : PqlOp.NotIn,
                those.SelectMany(condition => condition.Values).ToArray());
            PqlLevels.Shorten(either);
            var by = PqlWriter.Write(either);
            var place = those[0].Place;
            var rest = PqlPhrases.CutAll(_context, _text, those.Skip(1).Select(condition => condition.Place));
            var mend = _context.Mend(PqlMendWords.Itself, by, rest[..place.From] + by + rest[place.To..]);
            return new PqlHelpSurprise(
                bothHaveToFit ? PqlHelpLine.Of(PqlSays.TwoAnswers, field.Name) : Line(PqlSays.EveryChartFits), [mend]);
        }

        return null;
    }

    private static bool HasOneAnswer(PqlField field)
    {
        return field != PqlFields.Bpm && !field.HoldsSeveral && field.Kind is not (PqlKind.YesNo or PqlKind.Text);
    }

    private PqlHelpSurprise? EveryChartFits()
    {
        return _found.Count > 0 && _found.Count == _context.All.Count
            ? new PqlHelpSurprise(Line(PqlSays.EveryChartFits), [])
            : null;
    }

    private PqlHelpSurprise? AnotherMixHasIt()
    {
        return _conditions.Select(OnlyOnAnotherMix).OfType<string>()
            .Select(value => new PqlHelpSurprise(PqlHelpLine.Of(PqlSays.AnotherMixHas, value), [])).FirstOrDefault();
    }

    private string? OnlyOnAnotherMix(PqlCondition condition)
    {
        if (condition.Op.LeavesOut()) return null;
        if (condition.Field == PqlFields.Level)
            return condition.Values.Where(value => value.First.Level?.Side is { } side &&
                                                   ((side.OneType() is { } type && _context.Mixes.Of(type) == null) ||
                                                    (side.OldName() is { } name &&
                                                     _context.Mixes.LevelsOf(PqlFields.Level)
                                                         .All(level => level.Side.OldName() != name))))
                .Select(value => PqlWriter.Write(PqlFields.Level, value.First)).FirstOrDefault();
        if (condition.Field.Kind != PqlKind.Choice || condition.Op.AsksForAPiece()) return null;
        return condition.Values.Where(value => value.First.Name is { } name && !value.IsNone &&
                                               !_context.Mixes.Listed(condition.Field).Contains(name))
            .Select(value => PqlWriter.Write(condition.Field, value.First)).FirstOrDefault();
    }

    private PqlHelpSurprise? NobodyHasItYet()
    {
        if (!_context.OffersEveryMix) return null;
        return _conditions.Where(condition => condition.Field.HoldsMixes && condition.Op.AsksForTheWhole() &&
                                              !condition.Op.LeavesOut())
            .SelectMany(condition => condition.Values).Where(value => value is { IsNone: false, IsASpan: false })
            .Where(value => !_context.Mixes.SomebodyHasTheChartsOf(value.First.Name!))
            .Select(value => new PqlHelpSurprise(
                PqlHelpLine.Of(PqlSays.NobodyHasItsCharts, PqlWriter.Write(PqlFields.OnMix, value)), []))
            .FirstOrDefault();
    }

    private PqlHelpSurprise? LevelsHadNames()
    {
        if (_found.Count > 0 || !_context.Mixes.AreSeveral || !_context.Mixes.Each.All(mix => mix.HasTheOldScale()))
            return null;
        return _conditions.FirstOrDefault(condition =>
            condition.Field == PqlFields.Level && condition.Values[0].First.Level is { } level &&
            level.Side.OldName() == null) is { } byNumber
            ? new PqlHelpSurprise(Line(PqlSays.LevelsHadNames),
                new[] { PqlSide.Normal, PqlSide.Hard, PqlSide.Crazy }
                    .Select(name => With(byNumber, $"{PqlFields.Level.Name} = {PqlSides.Letters(name)}")).ToArray())
            : null;
    }

    private PqlHelpSurprise? NothingLikeItHere()
    {
        if (_found.Count > 0) return null;
        return _conditions.Where(condition => !condition.Op.LeavesOut() && _context.Find(condition).Count == 0)
            .Select(NothingLikeItHere).OfType<PqlHelpSurprise>().FirstOrDefault();
    }

    private PqlHelpSurprise? NothingLikeItHere(PqlCondition condition)
    {
        var (field, mixes) = (condition.Field, _context.Mixes);
        if (field == PqlFields.Version && condition.Values[0] is { IsNone: false } version &&
            !condition.Op.AsksForAPiece() &&
            !mixes.Each.Any(mix => mixes.VersionsOf(mix).HasOneLike(version.First.Name!)))
            return OnlyOnAnotherMix(version);
        if (!_context.OffersEveryMix) return null;
        if (field == PqlFields.Score && mixes.Each.All(mix => mix.UsesLegacyScoring()))
            return new PqlHelpSurprise(Line(PqlSays.LettersAndNoScores),
                [With(condition, $"{PqlFields.Grade.Name} >= 'S'")]);
        return !field.AboutThePlayer && !PqlFieldHelp.Of(field).LacksItOnPurpose && !mixes.Fields.Contains(field)
            ? new PqlHelpSurprise(PqlHelpLine.Of(PqlSays.NobodyKnows, field.Name), [])
            : null;
    }

    private PqlHelpSurprise OnlyOnAnotherMix(PqlValue version)
    {
        var written = PqlWriter.Write(PqlFields.Version, version with { Last = null });
        if (!_context.OffersEveryMix) return new PqlHelpSurprise(PqlHelpLine.Of(PqlSays.AnotherMixHas, written), []);
        var had = Enum.GetValues<MixEnum>().InReadingOrder()
            .First(mix => _context.Mixes.VersionsOf(mix).IsHere(version.First.Name!));
        return new PqlHelpSurprise(PqlHelpLine.Of(PqlSays.AnotherMixHadIt, written, PqlFields.MixNames[had]), []);
    }

    private PqlHelpSurprise? NothingFits()
    {
        if (_found.Count > 0) return null;
        if (_conditions.FirstOrDefault(condition => condition is
            {
                Field.Kind: PqlKind.Text, Op: PqlOp.Is, Values: [{ IsNone: false }]
            } && _context.Find(condition).Count == 0) is { } name) return NobodyIsCalled(name);
        if (_conditions.FirstOrDefault(IsAboveTheLastLevel) is { } level)
        {
            var asked = level.Values[0].First.Level!.Value;
            var last = asked with { Number = _context.Words.LastLevelOf(asked.Side) };
            return new PqlHelpSurprise(
                PqlHelpLine.Of(PqlSays.NoSuchLevelOnTheMix, asked.ToString(), last.ToString()),
                [
                    With(level, PqlWriter.Write(new PqlCondition(PqlFields.Level, PqlOp.Is,
                        [new PqlValue(PqlAtom.Of(last))])))
                ]);
        }

        var ways = (_top.Count < 2 ? [] : _top).Take(MostTried)
            .Select(part => (Part: part, Mend: _context.Mend(PqlMendWords.Without, PqlWriter.Write(part),
                PqlPhrases.Drop(_read.Source!, part.Place))))
            .Where(way => way.Mend.Count > 0)
            .OrderBy(way => PqlTree.Bare(way.Part) is PqlCondition { Field.Kind: PqlKind.Level })
            .ThenByDescending(way => way.Mend.Count)
            .Select(way => way.Mend).Take(MostWaysOut).ToArray();
        return ways.Length == 0
            ? new PqlHelpSurprise(Line(PqlSays.NoChartFits), [])
            : new PqlHelpSurprise(Line(PqlSays.NothingFitsAllOfIt, ways[0].Count!.Value) with { Pql = [ways[0].Pql] },
                ways);
    }

    private bool IsAboveTheLastLevel(PqlCondition condition)
    {
        return condition.Field == PqlFields.Level && !condition.AsksWhetherKnown &&
               condition.Values[0].First.Level is { IsWholeSide: false } level && level.Side.IsAFolder() &&
               level.Number > _context.Words.LastLevelOf(level.Side) && _context.Find(condition).Count == 0;
    }

    private PqlHelpSurprise NobodyIsCalled(PqlCondition condition)
    {
        var (field, name) = (condition.Field, condition.Values[0].First.Name!);
        var piece = new PqlCondition(field, PqlOp.Contains, condition.Values);
        var instead = _context.Find(piece).Count > 0
            ? [piece]
            : PqlNearness.Nearest(name, _context.Words.NamesOf(field)!.All, known => [known.Written], MostWaysOut)
                .Select(known => new PqlCondition(field, PqlOp.Is, [new PqlValue(PqlAtom.Of(known.Written))]));
        return new PqlHelpSurprise(
            PqlHelpLine.Of(field == PqlFields.Song ? PqlSays.NoSongCalledJust : PqlSays.NoArtistCalledJust,
                PqlText.Quote(name)), instead.Select(other => With(condition, PqlWriter.Write(other))).ToArray());
    }

    private PqlHelpSurprise? OtherTypesCameAlong()
    {
        if (_conditions.Any(condition => condition.Field == PqlFields.Type)) return null;
        foreach (var condition in _conditions.Where(condition =>
                     condition.Field == PqlFields.Level && !condition.AsksWhetherKnown && !condition.Op.LeavesOut()))
        {
            var here = _found.And(_context.Find(condition));
            var types = PqlFields.TypeNames.Keys.Where(type => CameAlong(type, condition))
                .Select(type => (Name: PqlFields.TypeNames[type],
                    Charts: _context.Mixes.Of(type) is { } those ? here.CountWith(those) : 0))
                .Where(type => type.Charts > 0).ToArray();
            if (types.Length == 0) continue;
            var names = types.Select(type => type.Name).ToArray();
            var without = new PqlCondition(PqlFields.Type, names.Length > 1 ? PqlOp.NotIn : PqlOp.IsNot,
                names.Select(name => new PqlValue(PqlAtom.Of(name))).ToArray());
            var by = $"{PqlWriter.Write(condition)} and {PqlWriter.Write(without)}";
            if (_top.All(part => PqlTree.Bare(part) != condition)) by = $"({by})";
            return new PqlHelpSurprise(Line(PqlSays.TheseAreOtherTypes, types.Sum(type => type.Charts)) with
            {
                Pql = names
            }, [With(condition, by)]);
        }

        return null;
    }

    private bool CameAlong(ChartType type, PqlCondition condition)
    {
        var own = type.Category() switch
        {
            ChartTypeCategory.Single => ChartType.Single,
            ChartTypeCategory.Double => ChartType.Double,
            _ => ChartType.CoOp
        };
        return type != own && _context.Mixes.Of(own) != null && condition.Values.Any(value =>
            value.First.Level is { } level && level.Side == PqlSides.Of(type.Category()));
    }

    private PqlHelpSurprise? SomeAreLeftOut()
    {
        if (_found.Count == 0) return null;
        var missing = _conditions.Select(condition => condition.Field).Distinct()
            .Where(field => !PqlFieldHelp.Of(field).LacksItOnPurpose)
            .Select(field => (Field: field, Charts: MissingFor(field)))
            .Where(each => each.Charts > 0)
            .OrderByDescending(each => each.Charts);
        foreach (var (field, charts) in missing)
        {
            var own = _conditions.Where(condition => condition.Field == field && !condition.Op.LeavesOut()).ToArray();
            if (field.AboutThePlayer && !own.Any(condition =>
                    PqlFieldHelp.Of(field).CouldMeanTheUnplayed?.Invoke(condition.Op) == true)) continue;
            if (field.Kind == PqlKind.YesNo && own.Length == 1) continue;
            return new PqlHelpSurprise(
                Line(field.AboutThePlayer ? PqlSays.MoreHaveNoneOfYours : PqlSays.MoreMightFit, charts) with
                {
                    Pql = [field.Name]
                }, own.Length > 1 ? [] : [With(own[0], WithTheUnknown(own[0]))]);
        }

        return null;
    }

    private int MissingFor(PqlField field)
    {
        var lacking = _context.All.Without(_context.Known(field));
        if (lacking.Count == 0) return 0;
        var would = _context.Find(_tree, condition => condition.Field == field && !condition.Op.LeavesOut()
            ? _context.Find(condition).Or(lacking)
            : _context.Find(condition));
        return would.Without(_found).CountWith(lacking);
    }

    private static string WithTheUnknown(PqlCondition condition)
    {
        return condition.Op is PqlOp.Is or PqlOp.In or PqlOp.Between
            ? PqlWriter.Write(new PqlCondition(condition.Field, PqlOp.In, [..condition.Values, PqlValue.Unknown]))
            : $"({PqlWriter.Write(condition)} or {condition.Field.Name} = none)";
    }

    private PqlHelpSurprise? SomeChangeSpeed()
    {
        foreach (var condition in _conditions.Where(condition =>
                     condition.Field == PqlFields.Bpm && condition.Op.NeedsAnOrder()))
        {
            var column = _context.Column(PqlFields.Bpm);
            var (low, high) = ((double)condition.Values[0].First.Number,
                (double)(condition.Values[0].Last ?? condition.Values[0].First).Number);
            var others = PqlChartSet.Of(column.Size, chart => condition.Op switch
            {
                PqlOp.AtMost => column.High(chart) > high,
                PqlOp.Below => column.High(chart) >= high,
                PqlOp.AtLeast => column.Low(chart) < low,
                PqlOp.Above => column.Low(chart) <= low,
                _ => column.Low(chart) < low || column.High(chart) > high
            });
            var charts = _found.And(_context.Find(condition)).CountWith(others);
            if (charts == 0) continue;
            return new PqlHelpSurprise(Line(PqlSays.TheseChangeSpeed, charts), [With(condition, AllTheWay(condition))]);
        }

        return null;
    }

    private string AllTheWay(PqlCondition condition)
    {
        string Written(PqlField field, PqlOp op, PqlAtom number) =>
            PqlWriter.Write(new PqlCondition(field, op, [new PqlValue(number)]));
        var value = condition.Values[0];
        if (value.Last is not { } last)
            return Written(condition.Op is PqlOp.Below or PqlOp.AtMost ? PqlFields.FastestBpm : PqlFields.SlowestBpm,
                condition.Op, value.First);
        var both =
            $"{Written(PqlFields.SlowestBpm, PqlOp.AtLeast, value.First)} and {Written(PqlFields.FastestBpm, PqlOp.AtMost, last)}";
        return PqlTree.Bare(_tree) is PqlGroup group && group.Joins.Any(join => !join.IsAnd) ? $"({both})" : both;
    }

    private PqlHelpSurprise? ExactlyThisNumber()
    {
        foreach (var condition in _conditions.Where(condition =>
                     condition is { Op: PqlOp.Is, Field.Decimals: 1, Values: [{ IsNone: false }] }))
        {
            var number = condition.Values[0].First.Number;
            if (number != Math.Floor(number)) continue;
            var (whole, last) = (PqlText.Number(number), $"{PqlText.Number(number)}.9");
            var mend = With(condition, $"{condition.Field.Name} between {whole}-{last}");
            if (mend.Count is { } charts && charts > _found.Count)
                return new PqlHelpSurprise(Line(PqlSays.ThatIsExactly, charts) with
                {
                    Pql = [$"{whole}.0", whole, last]
                }, [mend]);
        }

        return null;
    }

    private PqlHelpSurprise? AsksAboutYou()
    {
        return _cameByLink && _conditions.Any(condition => condition.Field.AboutThePlayer)
            ? new PqlHelpSurprise(Line(PqlSays.AsksAboutYou), [])
            : null;
    }
}
