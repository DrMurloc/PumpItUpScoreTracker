using System.Text.RegularExpressions;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Storybook;

public static partial class SampleHelp
{
    public const string Mine = "level between S20-S22 and passed = false";
    public const string Long = "level in (S20-S22, D21-D23) and songType = 'Arcade' and channel <> 'R!SE Vol.1' and duration <= 2:15 and skill notin ('Hands', 'Splits') and (passDifficulty between 'Easy'-'Hard' or passDifficulty = none)";

    private const int AllCharts = 4940;
    private const string And = " and ";
    private const string Typed = "s20-22 ";
    private const string AsItIsKept = "level between S20-S22 ";

    private static readonly string[] Signs = ["=", "<>", "between", ">=", ">", "in", "<=", "<", "notin"];
    private static readonly string[] FewSigns = ["=", "<>", "in", "notin"];
    private static readonly string[] SignsForNames = ["=", "<>", "in", "notin", "contains", "notcontains", "like", "notlike"];

    private static readonly IReadOnlyDictionary<string, string> WhatSignsSay = new Dictionary<string, string>
    {
        ["="] = "is", ["<>"] = "isn’t", ["between"] = "from … to …", [">="] = "this or more", [">"] = "more", ["in"] = "one of these", ["<="] = "this or less", ["<"] = "less", ["notin"] = "none of these",
        ["contains"] = "has this in it", ["notcontains"] = "doesn’t have it", ["like"] = "fits a pattern", ["notlike"] = "doesn’t fit it"
    };

    private static readonly IReadOnlyList<(string Name, string Artist, string Picture, int Charts)> SongsWithLo =
    [
        ("Love is a Danger Zone", "BanYa", "LoveisaDangerZone", 41), ("Love is a Danger Zone(Cranky Mix)", "BanYa & Cranky", "LoveisaDangerZoneCrankyMix", 10), ("Love is a Danger Zone pt. 2", "BanYa", "LoveisaDangerZonept2", 10),
        ("Love Witch", "SHK", "LoveWitch", 8), ("Lohxia", "The Musical Ghost", "Lohxia", 7), ("Log In", "SHK", "LogIn", 7)
    ];

    private static readonly int[] TwistsOnSingles = [7, 7, 13, 29, 24, 33, 38, 56, 36, 44, 52, 54, 28, 27, 44, 52, 70, 47, 44, 37, 40, 27, 11, 8, 3, 1];

    private static readonly IReadOnlyDictionary<string, Prepared> Answers = Prepare();

    public static IReadOnlyList<FolderCount> LeftBy(string filter)
    {
        var twists = filter.Contains("skill = 'Twists'", StringComparison.Ordinal);
        return SampleLevels.Of(MixEnum.Phoenix2).Select(folder => !twists ? folder : folder with { Left = folder.Folder.Type == ChartType.Single ? TwistsOnSingles[folder.Folder.Level!.Value - 1] : 0 }).ToArray();
    }

    public static IReadOnlySet<Folder> LevelsIn(string filter) => Spans().Matches(filter).SelectMany(span => Enumerable.Range(int.Parse(span.Groups["from"].Value), int.Parse(span.Groups["to"].Success ? span.Groups["to"].Value : span.Groups["from"].Value) - int.Parse(span.Groups["from"].Value) + 1).Select(level => new Folder(ChartType.Single, level))).ToHashSet();

    public static string For(IReadOnlySet<Folder> levels)
    {
        var all = levels.Where(level => level.Type == ChartType.Single).Select(level => level.Level ?? 0).DefaultIfEmpty(20).ToArray();
        return all.Min() == all.Max() ? $"level = S{all.Min()}" : $"level between S{all.Min()}-S{all.Max()}";
    }

    public static Task<FilterHelp> AnswerAsync(FilterQuestion question, CancellationToken token) => Task.FromResult(Answer(question));

    public static Func<FilterQuestion, CancellationToken, Task<FilterHelp>> AsIf(FilterPlace? pressed = null, bool finger = false, string? opened = null, bool showsFields = false) => (question, _) =>
        Task.FromResult(Answer(question with { Caret = question.Text.Length, Pressed = pressed, Finger = finger, Search = showsFields ? "" : null, Opened = opened }));

