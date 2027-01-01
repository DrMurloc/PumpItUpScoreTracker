using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using MediatR;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;

namespace ScoreTracker.Tests.TestHelpers;

internal sealed class AMixToFilter(MixEnum mix = MixEnum.Phoenix2)
{
    private static readonly string[] Badges = BadgeLabels.KnownBadges.Select(BadgeLabels.DisplayName).ToArray();

    private static readonly Dictionary<string, int> Years = new()
        { ["Prex 3"] = 2003, ["NX2"] = 2007, ["XX"] = 2019, ["Phoenix"] = 2023, ["Phoenix 2"] = 2026 };

    private static readonly LegacySlot[] OldNames =
        [LegacySlot.Normal, LegacySlot.Hard, LegacySlot.Crazy, LegacySlot.Freestyle];

    private readonly Dictionary<MixEnum, Dictionary<Guid, PqlBest>> _bests = new() { [mix] = new() };
    private readonly List<PqlChart> _charts = new();
    private readonly List<Chart> _elsewhere = new();
    private readonly HashSet<Guid> _favorites = new();
    private readonly HashSet<Guid> _pumbility = new();
    private readonly HashSet<Guid> _toDo = new();

    private readonly Dictionary<MixEnum, IReadOnlyList<string>> _versionsElsewhere = new()
        { [MixEnum.XX] = ["2.07.0", "2.08.0"], [MixEnum.Phoenix] = ["1.02.0", "2.08.0"] };

    private PqlMixes? _facts;
    private MixEnum[] _mixes = [mix];
    private string[] _versions = ["1.00.0", "1.01.0", "1.02.0", "1.03.0"];

    public AMixToFilter WithVersions(params string[] versions)
    {
        _versions = versions;
        _facts = null;
        return this;
    }

    public AMixToFilter WithVersionsOn(MixEnum other, params string[] versions)
    {
        _versionsElsewhere[other] = versions;
        _facts = null;
        return this;
    }

    public AMixToFilter With(string name, Func<ChartBuilder, ChartBuilder>? chart = null, string[]? skills = null,
        TierListCategory? passDifficulty = null, TierListCategory? scoreDifficulty = null, double? scoringLevel = null,
        decimal? nps = null, PqlBest? best = null, bool isToDo = false, bool isFavorite = false,
        bool countsInPumbility = false)
    {
        var space = name.LastIndexOf(' ');
        var level = name[(space + 1)..];
        var letters = new string(level.TakeWhile(char.IsLetter).ToArray());
        var type = ChartTypeHelperMethods.ParseChartTypeShortHand(letters);
        var builder = new ChartBuilder().WithMix(mix).WithOriginalMix(mix).WithSongName(name[..space]).WithType(type)
            .WithLevel(int.Parse(level[letters.Length..]));
        var built = (chart?.Invoke(builder) ?? builder).Build();
        _charts.Add(new PqlChart(built, [], skills ?? [], nps, passDifficulty, scoreDifficulty, scoringLevel));
        _facts = null;
        if (best != null) _bests[mix][built.Id] = best;
        if (isToDo) _toDo.Add(built.Id);
        if (isFavorite) _favorites.Add(built.Id);
        if (countsInPumbility) _pumbility.Add(built.Id);
        return this;
    }

    public AMixToFilter With(params string[] names)
    {
        foreach (var name in names) With(name, chart: null);
        return this;
    }

    public AMixToFilter Was(string name, MixEnum on, int level, LegacySlot? slot = null, PqlBest? best = null)
    {
        var chart = _charts.Single(chart => $"{chart.Chart.Song.Name} {chart.Chart.DifficultyString}" == name).Chart;
        _elsewhere.Add(chart with { Mix = on, Level = level, Slot = slot, AddedIn = null, NoteCount = null });
        _facts = null;
        if (best == null) return this;
        _bests.TryAdd(on, new Dictionary<Guid, PqlBest>());
        _bests[on][chart.Id] = best;
        return this;
    }

    public AMixToFilter LookingAt(params MixEnum[] mixes)
    {
        _mixes = mixes;
        _facts = null;
        return this;
    }

    public static PqlBest Pass(string? grade = null, int? score = null, PhoenixPlate? plate = null, int daysAgo = 0)
    {
        return new PqlBest(true, grade, score, plate, daysAgo);
    }

    public static PqlBest Broken(string? grade = null, int? score = null, int daysAgo = 0)
    {
        return new PqlBest(false, grade, score, null, daysAgo);
    }

    public PqlReading Read(string filter, bool isSignedIn = true)
    {
        return PqlReader.Read(filter, Facts().Words, isSignedIn);
    }

    public string[] Find(string filter)
    {
        var facts = Facts();
        var read = PqlReader.Read(filter, facts.Words, isSignedIn: true);
        if (read.Mistakes.Count > 0)
            throw new InvalidOperationException($"{filter} can't be read: {read.Mistakes[0]}");
        var found = new PqlEngine(facts, Player()).Find(read.Tree);
        return facts.Charts.Where((_, i) => found.Holds(i))
            .Select(chart => $"{chart.Chart.Song.Name} {chart.Chart.DifficultyString}").Order(StringComparer.Ordinal)
            .ToArray();
    }

    public string[] LevelsNamedBy(string filter)
    {
        var facts = Facts();
        return PqlLevels.NamedBy(PqlReader.Read(filter, facts.Words, isSignedIn: true).Tree, facts)
            .Select(level => $"{level.Side.GetShortHand()}{level.Number}").ToArray();
    }

