using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Pql;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed record AlsoAsked(string Filter, string Words);

public sealed record FilterReading(string Filter, int Count, IReadOnlySet<Folder> Levels, IReadOnlyList<FolderCount> Folders,
    IReadOnlyList<AlsoAsked> Also)
{
    public string InShort => string.Join(", ", Also.Select(asked => asked.Words));

    public IReadOnlyList<FilterLevel> Named => Levels.Select(FilterReadings.LevelOf).ToArray();
}

public sealed class FilterReadings(IMediator mediator, PqlWords words, MixEnum mix, Guid? userId)
{
    private readonly Dictionary<string, FilterReading> _read = [];

    private IReadOnlyDictionary<Folder, int> _charts = new Dictionary<Folder, int>();

    public IReadOnlyCollection<Folder> Folders => (IReadOnlyCollection<Folder>)_charts.Keys;

    public FilterReading this[string filter] => _read[filter];

    public async Task OpenAsync()
    {
        var all = await AskAsync("");
        _charts = all.Levels.Where(level => level.WhateverTheLevel > 0)
            .ToDictionary(level => FolderOf(level.Level), level => level.WhateverTheLevel);
        Take(all);
    }

    public async Task<FilterReading> ReadAsync(string filter)
    {
        return _read.TryGetValue(filter, out var reading) ? reading : _read[filter] = Take(await AskAsync(filter));
    }

    public async Task<FilterReading> WithAsync(string filter, IEnumerable<FilterLevel> levels)
    {
        return Take(await mediator.Send(new GetPqlHelpQuery(mix, userId, filter) { Levels = levels.ToArray(), NeedsThePlayer = true }));
    }

    public async Task<FilterReading> WithAsync(string filter, string more)
    {
        return Take(await mediator.Send(new GetPqlHelpQuery(mix, userId, filter) { Add = more, NeedsThePlayer = true }));
    }

    public async Task<FilterReading> WithoutAsync(string filter, AlsoAsked asked)
    {
        return await ReadAsync((await AskAsync(filter)).Conditions.First(condition => condition.Text == asked.Filter).Without);
    }

    public FilterReading Take(PqlHelp help)
    {
        var levels = help.Levels.Where(level => level.IsNamed).Select(level => FolderOf(level.Level))
            .Where(_charts.ContainsKey).ToHashSet();
        var left = help.Levels.ToDictionary(level => FolderOf(level.Level), level => level.WhateverTheLevel);
        return _read[help.Whole] = new FilterReading(help.Whole, help.Count, levels,
            _charts.Select(folder => new FolderCount(folder.Key, folder.Value, left.GetValueOrDefault(folder.Key))).ToArray(),
            help.Conditions.Where(condition => levels.Count == 0 || !condition.Means.IsAboutLevels)
                .Select(condition => new AlsoAsked(condition.Text, words.InShort(condition))).ToArray());
    }

    public Folder FolderOf(FilterLevel level)
    {
        return new Folder(level.Side.TypeOn(mix), level.Number);
    }

    public static FilterLevel LevelOf(Folder folder)
    {
        return new FilterLevel(folder.Type.Category(), folder.Level!.Value);
    }

    private Task<PqlHelp> AskAsync(string filter)
    {
        return mediator.Send(new GetPqlHelpQuery(mix, userId, filter) { NeedsThePlayer = true });
    }
}