    public static FilterHelp Answer(FilterQuestion question)
    {
        var (text, caret) = (question.Text, question.Caret);
        FilterText? writes = null;
        if (question.Before != null && text.IndexOf(Typed, StringComparison.OrdinalIgnoreCase) is var at and >= 0 && caret >= at + Typed.Length)
        {
            text = text[..at] + AsItIsKept + text[(at + Typed.Length)..];
            writes = new FilterText(text, caret.Value + AsItIsKept.Length - Typed.Length);
        }

        var finished = question.Wish == FilterWish.Next && !text.EndsWith(' ') ? $"{text} " : text;
        var known = Answers.GetValueOrDefault(finished) ?? Answers.GetValueOrDefault(text);
        var help = known == null ? Unknown(text) : new FilterHelp(text, PiecesOf(text))
        {
            Ahead = known.Ahead, Whole = known.Whole, IsWhole = known.IsWhole, Count = known.Count, Words = known.Words, Note = known.Note, Example = text.Length == 0 ? "level between S20-S23" : null,
            Wrong = !known.IsWhole && (caret == null || question.Wish == FilterWish.Run) ? NotFinished(text) : null, Next = known.IsWhole && known.Whole.Length > 0 && !text.EndsWith(And, StringComparison.Ordinal) ? Joiners(known.Whole) : []
        };
        if (question.Wish == FilterWish.Run) writes = help.IsWhole ? new FilterText(help.Whole, help.Whole.Length) : GoesOnAt(text, help);
        if (writes != null) help = help with { Text = writes.Text, Pieces = PiecesOf(writes.Text), Writes = writes, Ahead = help.IsWhole && question.Wish == FilterWish.Run ? "" : help.Ahead };
        if (question.Wish == FilterWish.Run && !help.IsWhole) known = Answers.GetValueOrDefault(writes!.Text);
        var isAtItsEnd = caret == text.TrimEnd().Length || caret == text.Length || question.Wish == FilterWish.Run;
        return help with
        {
            List = caret == null ? null : question.Pressed is { } pressed && pressed.From < pressed.To ? AfterAPress(text, pressed) : isAtItsEnd ? known?.List?.Invoke(question) ?? ListFor(text, known, question) : null,
            Facts = question.Search == null ? null : Facts(text, question.Search, question.Opened)
        };
    }

    public static IReadOnlyList<FilterPiece> Line(string words) => words.Split('`').SelectMany((part, at) => at % 2 == 0 ? part.Length == 0 ? [] : [new FilterPiece(part)] : PiecesOf(part)).ToArray();

    public static IReadOnlyList<FilterPiece> PiecesOf(string text) => Piece().Matches(text).Select(match => new FilterPiece(match.Value, InkOf(match.Value)) { Side = SideOf(match.Value) }).ToArray();

    [GeneratedRegex(@"\s+|'[^']*'?|[(),]|<>|[<>]=?|=|-|[^\s(),<>='-]+")]
    private static partial Regex Piece();

    [GeneratedRegex(@"S(?<from>\d+)(?:-S(?<to>\d+))?")]
    private static partial Regex Spans();

    private static FilterInk InkOf(string piece) => piece switch
    {
        _ when string.IsNullOrWhiteSpace(piece) => FilterInk.Space,
        "and" or "or" or "not" => FilterInk.Joiner,
        "(" or ")" or "," => FilterInk.Bracket,
        "-" => FilterInk.Sign,
        _ when WhatSignsSay.ContainsKey(piece) => FilterInk.Sign,
        _ when SampleFields.All.Any(field => field.Name == piece) => FilterInk.Field,
        _ when IsALevel(piece) => FilterInk.Level,
        "true" or "false" or "none" => FilterInk.Value,
        _ when piece[0] == '\'' || char.IsDigit(piece[0]) => FilterInk.Value,
        _ => FilterInk.Unknown
    };

    private static bool IsALevel(string piece) => piece.TrimEnd("0123456789".ToCharArray()).ToUpperInvariant() is "S" or "D" or "COOP";

    private static ChartTypeCategory? SideOf(string piece) => !IsALevel(piece) ? null : char.ToUpperInvariant(piece[0]) switch
    {
        'S' => ChartTypeCategory.Single,
        'D' => ChartTypeCategory.Double,
        _ => ChartTypeCategory.CoOp
    };

