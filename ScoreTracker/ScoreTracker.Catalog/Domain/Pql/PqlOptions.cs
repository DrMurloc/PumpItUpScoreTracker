using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlOptions
{
    private const int MostPeople = 5;
    private const int MostPeopleByName = 8;

    private static readonly (decimal? From, decimal? To)[] Scores =
        [(null, 900_000), (900_000, 950_000), (950_000, 975_000), (975_000, 990_000), (990_000, null)];

    private static readonly (decimal? From, decimal? To)[] ScoringLevels = [(null, 12), (12, 16), (16, 19), (19, 21), (21, 23), (23, null)];
    private static readonly (decimal? From, decimal? To)[] NotesPerSecond = [(null, 4), (4, 7), (7, 10), (10, 13), (13, null)];
    private static readonly (decimal? From, decimal? To)[] Notes = [(null, 300), (300, 600), (600, 900), (900, 1_200), (1_200, null)];
    private static readonly (decimal? From, decimal? To)[] Speeds = [(null, 120), (120, 140), (140, 160), (160, 180), (180, 200), (200, null)];
    private static readonly (decimal? From, decimal? To)[] Lengths = [(null, 75), (75, 100), (100, 130), (130, 180), (180, null)];
    private static readonly (decimal? From, decimal? To)[] DaysAgo = [(null, 7), (null, 30), (null, 90), (365, null)];
    private static readonly string[] Letters = ["A", "S", "SS", "SSS"];
    private static readonly string[] Grades = ["A", "AA", "AAA", "S", "SS", "SSS"];

    private readonly PqlContext _context;
    private readonly Dictionary<PqlNode, PqlChartSet> _found = new(ReferenceEqualityComparer.Instance);
    private readonly Lazy<IReadOnlyList<FilterLevel>> _named;
    private readonly PqlEngine _nobody;
    private readonly Lazy<IReadOnlyList<PqlChoices>> _offered;
    private readonly IReadOnlyList<PqlNode> _parts;
    private readonly GetFilterOptionsQuery? _question;
    private readonly string _text;

    public PqlOptions(PqlContext context, string filter, GetFilterOptionsQuery? question = null)
    {
        (_context, _question, _nobody) = (context, question, new PqlEngine(context.Mixes, PqlPlayer.Nobody));
        _text = context.Read(filter) is { IsFine: false } read
            ? PqlWriter.Write(PqlTree.WithoutTheUnread(read.Tree))
            : filter;
        _parts = PqlTree.BetweenTheOuterAnds(context.Read(_text).Tree);
        _named = new Lazy<IReadOnlyList<FilterLevel>>(() =>
            PqlLevels.NamedBy(_parts.Except(OldLevels().Own).Select(PqlEverLevel.AsNow).ToArray(), context.Mixes));
        _offered = new Lazy<IReadOnlyList<PqlChoices>>(Offered);
    }

    private PqlMixes Mixes => _context.Mixes;

    public static FilterAsOptions Answer(PqlContext context, GetFilterOptionsQuery question)
    {
        var filter = question switch
        {
            { Levels: { } levels } => PqlEverLevel.Stroke(context, question.Filter, levels),
            { Press.Kind: FilterKind.EverLevel } => PqlEverLevel.Turn(context, question.Filter),
            { Press: { } press } => new PqlOptions(context, question.Filter, question).Press(press),
            _ => question.Filter
        };
        var (options, isWhole) = (new PqlOptions(context, filter, question with { Press = null }), context.Read(filter).IsFine);
        return new FilterAsOptions(filter, isWhole || options._parts.Count > 0 ? context.HowMany(options.AllBut([])) : 0, options.Folders,
            [..options.Choices(question.Open), ..isWhole ? options.EverLevel() : []], options.Conditions(context.All)) { IsWhole = isWhole };
    }

    public IReadOnlyList<FilterFolder> Folders
    {
        get
        {
            var left = AllBut(_parts.Where(IsAboutLevels).ToArray());
            return Mixes.Folders.Select(folder => (Level: new FilterLevel(folder.Side, folder.Number), Charts: Mixes.In(folder)))
                .Select(folder => new FilterFolder(folder.Level, _context.HowManyWithoutTheSearch(folder.Charts.And(Mixes.All)),
                    _context.HowMany(folder.Charts.And(left)), _named.Value.Contains(folder.Level))).ToArray();
        }
    }

    public IReadOnlyList<FilterChoices> Choices(IReadOnlyCollection<FilterPart> open)
    {
        return _offered.Value.Where(choices => open.Contains(choices.Part)).GroupBy(choices => (choices.Part, choices.Kind))
            .Select(kind => new FilterChoices(kind.Key.Part, kind.Key.Kind, kind.SelectMany(Counted).ToArray()))
            .Select(InTheirOrder).ToArray();
    }

    private IEnumerable<FilterChoices> EverLevel()
    {
        var isOn = _parts.Any(PqlEverLevel.Is);
        if (_parts.FirstOrDefault(part => isOn ? PqlEverLevel.Is(part) : PqlEverLevel.IsNow(part)) is not { } part) yield break;
        var turned = PqlEverLevel.Turn(_context, _text);
        var brings = _context.HowMany(new PqlOptions(_context, turned).AllBut([])) - _context.HowMany(AllBut([]));
        if (isOn || brings > 0)
            yield return new FilterChoices(FilterPart.Level, FilterKind.EverLevel,
                [new FilterChoice(turned, PqlInWords.Of(part), isOn, Math.Abs(brings))]);
    }

    public IReadOnlyList<PqlHelpCondition> Conditions(PqlChartSet among, Func<PqlNode, bool>? isAQuickFilter = null)
    {
        var finished = _context.WhatCounts(_context.Read(_text).Tree);
        return PqlHelper.ConditionsOf(_context, _text, finished, among)
            .Zip(PqlTree.BetweenTheOuterAnds(finished), (condition, part) => condition with
            {
                SaidIn = SaidIn(part), IsAQuickFilter = isAQuickFilter?.Invoke(part) == true
            }).ToArray();
    }

    private FilterPart? SaidIn(PqlNode part)
    {
        if (PqlEverLevel.Is(part) || (IsAboutLevels(part) && _named.Value.Count > 0)) return FilterPart.Level;
        return PqlTree.Bare(part) is PqlCondition condition
            ? _offered.Value.Where(choices => choices.SayItAll && choices.Own.Any(own => PqlTree.Bare(own) == condition))
                .Select(choices => (FilterPart?)choices.Part).FirstOrDefault()
            : null;
    }

    public string Press(FilterPress press)
    {
        var those = _offered.Value.Where(choices => choices.Kind == press.Kind)
            .SelectMany(choices => choices.All.Select(choice => (choices.Own, Choice: choice))).ToArray();
        var pressed = those.FirstOrDefault(each => press.Choice == null ? each.Choice.IsOn : each.Choice.Pql == press.Choice);
        return pressed.Choice == null ? _text : Write(pressed.Own, pressed.Choice.Becomes);
    }

    private static FilterChoices InTheirOrder(FilterChoices choices)
    {
        return choices.Kind switch
        {
            FilterKind.Type => choices with { All = choices.All.Where(choice => choice.Count > 0 || choice.IsOn).ToArray() },
            FilterKind.Skill => choices with
            {
                All = choices.All.OrderByDescending(choice => choice.IsOn).ThenByDescending(choice => choice.Count).ToArray()
            },
            _ => choices
        };
    }

    private IEnumerable<FilterChoice> Counted(PqlChoices choices)
    {
        var others = AllBut(choices.Own);
        return choices.All.Select(choice => new FilterChoice(choice.Pql, PqlInWords.Of(choice.Means), choice.IsOn,
            _context.HowMany(_context.Find(choice.WhatItFinds).And(others))));
    }

    private string Write(IReadOnlyList<PqlNode> own, PqlNode? becomes)
    {
        var by = PqlWriter.Write(becomes);
        var written = own.Count == 0 ? PqlPhrases.Add(_context, _text, by) : PqlPhrases.PutInPlaceOf(_context, _text, own, by);
        return _context.Read(written).IsFine ? written : _text;
    }

    private IReadOnlyList<PqlChoices> Offered()
    {
        return
        [
            OldLevels(), Several(FilterPart.Type, FilterKind.Type, PqlFields.Type, PqlFields.Type.Values!.All),
            Several(FilterPart.Skills, FilterKind.Skill, PqlFields.Skill, Mixes.Listed(PqlFields.Skill)),
            People(FilterPart.SongArtist, FilterKind.SongArtist, PqlFields.Artist, _question?.SongArtist),
            People(FilterPart.StepArtist, FilterKind.StepArtist, PqlFields.StepArtist, _question?.StepArtist),
            Several(FilterPart.SongType, FilterKind.SongType, PqlFields.SongType, PqlFields.SongType.Values!.All),
            Several(FilterPart.Channel, FilterKind.Channel, PqlFields.Channel, Mixes.Listed(PqlFields.Channel)),
            ..HowHard(), ..SpeedAndLength(), ..ThroughTheMixes(), .._context.IsSignedIn ? AboutThePlayer() : []
        ];
    }

    private IEnumerable<PqlChoices> AboutThePlayer()
    {
        const FilterPart more = FilterPart.GradePlateAndLists;
        yield return PqlChoices.YourScores(Parts(condition => condition.Field == PqlFields.Passed || condition.Field == PqlFields.Played));

        foreach (var mix in new string?[] { null }.Concat(WhereTheyPassed()))
        {
            var own = Parts(condition => condition.Field == PqlFields.PassedOn && AsksAbout(condition, mix)).Take(1).ToArray();
            var value = mix == null ? PqlValue.Unknown : _context.ValueOf(PqlFields.PassedOn, mix);
            var (there, notThere) = (new PqlCondition(PqlFields.PassedOn, PqlOp.Is, [value]), new PqlCondition(PqlFields.PassedOn, PqlOp.IsNot, [value]));
            yield return PqlChoices.One(FilterPart.OtherMixes, FilterKind.PassedOn, own, mix == null ? [notThere, there] : [there, notThere]);
        }

        var hasLetters = Mixes.Each.All(mix => mix.UsesLegacyScoring());
        yield return One(more, FilterKind.Grade, PqlFields.Grade, (hasLetters ? Letters : Grades)
            .Select(grade => new PqlCondition(PqlFields.Grade, PqlOp.AtLeast, [_context.ValueOf(PqlFields.Grade, grade)])));
        if (!hasLetters)
        {
            yield return Spans(more, FilterKind.Score, PqlFields.Score, Scores);
            yield return Several(more, FilterKind.Plate, PqlFields.Plate, Mixes.Listed(PqlFields.Plate).Reverse());
        }

        yield return Several(more, FilterKind.SavedIn, PqlFields.SavedIn, PqlFields.SavedIn.Values!.All);
        if (Mixes.Each.Any(mix => mix.UsesPhoenix2Pumbility()))
            yield return Several(more, FilterKind.CountsIn, PqlFields.CountsIn, PqlFields.CountsIn.Values!.All);
        yield return Spans(more, FilterKind.RecordedDays, PqlFields.RecordedDays, DaysAgo);
    }

    private IEnumerable<PqlChoices> HowHard()
    {
        const FilterPart part = FilterPart.HowHard;
        if (IsKnown(PqlFields.PassDifficulty))
            yield return Several(part, FilterKind.PassDifficulty, PqlFields.PassDifficulty, PqlFields.PassDifficulty.Values!.All);
        if (IsKnown(PqlFields.ScoreDifficulty))
            yield return Several(part, FilterKind.ScoreDifficulty, PqlFields.ScoreDifficulty, PqlFields.ScoreDifficulty.Values!.All);
        if (IsKnown(PqlFields.ScoringLevel)) yield return Spans(part, FilterKind.ScoringLevel, PqlFields.ScoringLevel, ScoringLevels);
        yield return Spans(part, FilterKind.Nps, PqlFields.Nps, NotesPerSecond);
        if (IsKnown(PqlFields.NoteCount)) yield return Spans(part, FilterKind.NoteCount, PqlFields.NoteCount, Notes);
    }

    private IEnumerable<PqlChoices> SpeedAndLength()
    {
        const FilterPart part = FilterPart.SpeedAndLength;
        yield return Spans(part, FilterKind.Bpm, PqlFields.Bpm, Speeds);
        yield return YesOrNo(part, FilterKind.BpmChanges, PqlFields.BpmChanges, true, false);
        yield return Spans(part, FilterKind.Duration, PqlFields.Duration, Lengths);
    }

    private IEnumerable<PqlChoices> ThroughTheMixes()
    {
        const FilterPart part = FilterPart.ThroughTheMixes;
        yield return YesOrNo(part, FilterKind.Debut, PqlFields.Debut, true);
        yield return Several(part, FilterKind.Change, PqlFields.Change, PqlFields.Change.Values!.All);
        if (!Mixes.AreSeveral && Mixes.VersionsOf(Mixes.Newest).All is { Count: > 1 } versions)
        {
            var newestFirst = versions.Reverse().ToArray();
            yield return Several(part, FilterKind.Version, PqlFields.Version, newestFirst);
            yield return One(part, FilterKind.UpToVersion, PqlFields.Version, newestFirst.Select(version =>
                new PqlCondition(PqlFields.Version, PqlOp.AtMost, [_context.ValueOf(PqlFields.Version, version)])));
        }

        var mixes = Enum.GetValues<MixEnum>().InReadingOrder().Select(mix => PqlFields.MixNames[mix])
            .Where(Mixes.SomebodyHasTheChartsOf).ToArray();
        yield return Several(part, FilterKind.DebutMix, PqlFields.DebutMix, mixes);
        foreach (var mix in mixes)
        {
            var value = _context.ValueOf(PqlFields.OnMix, mix);
            yield return PqlChoices.YesThenNo(part, FilterKind.OnMix,
                Parts(condition => condition.Field == PqlFields.OnMix && AsksAbout(condition, mix)).Take(1).ToArray(),
                new PqlCondition(PqlFields.OnMix, PqlOp.Is, [value]), new PqlCondition(PqlFields.OnMix, PqlOp.IsNot, [value]));
        }
    }

    private PqlChoices OldLevels()
    {
        var own = Parts(condition => condition.Field == PqlFields.Level && condition.Op is PqlOp.Is or PqlOp.In &&
                                     condition.Values.All(value => value.IsAWholeSide && value.First.Level!.Value.Side.OldName() != null));
        return PqlChoices.Several(FilterPart.Level, FilterKind.OldLevel, PqlFields.Level, own.Take(1).ToArray(),
            PqlOffering.OldNames(_context, PqlFields.Level).Select(level => new PqlValue(PqlAtom.Of(level))));
    }

    private PqlChoices People(FilterPart part, FilterKind kind, PqlField field, string? typed)
    {
        var own = AnswersTo(field);
        var picked = own.Select(PqlTree.Bare).OfType<PqlCondition>().SelectMany(condition => condition.Values)
            .Where(value => value.First.Name != null).ToArray();
        var pressed = _question?.Press is { Choice: { } choice } press && press.Kind == kind &&
                      _context.Read(choice).Tree is PqlCondition { Values: [{ First.Name: not null } one] }
            ? [one]
            : Array.Empty<PqlValue>();
        return PqlChoices.Several(part, kind, field, own, picked.Concat(pressed)
            .Concat(_question?.Open.Contains(part) == true ? MostOfWhatIsLeft(field, own, picked, typed) : [])
            .DistinctBy(value => PqlText.Same(value.First.Name!)));
    }

    private IEnumerable<PqlValue> MostOfWhatIsLeft(PqlField field, IReadOnlyCollection<PqlNode> own, IReadOnlyCollection<PqlValue> picked,
        string? typed)
    {
        var (words, left) = (NameLetters.WordsOf(PlainSearch.WhatIsRead(typed)), AllBut(own));
        var names = picked.Select(value => PqlText.Same(value.First.Name!)).ToHashSet();
        return Mixes.PeopleBehind(field).Where(person => !names.Contains(PqlText.Same(person.Name)))
            .Where(person => words.Count == 0 || person.KnownAs.Any(name => name.Fits(words)))
            .Select(person => (person.Name, HowMany: _context.HowMany(person.Charts.And(left)))).Where(person => person.HowMany > 0)
            .OrderByDescending(person => person.HowMany).ThenBy(person => person.Name, StringComparer.Ordinal)
            .Take(Math.Max(0, (words.Count == 0 ? MostPeople : MostPeopleByName) - picked.Count))
            .Select(person => _context.ValueOf(field, person.Name));
    }

    private PqlChoices Several(FilterPart part, FilterKind kind, PqlField field, IEnumerable<string> names)
    {
        return PqlChoices.Several(part, kind, field, AnswersTo(field), names.Select(name => _context.ValueOf(field, name)));
    }

    private PqlChoices One(FilterPart part, FilterKind kind, PqlField field, IEnumerable<PqlCondition> offered)
    {
        return PqlChoices.One(part, kind, AnswersTo(field), offered);
    }

    private PqlChoices YesOrNo(FilterPart part, FilterKind kind, PqlField field, params bool[] answers)
    {
        return PqlChoices.One(part, kind, Parts(condition => condition.Field == field),
            answers.Select(yes => PqlChoices.YesOrNo(field, yes)));
    }

    private PqlChoices Spans(FilterPart part, FilterKind kind, PqlField field, IEnumerable<(decimal? From, decimal? To)> spans)
    {
        return One(part, kind, field, spans.Select(span => span switch
        {
            (null, { } to) => new PqlCondition(field, PqlOp.AtMost, [new PqlValue(PqlAtom.Of(to))]),
            ({ } from, null) => new PqlCondition(field, PqlOp.AtLeast, [new PqlValue(PqlAtom.Of(from))]),
            var (from, to) => new PqlCondition(field, PqlOp.Between, [new PqlValue(PqlAtom.Of(from!.Value), PqlAtom.Of(to!.Value))])
        }));
    }

    private IReadOnlyList<PqlNode> AnswersTo(PqlField field)
    {
        var said = Parts(condition => condition.Field == field && (condition.Op is PqlOp.Is or PqlOp.In || condition.Op.NeedsAnOrder()));
        return field.HasAnOrder && !field.HoldsSeveral ? said : said.Take(1).ToArray();
    }

    private IReadOnlyList<PqlNode> Parts(Func<PqlCondition, bool> which)
    {
        return _parts.Where(part => PqlTree.Bare(part) is PqlCondition condition && which(condition)).ToArray();
    }

    private static bool AsksAbout(PqlCondition condition, string? mix)
    {
        return condition.Op.AsksForTheWhole() && condition.Values is [{ IsASpan: false } value] && value.IsNone == (mix == null) &&
               (mix == null || value.First.Name == mix);
    }

    private IEnumerable<string> WhereTheyPassed()
    {
        var named = Parts(condition => condition.Field == PqlFields.PassedOn && condition.Values is [{ IsNone: false, IsASpan: false }])
            .Select(PqlTree.Bare).OfType<PqlCondition>().Select(condition => condition.Values[0].First.Name!).ToHashSet();
        var passed = _context.Player.PassedOn.Values.SelectMany(mixes => mixes).Concat(named).ToHashSet();
        return Enum.GetValues<MixEnum>().InReadingOrder().Where(mix => Mixes.AreSeveral || mix != Mixes.Newest ||
                                                                       named.Contains(PqlFields.MixNames[mix]))
            .Select(mix => PqlFields.MixNames[mix]).Where(passed.Contains);
    }

    private bool IsKnown(PqlField field)
    {
        return Mixes.Fields.Contains(field);
    }

    private bool IsAboutLevels(PqlNode part)
    {
        return PqlLevels.IsAboutLevels(PqlEverLevel.AsNow(part), Mixes, _nobody);
    }

    private PqlChartSet AllBut(IReadOnlyCollection<PqlNode> own)
    {
        return _parts.Where(part => !own.Contains(part)).Select(Find).Aggregate(_context.All, (one, other) => one.And(other));
    }

    private PqlChartSet Find(PqlNode part)
    {
        return _found.TryGetValue(part, out var charts) ? charts : _found[part] = _context.Find(part);
    }
}