    public PqlHelp Help(string text, int? caret = null, bool isSignedIn = true,
        Func<GetPqlHelpQuery, GetPqlHelpQuery>? how = null)
    {
        var question = new GetPqlHelpQuery(_mixes, isSignedIn ? Guid.NewGuid() : null, text, caret)
            { NeedsThePlayer = true };
        question = how?.Invoke(question) ?? question;
        var player = isSignedIn ? Player() : PqlPlayer.Nobody;
        return new PqlHelper(new PqlContext(Facts(), player, question, CancellationToken.None), question).Answer();
    }

    public FilterAsOptions Options(string filter, bool isSignedIn = true, Func<GetFilterOptionsQuery, GetFilterOptionsQuery>? how = null,
        Func<string, bool>? among = null)
    {
        var question = new GetFilterOptionsQuery(_mixes, isSignedIn ? Guid.NewGuid() : null, filter);
        question = how?.Invoke(question) ?? question;
        var (facts, player) = (Facts(), question.UserId != null ? Player() : PqlPlayer.Nobody);
        var typed = among == null
            ? null
            : PqlChartSet.Of(facts.Charts.Count, chart => among($"{facts.Charts[chart].Chart.Song.Name} {facts.Charts[chart].Chart.DifficultyString}"));
        return PqlOptions.Answer(new PqlContext(facts, player, new GetPqlHelpQuery(question.Mixes, question.UserId, question.Filter)
            { OffersEveryMix = true }, CancellationToken.None, typed), question);
    }

    public void Answers(Mock<IMediator> mediator, Guid? onlyTo = null)
    {
        mediator.Setup(m => m.Send(It.Is<FindChartsQuery>(q => onlyTo == null || q.UserId == onlyTo),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<FoundCharts> question, CancellationToken _) => Answer((FindChartsQuery)question));
        mediator.Setup(m => m.Send(It.Is<GetPqlHelpQuery>(q => onlyTo == null || q.UserId == onlyTo),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<PqlHelp> question, CancellationToken _) =>
                Help("", isSignedIn: ((GetPqlHelpQuery)question).UserId != null, how: _ => (GetPqlHelpQuery)question));
        mediator.Setup(m => m.Send(It.Is<GetFilterOptionsQuery>(q => onlyTo == null || q.UserId == onlyTo),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<FilterAsOptions> question, CancellationToken _) =>
                Options("", how: _ => (GetFilterOptionsQuery)question));
    }

    public FoundCharts Answer(FindChartsQuery question)
    {
        var asked = PqlQuestion.Of(question, Facts());
        return asked.Mistake != null ? FoundCharts.Refused(asked.Mistake) : asked.Answer(Player());
    }

    public Guid IdOf(string name)
    {
        return _charts.Single(chart => $"{chart.Chart.Song.Name} {chart.Chart.DifficultyString}" == name).Chart.Id;
    }

    public string NameOf(Guid chartId)
    {
        var chart = _charts.Single(chart => chart.Chart.Id == chartId).Chart;
        return $"{chart.Song.Name} {chart.DifficultyString}";
    }

    public void PassedMeanwhile(string name)
    {
        _bests[mix][IdOf(name)] = Pass();
    }

    public PqlHelp HelpAt(string textWithACaret, bool isSignedIn = true,
        Func<GetPqlHelpQuery, GetPqlHelpQuery>? how = null)
    {
        var caret = textWithACaret.IndexOf('|');
        return Help(textWithACaret.Remove(caret, 1), caret, isSignedIn, how);
    }

    private PqlPlayer Player()
    {
        return new PqlPlayer(
            _bests.ToDictionary(on => on.Key, on => (IReadOnlyDictionary<Guid, PqlBest>)on.Value),
            _bests.OrderBy(on => on.Key.DisplayOrder())
                .SelectMany(on => on.Value.Where(best => best.Value.Passed).Select(best => (best.Key, Mix: on.Key)))
                .GroupBy(pass => pass.Key, pass => pass.Mix.GetShortName())
                .ToDictionary(passes => passes.Key, passes => (IReadOnlyList<string>)passes.ToArray()),
            _toDo, _favorites, new Dictionary<MixEnum, IReadOnlySet<Guid>> { [mix] = _pumbility });
    }

    private PqlMixes Facts()
    {
        if (_facts != null) return _facts;
        var lives = _charts.SelectMany(chart => LifeOf(chart).InReadingOrder(each => each.Chart.Mix))
            .Where(chart => _mixes.Length > 1 || chart.Chart.Mix == _mixes[0]).ToArray();
        var history = new PqlHistory(
            new Dictionary<MixEnum, IReadOnlyList<string>>(_versionsElsewhere) { [mix] = _versions }, Years,
            lives.SelectMany(chart => chart.Life).Select(chart => chart.Mix.GetShortName()).ToHashSet(),
            lives.Select(chart => chart.Chart.Slot).OfType<LegacySlot>().Concat(OldNames).ToHashSet());
        return _facts = new PqlMixes(new PqlSheet(lives, Badges, history), _mixes);
    }

    private IEnumerable<PqlChart> LifeOf(PqlChart chart)
    {
        var life = _elsewhere.Where(other => other.Id == chart.Chart.Id).Append(chart.Chart)
            .OrderBy(other => other.Mix.DisplayOrder()).ToArray();
        return life.Select(other => other.Mix == mix
            ? chart with { Life = life }
            : new PqlChart(other, life, chart.Skills, chart.Nps, null, null, null));
    }
}