    private static Dictionary<string, Prepared> Prepare()
    {
        var all = new Dictionary<string, Prepared>(StringComparer.OrdinalIgnoreCase);
        var nothing = new Prepared("", true, AllCharts) { List = question => Fields("", question) };
        all[""] = nothing;
        FilterWord s20To22 = new("Level", "S20 to S22"), s20 = new("Level", "S20");
        foreach (var (level, charts) in LevelsAndCharts()) Finish($"level = {level}", charts, _ => Levels("level = ", level), new FilterWord("Level", level));
        for (var (to, charts) = (20, 0); to <= 26; to++) Finish($"level between S20-S{to}", charts += ChartsAt("S", to), _ => SecondEnds(to), new FilterWord("Level", to == 20 ? "S20" : $"S20 to S{to}"));
        Finish("s20-22", 449, _ => new FilterOffers(FilterShape.Fields, [new OfferGroup("Filter by", [Condition("s20-22", "level between S20-S22", 449)]), Ways()]) { Lit = "level between S20-S22" }, s20To22);
        Finish("songType = 'Arcade'", 4521, _ => null, new FilterWord("Song type", "Arcade"));
        foreach (var (type, charts) in new[] { ("Short Cut", 227), ("Remix", 132), ("Full Song", 60) }) Finish($"songType = '{type}'", charts, _ => null, new FilterWord("Song type", type));
        foreach (var bpm in new[] { (1, 4903), (18, 4903), (130, 4378), (150, 3678), (170, 2435), (180, 1680), (200, 845) }) Finish($"bpm >= {bpm.Item1}", bpm.Item2, question => Speeds("", question.Finger), new FilterWord("BPM", $"{bpm.Item1} and up"));
        foreach (var (bpm, charts) in new[] { (130, 126), (150, 109), (170, 72), (190, 43), (210, 15) }) Finish($"level = S20 and bpm >= {bpm}", charts, question => Speeds("level = S20 and ", question.Finger), s20, new FilterWord("BPM", $"{bpm} and up"));
        foreach (var skill in SampleFields.Skills)
        {
            Finish($"level between S20-S22 and skill = '{skill.Name}'", skill.At20To22, question => Skills("level between S20-S22 and skill = ", question.Finger, skill.Name), s20To22, new FilterWord("Skill", skill.Name));
            Fill(skill.Charts, [skill.Name]);
            if (skill.Name != "Twists") Fill(skill.BesideTwists, ["Twists", skill.Name]);
            if (skill.Name is not ("Twists" or "Runs")) Fill(skill.BesideTwistsAndRuns, ["Twists", "Runs", skill.Name]);
        }

        Finish("passed = true", 3206, _ => Answered("", true), new FilterWord("Passed", "yes"));
        Finish("passed = false", 1734, _ => Answered("", false), new FilterWord("Passed", "no"));
        Finish("level between S20-S22 and passed = true", 418, _ => null, s20To22, new FilterWord("Passed", "yes"));
        Finish(Mine, 31, _ => null, s20To22, new FilterWord("Passed", "no"));
        Finish("level = S20 and passed = true", 144, _ => null, s20, new FilterWord("Passed", "yes"));
        Finish("level = S20 and passed = false", 0, _ => null, s20, new FilterWord("Passed", "no"));
        all["level = S20 and passed = false"] = all["level = S20 and passed = false"] with { Note = new FilterNote(Line("Nothing fits all of it. Without `passed = false` it’s 144."), [new FilterMend(Line("Without `passed = false`"), "level = S20", 144)]) };
        Finish("level = S21 and passed = false", 14, _ => null, new FilterWord("Level", "S21"), new FilterWord("Passed", "no"));
        Finish("level = S22 and passed = false", 17, _ => null, new FilterWord("Level", "S22"), new FilterWord("Passed", "no"));
        Finish("song contains 'lo'", 244, _ => Songs(), new FilterWord("Song", "with “lo” in it"));
        all["song contains 'lo"] = all["song contains 'lo'"] with { Ahead = "'" };
        Finish(Long, 605, _ => null, new FilterWord("Level", "S20 to S22 or D21 to D23"), new FilterWord("Song type", "Arcade"), new FilterWord("Channel", "not R!SE Vol.1"), new FilterWord("Length", "up to 2:15"), new FilterWord("Skill", "not Hands or Splits"), new FilterWord("", "Pass difficulty: Easy to Hard or Pass difficulty: not known"));

        foreach (var before in new[] { "", "level = S20", "level between S20-S22" })
        {
            var (head, was) = (before.Length == 0 ? "" : before + And, all[before]);
            foreach (var field in SampleFields.First)
            {
                for (var letters = 1; letters <= field.Name.Length; letters++) Begin(head + field.Name[..letters], NarrowedDown(head, field.Name[..letters]));
                Begin($"{head}{field.Name} ", question => SignsOf(head, field, question.Finger));
            }

            foreach (var sign in Signs)
            {
                Begin($"{head}level {sign}", _ => SignsOf(head, SampleFields.All[0], false));
                Begin($"{head}bpm {sign}", _ => SignsOf(head, SampleFields.All.Single(field => field.Name == "bpm"), false));
            }

            Begin($"{head}passed =", _ => SignsOf(head, SampleFields.All.Single(field => field.Name == "passed"), false));
            Begin($"{head}passed = ", _ => Answered(head, null));
            Begin($"{head}bpm >= ", question => Speeds(head, question.Finger));
            Begin($"{head}skill = ", question => Skills($"{head}skill = ", question.Finger));

            void Begin(string text, Func<FilterQuestion, FilterOffers?> list) => all.TryAdd(text, was with { IsWhole = false, List = list, Note = null });
        }

        Start("level = ", _ => Levels("level = "));
        Start("level between ", _ => FirstEnds());
        Start("level between S20-", _ => SecondEnds(null));
        Start("songType = ", question => SongTypes(question.Finger));
        Start("skill in (", question => Filled([], question.Finger));
        Start("song contains ", _ => Songs());
        Start("song contains '", _ => Songs());
        Start("song contains 'l", _ => Songs());
        return all;

        void Start(string text, Func<FilterQuestion, FilterOffers?> list) => all[text] = nothing with { IsWhole = false, List = list };

        void Fill(int charts, string[] picked)
        {
            var open = $"skill in ({string.Join(", ", picked.Select(name => $"'{name}'"))}";
            Finish($"{open})", charts, question => Filled(picked, question.Finger), new FilterWord("Skill", picked.Length == 1 ? picked[0] : $"{string.Join(", ", picked[..^1])} or {picked[^1]}"));
            all[open] = all[$"{open})"] with { Ahead = ")" };
        }

        void Finish(string text, int charts, Func<FilterQuestion, FilterOffers?> list, params FilterWord[] words)
        {
            all[text] = new Prepared(text == "s20-22" ? AsItIsKept.Trim() : text, true, charts, words) { List = list };
            all[$"{text} "] = all[text] with { List = question => WhatIsNext(text, question) };
            all[text + And] = all[text] with { List = question => Fields(text + And, question) };
        }
    }

