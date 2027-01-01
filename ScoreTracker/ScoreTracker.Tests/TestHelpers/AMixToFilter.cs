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
using ScoreTracker.Tests.TestData;

namespace ScoreTracker.Tests.TestHelpers;

internal sealed class AMixToFilter(MixEnum mix = MixEnum.Phoenix2)
{
    private static readonly string[] Badges = BadgeLabels.KnownBadges.Select(BadgeLabels.DisplayName).ToArray();

    private static readonly Dictionary<MixEnum, int> Years = new()
        { [MixEnum.Nx2] = 2007, [MixEnum.Phoenix] = 2023, [MixEnum.Phoenix2] = 2026 };

    private static readonly LegacySlot[] OldNames =
        [LegacySlot.Normal, LegacySlot.Hard, LegacySlot.Crazy, LegacySlot.Freestyle];

    private readonly Dictionary<Guid, PqlBest> _bests = new();
    private readonly List<PqlChart> _charts = new();
    private readonly HashSet<Guid> _favorites = new();
    private readonly HashSet<Guid> _pumbility = new();
    private readonly HashSet<Guid> _toDo = new();
    private PqlMix? _facts;
    private string[] _versions = ["1.00.0", "1.01.0", "1.02.0", "1.03.0"];

    public AMixToFilter WithVersions(params string[] versions)
    {
        _versions = versions;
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
        _charts.Add(new PqlChart(built, skills ?? [], nps, passDifficulty, scoreDifficulty, scoringLevel));
        _facts = null;
        if (best != null) _bests[built.Id] = best;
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
        var found = new PqlEngine(facts, new PqlPlayer(_bests, _toDo, _favorites, _pumbility)).Find(read.Tree);
        return _charts.Where((_, i) => found.Holds(i))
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
        var question = new GetPqlHelpQuery(mix, isSignedIn ? Guid.NewGuid() : null, text, caret);
        question = how?.Invoke(question) ?? question;
        var player = isSignedIn ? new PqlPlayer(_bests, _toDo, _favorites, _pumbility) : PqlPlayer.Nobody;
        var context = new PqlContext(Facts(), player, isSignedIn, question.OffersEveryMix, question.Fields,
            CancellationToken.None);
        return new PqlHelper(context, question).Answer();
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
    }

    public FoundCharts Answer(FindChartsQuery question)
    {
        var facts = Facts();
        var read = PqlReader.Read(question.Filter, facts.Words, question.UserId != null);
        if (read.Mistakes.Count > 0) return FoundCharts.Refused(read.Mistakes[0]);
        var found = new PqlEngine(facts, new PqlPlayer(_bests, _toDo, _favorites, _pumbility)).Find(read.Tree);
        return new FoundCharts(_charts.Where((_, i) => found.Holds(i)).Select(chart => chart.Chart).ToArray(),
            PqlLevels.NamedBy(read.Tree, facts), read.Kept, null);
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
        _bests[IdOf(name)] = Pass();
    }

    public PqlHelp HelpAt(string textWithACaret, bool isSignedIn = true,
        Func<GetPqlHelpQuery, GetPqlHelpQuery>? how = null)
    {
        var caret = textWithACaret.IndexOf('|');
        return Help(textWithACaret.Remove(caret, 1), caret, isSignedIn, how);
    }

    private PqlMix Facts()
    {
        return _facts ??= new PqlMix(mix, _charts, _versions, Badges, Years,
            _charts.Select(chart => chart.Chart.Slot).OfType<LegacySlot>().Concat(OldNames).ToHashSet());
    }
}
