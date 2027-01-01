using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Mixes;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetMixPageHandler(MixReader mixes, ChartFactReader facts) : IRequestHandler<GetMixPageQuery, MixPage>
{
    public async Task<MixPage> Handle(GetMixPageQuery request, CancellationToken cancellationToken)
    {
        var onFile = await mixes.Read(cancellationToken);
        var mix = onFile.On(request.Mix);
        var page = new MixPage(mix.Mix, onFile.Catalog.VersionsOf(mix.Mix).Min(version => version.ReleaseDate));
        if (mix.Charts.Count == 0) return page;

        var others = onFile.Known.WithSongs.Where(other => other != mix.Mix).OrderByDescending(other => other.DisplayOrder()).ToArray();
        return page with
        {
            Songs = mix.Songs.Count, Charts = mix.Charts.Count, NewSongs = mix.NewSongs.Count(),
            MixesWithMoreCharts = others.Count(other => onFile.Catalog.In(other).Values.Count(chart => !chart.IsGhost) > mix.Charts.Count),
            Passed = await HowManyArePassed(mix, request.UserId, cancellationToken),
            Levels = GetPeopleListHandler.ByLevel(mix.Charts),
            Updates = mix.Updates.Select((update, at) => onFile.InShort(update, at == 0)).ToArray(),
            EverySong = onFile.Listed(mix.Songs).GroupBy(song => NameLetters.FirstLetterOf(song.Song.Name)).OrderBy(letter => letter.Key, StringComparer.Ordinal)
                .Select(letter => new SongsOfALetter(letter.Key, letter.ToArray())).ToArray(),
            Others = others,
            Changed = Compared(onFile, mix.Mix, request.ComparedWith is { } asked && others.Contains(asked) ? asked : mix.Mix.GetMixToCompareWith(), request.Show)
        };
    }

    private async Task<int?> HowManyArePassed(MixOnFile mix, Guid? userId, CancellationToken cancellationToken)
    {
        if (userId is not { } player) return null;
        var bests = await facts.GetBests(mix.Mix, player, cancellationToken);
        return mix.Charts.Count(chart => bests.GetValueOrDefault(chart.Id) is { Passed: true });
    }

    private static WhatChanged Compared(MixesOnFile onFile, MixEnum to, MixEnum from, MixChange? show)
    {
        var compared = new MixComparison(onFile.Catalog, from, to);
        var counts = compared.Counts;
        var shown = show is { } asked && counts.GetValueOrDefault(asked) > 0 ? asked
            : counts.Keys.Order().Where(kind => counts[kind] > 0).Select(kind => (MixChange?)kind).FirstOrDefault();
        var changed = new WhatChanged(from, to, counts) { AreOnOneScale = compared.AreOnOneScale, NotesNobodyKnows = compared.NotesNobodyKnows, Shown = shown };
        return shown is { } kind ? WithItsCharts(changed, compared, kind, onFile) : changed;
    }

    private static WhatChanged WithItsCharts(WhatChanged changed, MixComparison compared, MixChange kind, MixesOnFile onFile)
    {
        var charts = compared.Of(kind).ToLookup(chart => compared.IsAWholeSong(kind, chart));
        var songs = charts[true].GroupBy(chart => chart.Song).Select(song => new SongOnFile(song.Key, song.Select(chart => chart.Shown).InTheSongsOrder(chart => chart).ToArray())).ToArray();
        var single = onFile.ByName(charts[false].InTheSongsOrder(chart => chart.Shown), chart => chart.Shown.Song);
        return changed with
        {
            Songs = onFile.Listed(songs),
            Charts = (kind == MixChange.Restepped ? single.OrderByDescending(chart => Math.Abs(chart.Notes!.Value)) : single).Select(chart => new ChangedChart(chart.Shown, chart.Now == null ? null : chart.Was)).ToArray(),
            CameOver = kind == MixChange.NewSongs ? FromElsewhere(songs, onFile, compared.To) : null,
            InTheChartList = compared.InTheChartList(kind)
        };
    }

    private static SongsFromElsewhere? FromElsewhere(IEnumerable<SongOnFile> songs, MixesOnFile onFile, MixEnum mix)
    {
        var from = songs.Select(song => onFile.DebutOf(song)).Where(debut => debut != mix).ToArray();
        return from.Length == 0 ? null : new SongsFromElsewhere(from.Length, from.Distinct().ToArray() is [var one] ? one : null);
    }
}