    private static FilterHelp Unknown(string text)
    {
        var ends = Enumerable.Range(0, text.Length).Where(at => text.AsSpan(at).StartsWith(And)).ToArray();
        var before = ends.Reverse().Select(at => text[..at]).FirstOrDefault(IsKnown) ?? "";
        var after = before.Length == 0 && ends.Length > 0 && IsKnown(text[(ends[0] + And.Length)..]) ? text[(ends[0] + And.Length)..] : "";
        var (known, from) = (Answers[before + after], before.Length == 0 ? 0 : before.Length + And.Length);
        var word = text[from..].TrimStart().Split(' ', 2)[0];
        from = text.IndexOf(word, from, StringComparison.Ordinal);
        return new FilterHelp(text, PiecesOf(text))
        {
            Whole = known.Whole, Count = known.Count, Words = known.Words,
            Wrong = new FilterProblem([new FilterPlace(from, from + word.Length)], [new FilterPiece("There’s no "), new FilterPiece(word, FilterInk.Unknown), new FilterPiece(" here.")], [new FilterMend(Line("Take it out"), known.Whole, known.Count)])
        };

        static bool IsKnown(string filter) => Answers.GetValueOrDefault(filter) is { IsWhole: true };
    }

    private static FilterProblem NotFinished(string text)
    {
        var (end, last) = (text.TrimEnd().Length, text.TrimEnd().Split(' ')[^1]);
        return new FilterProblem([new FilterPlace(end - last.Length, end)], Line($"Pick what comes after `{last}`."), []);
    }

    private static FilterText GoesOnAt(string text, FilterHelp help) => help.Wrong is { Mends.Count: > 0 } wrong ? new FilterText(text, wrong.At[0].To) : new FilterText($"{text.TrimEnd()} ", text.TrimEnd().Length + 1);

    private static FilterOffers? ListFor(string text, Prepared? known, FilterQuestion question) => known == null ? new FilterOffers(FilterShape.Fields, [Ways()]) { Head = Unknown(text).Wrong!.Says.Append(new FilterPiece("")).ToArray() } : null;

    private static FilterOffers? WhatIsNext(string text, FilterQuestion question) => !question.Finger && question.Wish != FilterWish.List ? null : new FilterOffers(FilterShape.Rows, [new OfferGroup(null, Joiners(text))]);

    private static FilterOffer[] Joiners(string text) =>
    [
        new("and", [new FilterPiece("and", FilterInk.Joiner)]) { Says = "both have to fit", Takes = Goes(text + And) }, new("or", [new FilterPiece("or", FilterInk.Joiner)]) { Says = "one of them is enough", Takes = Goes($"{text} or ") }
    ];

    private static FilterText? Goes(string to, int? caret = null) => Answers == null || !Answers.ContainsKey(to) ? null : new FilterText(to, caret ?? to.Length);

    private static OfferGroup Ways(bool hasTheGuide = false) => new(null, new[]
    {
        new FilterOffer("all", [new FilterPiece($"All {SampleFields.All.Count} fields…")]) { Says = "By name, meaning or value", Opens = FilterOpens.AllFields }, new FilterOffer("guide", [new FilterPiece("How to filter")]) { Opens = FilterOpens.Guide }
    }.Take(hasTheGuide ? 2 : 1).ToArray());

    private static FilterOffer FieldRow(string head, SampleField field, string typed = "")
    {
        var at = typed.Length == 0 ? -1 : field.Name.IndexOf(typed, StringComparison.OrdinalIgnoreCase);
        return new FilterOffer(field.Name, at < 0 ? [new FilterPiece(field.Name, FilterInk.Field)] : new[] { (0, at, false), (at, at + typed.Length, true), (at + typed.Length, field.Name.Length, false) }.Where(part => part.Item1 < part.Item2).Select(part => new FilterPiece(field.Name[part.Item1..part.Item2], FilterInk.Field) { IsTyped = part.Item3 }).ToArray())
        {
            Sample = field.Sample, Name = field.Label, Says = field.Holds, Group = field.Group, Takes = Goes($"{head}{field.Name} ")
        };
    }

    private static FilterOffers Fields(string head, FilterQuestion question)
    {
        var groups = new List<OfferGroup> { new("Filter by", SampleFields.First.Select(field => FieldRow(head, field)).ToArray()) };
        if (head.Length == 0) groups.Add(new OfferGroup("Start with one of these", new[] { Ready(Mine, "S20 to S22, not passed", 31), Ready("level = S20", "S20", 144), Ready("songType = 'Remix'", "Only remixes", 132) }));
        if (head.Length == 0 && question.Recent.Count > 0) groups.Add(new OfferGroup("You used these last", question.Recent.Where(Answers.ContainsKey).Select(filter => Condition("", filter, Answers[filter].Count, $"last {filter}")).ToArray()));
        groups.Add(Ways(head.Length == 0));
        return new FilterOffers(FilterShape.Fields, groups) { Lit = question.Finger ? null : "level" };
    }

    private static FilterOffer Ready(string filter, string says, int charts) => new($"ready {filter}", PiecesOf(filter)) { Says = says, Count = charts, IsLarge = true, Takes = Goes(filter), Then = FilterThen.IsDone };

    private static FilterOffer Condition(string typed, string filter, int charts, string? id = null) => new(id ?? filter, PiecesOf(filter)) { Count = charts, Takes = Goes($"{filter} "), Then = FilterThen.IsDone, Says = typed.Length == 0 ? null : "Level" };

    private static Func<FilterQuestion, FilterOffers?> NarrowedDown(string head, string typed) => _ =>
    {
        var fields = SampleFields.First.Union(SampleFields.All).Where(field => field.Name.StartsWith(typed, StringComparison.OrdinalIgnoreCase)).ToArray();
        return new FilterOffers(FilterShape.Fields, [new OfferGroup("Filter by", fields.Select(field => FieldRow(head, field, typed)).ToArray()), Ways()]) { Lit = fields[0].Name };
    };

    private static FilterOffers SignsOf(string head, SampleField field, bool finger)
    {
        var (signs, wide) = field.Kind switch { SampleFields.Numbers => (Signs, 3), SampleFields.Names => (SignsForNames, 2), SampleFields.YesNo => (FewSigns[..2], 2), _ => (FewSigns, 2) };
        var all = new OfferGroup(null, signs.Select((sign, at) => new FilterOffer($"sign {sign}", [new FilterPiece(sign, FilterInk.Sign)]) { Says = WhatSignsSay[sign], Place = (at % wide, at / wide), Takes = Goes($"{head}{field.Name} {sign} ") ?? Goes($"{head}{field.Name} {sign} (") }).ToArray());
        var answers = field.Kind != SampleFields.YesNo ? [] : new[]
        {
            new OfferGroup(null, new[] { ("true", "yes"), ("false", "no") }.Select(answer => ($"{head}{field.Name} = {answer.Item1}", answer)).Select(each => new FilterOffer(each.Item1, PiecesOf($"= {each.answer.Item1}")) { Says = $"{field.Label}: {each.answer.Item2}", IsLarge = true, Count = Answers.GetValueOrDefault(each.Item1)?.Count, LeadsNowhere = Answers.GetValueOrDefault(each.Item1)?.Count == 0, Takes = Goes($"{each.Item1} "), Then = FilterThen.IsDone }).ToArray())
        };
        return new FilterOffers(FilterShape.Signs, finger ? [.. answers, all] : [all, .. answers]) { Head = Line(field.Label), Hint = Line(field.Holds), Lit = finger ? null : "sign =" };
    }

    private static FilterOffers Answered(string head, bool? now) => new(FilterShape.Rows,
    [
        new OfferGroup(null, new[] { (true, "yes"), (false, "no") }.Select(answer => ($"{head}passed = {(answer.Item1 ? "true" : "false")}", answer)).Select(each => new FilterOffer($"{each.answer.Item1}", [new FilterPiece(each.answer.Item1 ? "true" : "false", FilterInk.Value)])
        {
            Says = $"Passed: {each.answer.Item2}", Count = Answers[each.Item1].Count, LeadsNowhere = Answers[each.Item1].Count == 0, IsTicked = now == each.answer.Item1 ? true : null, Takes = Goes($"{each.Item1} "), Then = FilterThen.IsDone
        }).ToArray())
    ]) { Head = Line("Passed"), Lit = now == null ? "True" : null };

    private static int ChartsAt(string side, int level) => SampleLevels.Of(MixEnum.Phoenix2).Where(folder => folder.Folder.Level == level && (side.Length == 0 ? folder.Folder.Type != ChartType.CoOp : folder.Folder.Type.GetShortHand() == side)).Sum(folder => folder.All);

    private static IEnumerable<(string Level, int Charts)> LevelsAndCharts() => LevelGroups().SelectMany(group => group.Levels);

    private static IEnumerable<(string Title, string? Whole, string Side, (string Level, int Charts)[] Levels)> LevelGroups()
    {
        yield return ("Single", "any Single", "S", Of("S", ChartType.Single));
        yield return ("Double", "any Double", "D", Of("D", ChartType.Double));
        yield return ("Co-op", "any Co-op", "CoOp", Of("CoOp", ChartType.CoOp));
        yield return ("Either side", null, "", Enumerable.Range(1, 29).Select(level => ($"{level}", ChartsAt("", level))).ToArray());

        static (string, int)[] Of(string side, ChartType type)
        {
            var folders = SampleLevels.Of(MixEnum.Phoenix2).Where(folder => folder.Folder.Type == type).ToArray();
            return [(side, folders.Sum(folder => folder.All)), .. folders.Select(folder => ($"{side}{folder.Folder.Level}", folder.All))];
        }
    }

    private static FilterOffers LevelGrid(Func<string, int, FilterOffer> of) => new(FilterShape.Levels, LevelGroups().Select(group => new OfferGroup(group.Title, group.Levels.Select(level => of(level.Level, level.Charts) with
    {
        Side = SideOf(level.Level), IsWholeSide = level.Level == group.Side, Says = level.Level == group.Side ? group.Whole : null
    }).ToArray())).ToArray()) { Head = Line("Level") };

    private static FilterOffer Level(string level) => new($"level {level}", [new FilterPiece(level, FilterInk.Level) { Side = SideOf(level) }]);

    private static FilterOffers Levels(string head, string? now = null) => LevelGrid((level, charts) => Level(level) with { Count = charts, IsTicked = level == now ? true : null, Takes = Goes($"{head}{level} "), Then = FilterThen.IsDone });

    private static FilterOffers FirstEnds() => LevelGrid((level, _) => Level(level) with { Takes = Goes($"level between {level}-") }) with { Hint = Line("From …") };

    private static FilterOffers SecondEnds(int? now) => LevelGrid((level, _) =>
    {
        var end = level.StartsWith('S') && int.TryParse(level[1..], out var number) && number >= 20 ? number : (int?)null;
        return Level(level) with { Count = end == null ? null : Enumerable.Range(20, end.Value - 19).Sum(each => ChartsAt("S", each)), LeadsNowhere = end == null, IsTicked = end == (now ?? 20) ? true : null, Takes = end == null ? null : Goes($"level between S20-S{end} "), Then = FilterThen.IsDone };
    }) with { Hint = Line("From `S20` to …") };

    private static FilterOffers Speeds(string head, bool finger) => new(FilterShape.Rows, [new OfferGroup(null, (head.Length == 0 ? new[] { 130, 150, 170, 180, 200 } : [130, 150, 170, 190, 210]).Select(bpm => ($"{head}bpm >= {bpm}", bpm)).Where(each => Answers.ContainsKey(each.Item1)).Select(each => new FilterOffer($"bpm {each.bpm}", [new FilterPiece($"{each.bpm}", FilterInk.Value)])
    {
        Count = Answers[each.Item1].Count, Takes = Goes($"{each.Item1} "), Then = FilterThen.IsDone
    }).ToArray())]) { Head = Line("BPM"), Hint = Line("5 to 440 on Phoenix 2") };

    private static FilterOffers SongTypes(bool finger) => new(FilterShape.Rows, [new OfferGroup(null, new[] { ("Arcade", 4521), ("Short Cut", 227), ("Remix", 132), ("Full Song", 60) }.Select(type => new FilterOffer(type.Item1, [new FilterPiece($"'{type.Item1}'", FilterInk.Value)]) { Count = type.Item2, Takes = Goes($"songType = '{type.Item1}' "), Then = FilterThen.IsDone }).ToArray())])
    {
        Head = Line("Song type"), Lit = finger ? null : "Arcade"
    };

    private static FilterOffers Skills(string head, bool finger, string? now = null)
    {
        var skills = SampleFields.Skills.OrderByDescending(skill => head.Length < 9 ? skill.Charts : skill.At20To22).ToArray();
        return new FilterOffers(FilterShape.Chips, [new OfferGroup(null, skills.Select(skill => Skill(skill.Name, skill.Says) with { Count = head.Length < 9 ? skill.Charts : skill.At20To22, LeadsNowhere = head.Length > 9 && skill.At20To22 == 0, IsTicked = skill.Name == now ? true : null, Takes = Goes($"{head}'{skill.Name}' "), Then = FilterThen.IsDone }).ToArray())])
        {
            Head = Line("Skill"), Hint = Line("Type a few letters to make this shorter"), Lit = finger || now != null ? null : "Twists"
        };
    }

    private static FilterOffer Skill(string name, string says) => new(name, [new FilterPiece($"'{name}'", FilterInk.Value)]) { Says = says };

    private static FilterOffers Filled(string[] picked, bool finger) => new(FilterShape.Chips, [new OfferGroup(null, SampleFields.Skills.Select(skill =>
    {
        var then = picked.Contains(skill.Name) ? picked.Where(name => name != skill.Name).ToArray() : [.. picked, skill.Name];
        var text = $"skill in ({string.Join(", ", then.Select(name => $"'{name}'"))}";
        return Skill(skill.Name, skill.Says) with { Count = Answers.GetValueOrDefault(text)?.Count, IsTicked = picked.Contains(skill.Name), Takes = Goes(text), Then = FilterThen.IsDone };
    }).ToArray())]) { Head = Line("Skill"), Hint = Line("Type a few letters to make this shorter"), Lit = finger || picked.Length > 0 ? null : "Twists" };

    private static FilterOffers Songs() => new(FilterShape.Rows, [new OfferGroup(null, [Song("lo", 244), .. SongsWithLo.Select(song => Song(song.Name, song.Charts) with { Song = new Song(song.Name, SongType.Arcade, new Uri($"https://piuimages.arroweclip.se/songs/{song.Picture}.png"), TimeSpan.FromMinutes(2), song.Artist, null) })])])
    {
        Head = Line("Song"), Lit = "lo"
    };

    private static FilterOffer Song(string name, int charts) => new(name, [new FilterPiece("'", FilterInk.Value), new FilterPiece(name[..2], FilterInk.Value) { IsTyped = true }, new FilterPiece($"{name[2..]}'", FilterInk.Value)]) { Count = charts, Takes = Goes($"song contains '{name}' "), Then = FilterThen.IsDone };

    private static FilterOffers? AfterAPress(string text, FilterPlace pressed)
    {
        const string both = "level = S20 and passed = false";
        if (text != both) return null;
        var isTheLevel = pressed.To <= "level = S20".Length;
        var (parts, without) = isTheLevel ? (new[] { new FilterPlace(0, 5), new FilterPlace(6, 7), new FilterPlace(8, 11) }, new FilterMend(Line("Without `level = S20`"), "passed = false", 1734)) : (new[] { new FilterPlace(16, 22), new FilterPlace(23, 24), new FilterPlace(25, 30) }, new FilterMend(Line("Without `passed = false`"), "level = S20", 144));
        var list = isTheLevel ? LevelGrid((level, _) => Level(level) with { Count = level switch { "S20" => 0, "S21" => 14, "S22" => 17, _ => null }, LeadsNowhere = level is not ("S21" or "S22"), IsTicked = level == "S20" ? true : null, Takes = Goes($"level = {level} and passed = false", $"level = {level}".Length), Then = FilterThen.IsDone }) : Answered("level = S20 and ", false);
        return pressed.To is 11 or 30 ? list with { Parts = parts, Part = pressed, Without = without, Lit = null } : new FilterOffers(FilterShape.Rows, []) { Head = list.Head, Parts = parts, Part = pressed, Without = without };
    }

    private static FilterFacts Facts(string text, string search, string? opened)
    {
        var found = SampleFields.All.Select(field => (Field: field, Why: field.Also.FirstOrDefault(word => search.Length > 0 && word.StartsWith(search, StringComparison.OrdinalIgnoreCase)))).Where(each => search.Length == 0 || each.Why != null || new[] { each.Field.Name, each.Field.Label, each.Field.Sample }.Any(words => words.Contains(search, StringComparison.OrdinalIgnoreCase))).ToArray();
        var groups = search.Length > 0 ? [new FactGroup(null, found.Select(each => Fact(each.Field, each.Why)).ToArray())] : found.GroupBy(each => each.Field.Group).Select(group => new FactGroup(group.Key, group.Select(each => Fact(each.Field, null)).ToArray())).ToArray();
        return new FilterFacts(found.Length, $"{SampleFields.All.Count} fields on Phoenix 2", groups);

        FilterFact Fact(SampleField field, string? why) => new(field.Name, field.Sample, field.Holds) { Why = why, Lacking = field.Lacking == 0 ? null : field.Lacking, Inside = field.Name == opened ? Inside(text, field) : null };
    }

    private static FilterInside Inside(string text, SampleField field)
    {
        var head = Answers.GetValueOrDefault(text) is { IsWhole: true, Whole: { Length: > 0 } whole } ? whole + And : "";
        return new FilterInside(AllCharts - field.Lacking, AllCharts, [Line($"For example {field.Example}"), Line($"Also found as {string.Join(", ", field.Also.Select(word => $"`{word}`"))}")], SignsOf(head, field, false) with { Lit = null }, field.Name == "skill" ? Skills($"{head}skill = ", true) : null);
    }

    private sealed record Prepared(string Whole, bool IsWhole, int Count, params FilterWord[] Words)
    {
        public string Ahead { get; init; } = "";

        public FilterNote? Note { get; init; }

        public Func<FilterQuestion, FilterOffers?>? List { get; init; }
    }
}
