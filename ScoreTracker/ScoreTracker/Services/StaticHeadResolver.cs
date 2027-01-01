using MediatR;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.ChartList;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.Web.Components.Songs;
using ScoreTracker.Web.Services.PumbilityCalculator;
using ScoreTracker.Web.Services.ScoreCalculator;

namespace ScoreTracker.Web.Services;

public sealed record StaticHeadModel(string Title, string Description, string? OgImage, string? Canonical,
    string? SongName = null, string? Artist = null, MixDiffHeadModel? MixDiff = null,
    PumbilityCalculatorHeadModel? Calculator = null, ScoreCalculatorHeadModel? ScoreCalculator = null,
    IReadOnlyList<string>? ArtistsOfASongsPage = null, ArtistHeadModel? OfAnArtist = null, MixHeadModel? OfAMix = null, UpdateHeadModel? OfAnUpdate = null)
{
    public bool HasAPageOfTheCatalog => ArtistsOfASongsPage != null || OfAnArtist != null || OfAMix != null || OfAnUpdate != null;
}

public sealed record ArtistHeadModel(string Name, IReadOnlyList<string> AlsoAs, bool MakesSongs);

public sealed record MixHeadModel(MixEnum Mix, WhatChanged? Changed);

public sealed record UpdateHeadModel(VersionStamp Update);

public sealed record PumbilityCalculatorHeadModel(string MixName);

public sealed record ScoreCalculatorHeadModel(string MixName);

public sealed record MixDiffHeadModel(string FromMix, string ToMix, int Rerated, int SongsArrived,
    int SongsDeparted, int? Restepped);

public sealed class StaticHeadResolver
{
    private readonly ChartUrlResolver _charts;
    private readonly FeatureGate _features;
    private readonly IStringLocalizer<App> _localizer;
    private readonly IMediator _mediator;
    private readonly PlainTierLists _tierLists;

    public StaticHeadResolver(ChartUrlResolver charts, IMediator mediator,
        IStringLocalizer<App> localizer, PlainTierLists tierLists, FeatureGate features)
    {
        _features = features;
        _tierLists = tierLists;
        _charts = charts;
        _mediator = mediator;
        _localizer = localizer;
    }

    public async Task<StaticHeadModel?> Resolve(PathString path, MixEnum currentMix,
        CancellationToken cancellationToken)
    {
        if (path.Equals("/WeeklyCharts", StringComparison.OrdinalIgnoreCase))
            return await ResolveWeeklyCharts(currentMix, cancellationToken);
        if (path.Equals(MoMText.RulesRoute, StringComparison.OrdinalIgnoreCase))
            return ResolveMarchOfMurlocsRules();
        if (path.Equals(MoMText.SeasonRoute, StringComparison.OrdinalIgnoreCase))
            return await ResolveMarchOfMurlocs(null, currentMix, cancellationToken);
        if (path.StartsWithSegments(MoMText.SeasonRoute, out var momRest)
            && Guid.TryParse(momRest.Value?.Trim('/'), out var momSeason))
            return await ResolveMarchOfMurlocs(momSeason, currentMix, cancellationToken);

        if (path.Equals("/LifeCalculator", StringComparison.OrdinalIgnoreCase))
            return new StaticHeadModel(_localizer["Life Calculator"],
                _localizer["What a miss actually costs you, and how much clean combo it takes to earn it back."],
                null, "https://piuscores.arroweclip.se/LifeCalculator");
        if (path.Equals("/ChartRandomizer", StringComparison.OrdinalIgnoreCase))
            return new StaticHeadModel(_localizer["Chart Randomizer"],
                _localizer["Draw random charts by type and level, then protect or veto what comes up."],
                null, "https://piuscores.arroweclip.se/ChartRandomizer");
        if (path.StartsWithSegments(LeaderboardsFrame.Overview)) return ResolveLeaderboards(path);

        if (path.StartsWithSegments("/TierLists", out var folder))
            return await ResolveTierLists(folder, currentMix, cancellationToken);

        if (path.StartsWithSegments(PumbilityCalculatorMixes.Root, out var calculatorRest))
            return ResolvePumbilityCalculator(calculatorRest, currentMix);

        if (path.StartsWithSegments(ScoreCalculatorMixes.Root, out var scoreRest))
            return ResolvePhoenixCalculator(scoreRest, currentMix);

        if (path.StartsWithSegments("/MixChanges", out var pair))
            return await ResolveMixChanges(pair, currentMix, cancellationToken);

        if (path.StartsWithSegments("/Songs", out var song)) return await ResolveSongs(song, currentMix, cancellationToken);
        if (path.StartsWithSegments("/Artists", out var songArtist)) return await ResolveArtists(Listed.SongArtists, songArtist, currentMix, cancellationToken);
        if (path.StartsWithSegments("/Mixes", out var mixOrUpdate)) return await ResolveMixes(mixOrUpdate, cancellationToken);
        if (path.StartsWithSegments("/StepArtists", out var stepArtist)) return await ResolveArtists(Listed.StepArtists, stepArtist, currentMix, cancellationToken);

        if (!path.StartsWithSegments("/Charts", out var rest)) return null;
        var segments = rest.Value?.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries)
                       ?? Array.Empty<string>();
        if (segments.Length == 0) return await ResolveChartList(currentMix);
        if (segments.Length != 3) return null;

        var resolution = await _charts.ResolveHistorical(segments[0], segments[1], segments[2],
            cancellationToken);
        if (resolution == null) return null;
        var chart = await _charts.FindInMixOrUrlMix(resolution.ChartId, currentMix, resolution.Mix, cancellationToken);
        if (chart == null) return null;

        return new StaticHeadModel(
            $"{chart.Song.Name} {chart.DifficultyString}",
            await Description(chart, cancellationToken),
            chart.Song.ImagePath.ToString(),
            $"https://piuscores.arroweclip.se{resolution.CanonicalPath}",
            chart.Song.Name.ToString(),
            chart.Song.Artist.ToString());
    }

    private async Task<string> Description(Chart chart, CancellationToken cancellationToken)
    {
        var facets = (await _mediator.Send(new GetChartVerdictQuery(chart.Id, chart.Mix), cancellationToken))
            .ToArray();
        var sentences = new[]
        {
            Numbers(chart, facets.OfType<PopulationVerdict>().FirstOrDefault()),
            Rerate(chart, facets.OfType<HistoryVerdict>().FirstOrDefault()),
            $"Difficulty, stats and leaderboard for {chart.Song.Name} {chart.DifficultyString} by {chart.Song.Artist}."
        };
        return string.Join(' ', sentences.OfType<string>());
    }

    private static string? Numbers(Chart chart, PopulationVerdict? population)
    {
        var numbers = new List<string>();
        if (chart.Song.Bpm is { } bpm) numbers.Add($"{BpmText.Of(bpm)} BPM");
        if (chart.NoteCount > 0) numbers.Add($"{chart.NoteCount:N0} notes");
        if (population is { ScoresTracked: > 0 })
        {
            var passRate = (int)Math.Round(population.PassRate * 100);
            var scores = population.ScoresTracked == 1 ? "score" : "scores";
            numbers.Add($"{passRate}% pass rate over {population.ScoresTracked:N0} {scores}");
        }

        return numbers.Count == 0 ? null : $"{string.Join(", ", numbers)}.";
    }

    private static string? Rerate(Chart chart, HistoryVerdict? history)
    {
        if (history == null) return null;
        var index = -1;
        for (var i = 0; i < history.Levels.Count; i++)
            if (history.Levels[i].Mix == chart.Mix)
            {
                index = i;
                break;
            }

        if (index <= 0) return null;
        var previous = history.Levels[index - 1];
        if (previous.Level == history.Levels[index].Level) return null;

        return $"Rerated from {chart.Type.GetShortHand()}{previous.Level} in {previous.Mix.GetName()}.";
    }

    private StaticHeadModel? ResolveLeaderboards(PathString path)
    {
        if (!_features.IsOn(FeatureToggle.Leaderboards)) return null;

        var section = _localizer["Leaderboards"].Value;
        var (route, title) = new[]
        {
            (LeaderboardsFrame.Overview, section),
            (LeaderboardsFrame.Rankings, $"{_localizer["Leaderboards: Rankings"]} — {section}"),
            (LeaderboardsFrame.Challenges, $"{_localizer["Weekly & Daily"]} — {section}"),
            (LeaderboardsFrame.Numbers, $"{_localizer["By the Numbers"]} — {section}"),
            (LeaderboardsFrame.HowItsCounted, $"{_localizer["How It's Counted"]} — {section}")
        }.FirstOrDefault(page => path.Equals(page.Item1, StringComparison.OrdinalIgnoreCase));
        if (route == null) return null;

        return new StaticHeadModel(title,
            _localizer["Where everyone who records their scores here stands, on every board."],
            null, $"https://piuscores.arroweclip.se{route}");
    }

    private async Task<StaticHeadModel> ResolveChartList(MixEnum mix)
    {
        var charts = (await _mediator.Send(new GetChartsQuery(mix))).ToArray();
        if (_features.IsOn(FeatureToggle.EveryMix))
            return new StaticHeadModel(ListHead.Title(_localizer, mix), ListHead.Description(_localizer, mix, charts.Length),
                null, "https://piuscores.arroweclip.se/Charts");

        var songs = charts.Select(c => c.Song.Name).Distinct().Count();
        return new StaticHeadModel(ChartListText.Title(_localizer, mix),
            _localizer[
                "Every chart on {0}: {1} songs and {2} charts. Search by song, artist, step artist, level, BPM or skill.",
                mix.GetName(), songs.ToString("N0"), charts.Length.ToString("N0")],
            null, "https://piuscores.arroweclip.se/Charts");
    }

    private async Task<StaticHeadModel> ResolveSongList(MixEnum mix, CancellationToken cancellationToken)
    {
        var songs = (await _mediator.Send(new GetChartsQuery(mix), cancellationToken)).Select(chart => chart.Song.PagePath()).Distinct().Count();
        return new StaticHeadModel(ListHead.TitleOfSongs(_localizer, mix), ListHead.DescriptionOfSongs(_localizer, mix, songs), null,
            "https://piuscores.arroweclip.se/Songs");
    }

    private async Task<StaticHeadModel?> ResolveSongs(PathString rest, MixEnum mix, CancellationToken cancellationToken)
    {
        if (!_features.IsOn(FeatureToggle.EveryMix) || rest.Value?.Trim('/') is var address && address?.Contains('/') == true) return null;
        if (string.IsNullOrEmpty(address)) return await ResolveSongList(mix, cancellationToken);
        var found = await _mediator.Send(new GetSongsAtAddressQuery(address, mix, null), cancellationToken);
        if (found.SharedBy.Count > 0)
            return new StaticHeadModel(SongText.TitleOf(found.SharedBy, _localizer), SongText.DescriptionOf(found.SharedBy, _localizer), null,
                $"https://piuscores.arroweclip.se/Songs/{ChartSlugs.SlugifySong(found.SharedBy[0].Song.Name)}");
        if (found.Page is not { } page) return null;
        var text = new SongText(_localizer, found.Known, page, mix);
        return new StaticHeadModel(text.Title, text.Description, page.Song.ImagePath.ToString(),
            $"https://piuscores.arroweclip.se{page.Song.PagePath()}", page.Song.Name.ToString(),
            ArtistsOfASongsPage: page.Artists.Select(artist => artist.ToString()).ToArray());
    }

    private async Task<StaticHeadModel?> ResolveArtists(Listed list, PathString rest, MixEnum mix, CancellationToken cancellationToken)
    {
        if (!_features.IsOn(FeatureToggle.EveryMix) || rest.Value?.Trim('/') is var address && address?.Contains('/') == true) return null;
        if (string.IsNullOrEmpty(address))
        {
            var people = await _mediator.Send(new GetPeopleListQuery(list, [mix], null) { PageSize = 1 }, cancellationToken);
            return new StaticHeadModel(ListHead.TitleOfPeople(_localizer, list, mix.GetName()), ListHead.DescriptionOfPeople(_localizer, list, mix, people.Count),
                null, $"https://piuscores.arroweclip.se{(list == Listed.SongArtists ? "/Artists" : "/StepArtists")}");
        }

        if (list == Listed.SongArtists)
        {
            if ((await _mediator.Send(new GetSongArtistQuery(address, mix, null), cancellationToken)).Page is not { } artist) return null;
            var text = new SongArtistText(_localizer, artist, mix);
            return HeadOf(artist, text.Title, text.Description);
        }

        if ((await _mediator.Send(new GetStepArtistQuery(address, mix, null), cancellationToken)).Page is not { } stepArtist) return null;
        var words = new StepArtistText(_localizer, stepArtist);
        return HeadOf(stepArtist, words.Title, words.Description);

        StaticHeadModel HeadOf(ArtistPage page, string title, string description)
        {
            return new StaticHeadModel(title, description, null, $"https://piuscores.arroweclip.se{page.Address}",
                OfAnArtist: new ArtistHeadModel(page.Name.ToString(), page.AlsoAs, list == Listed.SongArtists));
        }
    }

    private async Task<StaticHeadModel?> ResolveMixes(PathString rest, CancellationToken cancellationToken)
    {
        if (!_features.IsOn(FeatureToggle.EveryMix)) return null;
        var segments = rest.Value?.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries) ?? [];
        if (segments.Length == 0)
            return new StaticHeadModel(_localizer["Mixes since 1999"], _localizer["{0} mixes in order, with the songs each one brought, kept and dropped.", Enum.GetValues<MixEnum>().Length],
                null, "https://piuscores.arroweclip.se/Mixes");
        if (segments.Length > 2 || !ChartSlugs.TryParseMixSlug(segments[0], out var mix)) return null;
        if (segments.Length == 1)
        {
            var page = await _mediator.Send(new GetMixPageQuery(mix, null), cancellationToken);
            var text = new MixText(_localizer, page);
            return new StaticHeadModel(text.Title, text.Description, null, $"https://piuscores.arroweclip.se{mix.PagePath()}", OfAMix: new MixHeadModel(mix, page.Changed));
        }

        if ((await _mediator.Send(new GetUpdatePageQuery(mix, segments[1]), cancellationToken)).Page is not { } update) return null;
        var words = new UpdateText(_localizer, update);
        return new StaticHeadModel(words.Title, words.Description, null, $"https://piuscores.arroweclip.se{update.Name.PagePath()}", OfAnUpdate: new UpdateHeadModel(update.Name));
    }

    private async Task<StaticHeadModel?> ResolveTierLists(PathString rest, MixEnum mix,
        CancellationToken cancellationToken)
    {
        const string root = "https://piuscores.arroweclip.se/TierLists";
        var segments = rest.Value?.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries)
                       ?? Array.Empty<string>();
        if (segments.Length == 0)
            return (await _tierLists.Folders(mix, cancellationToken)).Count == 0
                ? null
                : new StaticHeadModel(TierListText.Title(TierListText.Heading(_localizer), mix),
                    _localizer["Every level on {0}, its charts sorted from the easiest to the hardest.", mix.GetName()],
                    null, root);
        if (segments.Length != 2 || !int.TryParse(segments[1], out var level)) return null;

        var list = await _tierLists.Folder(mix, segments[0], level, cancellationToken);
        if (list == null) return null;

        var description = _localizer["{0} {1} charts on {2}, sorted by how hard they are to pass.",
            list.Sections.Sum(s => s.Charts.Count), FolderLabels.WithLevel(_localizer, list.Folder, mix, level),
            mix.GetName()].Value;
        var rated = list.Sections.Where(s => s.Tier != TierListCategory.Unrecorded).SelectMany(s => s.Charts)
            .Select(c => c.Song.Name.ToString()).ToArray();
        if (rated.Length >= 6)
            description += " " + _localizer["Easiest: {0}, {1}, {2}. Hardest: {3}, {4}, {5}.",
                rated[0], rated[1], rated[2], rated[^1], rated[^2], rated[^3]];

        return new StaticHeadModel(TierListText.Title(TierListText.Heading(_localizer, list.Folder, level, mix), mix),
            description, null, $"{root}/{list.Folder}/{level}");
    }

    private async Task<StaticHeadModel?> ResolveMixChanges(PathString pair, MixEnum currentMix,
        CancellationToken cancellationToken)
    {
        var segments = pair.Value?.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries)
                       ?? Array.Empty<string>();
        MixEnum from, to;
        if (segments.Length == 2)
        {
            if (!ChartSlugs.TryParseMixSlug(segments[0], out from) ||
                !ChartSlugs.TryParseMixSlug(segments[1], out to)) return null;
        }
        else if (segments.Length == 0)
        {
            var ordered = Enum.GetValues<MixEnum>().OrderByDescending(m => m.DisplayOrder()).ToArray();
            var index = Math.Max(0, Array.IndexOf(ordered, currentMix));
            (from, to) = index + 1 < ordered.Length
                ? (ordered[index + 1], currentMix)
                : (currentMix, ordered[Math.Max(0, index - 1)]);
        }
        else
        {
            return null;
        }

        if (from == to) return null;

        var diff = await _mediator.Send(new GetMixDiffQuery(from, to), cancellationToken);
        var title = _localizer["Mix Changes: {0} to {1}", from.GetName(), to.GetName()];
        var description = diff.IsEmpty
            ? _localizer["No chart levels, songs or charts changed between {0} and {1} in Pump It Up.",
                from.GetName(), to.GetName()].Value
            : _localizer[
                "{0} changed {1} chart levels from {2} — {3} harder, {4} easier — added {5} songs and removed {6}.",
                to.GetName(), diff.Rerated.Count, from.GetName(), diff.RatedHarder, diff.RatedEasier,
                diff.ArrivedSongs.Count, diff.DepartedSongs.Count].Value;

        if (diff.Restepped.Count > 0)
            description += " " + _localizer["{0} charts were re-stepped.", diff.Restepped.Count];

        var canonical =
            $"https://piuscores.arroweclip.se/MixChanges/{ChartSlugs.MixSlug(from)}/{ChartSlugs.MixSlug(to)}";
        return new StaticHeadModel(title, description, null, canonical, null, null,
            new MixDiffHeadModel(from.GetName(), to.GetName(), diff.Rerated.Count, diff.ArrivedSongs.Count,
                diff.DepartedSongs.Count, diff.NoteCountsTracked ? diff.Restepped.Count : null));
    }

    private StaticHeadModel? ResolvePumbilityCalculator(PathString rest, MixEnum currentMix)
    {
        var segments = rest.Value?.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries)
                       ?? Array.Empty<string>();
        MixEnum mix;
        if (segments.Length == 0)
        {
            mix = PumbilityCalculatorMixes.All.Contains(currentMix) ? currentMix : PumbilityCalculatorMixes.All[0];
        }
        else if (segments.Length == 1 && ChartSlugs.TryParseMixSlug(segments[0], out mix) &&
                 PumbilityCalculatorMixes.All.Contains(mix))
        {
        }
        else
        {
            return null;
        }

        var name = mix.GetName();
        var title = _localizer["PUMBILITY Calculator — {0}", name];
        var description = mix == MixEnum.Phoenix2
            ? _localizer[
                "The Pump It Up Phoenix 2 PUMBILITY formula: Base(level) × (grade + plate), Base = 130 + 5 × level, singles priced one level up. Every grade multiplier and plate bonus, what any level and grade is worth, and how much scoring buys against passing."].Value
            : _localizer[
                "The Pump It Up Phoenix PUMBILITY formula: Base(level) × grade, Base = 100 + 5 × (level − 10) × (level − 9), plates ×1.0. Every grade multiplier, what any level and grade was worth, and how much scoring bought against passing."].Value;
        return new StaticHeadModel(title, description, null,
            $"https://piuscores.arroweclip.se{PumbilityCalculatorMixes.PathFor(mix)}",
            Calculator: new PumbilityCalculatorHeadModel(name));
    }

    private StaticHeadModel? ResolvePhoenixCalculator(PathString rest, MixEnum currentMix)
    {
        var segments = rest.Value?.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries)
                       ?? Array.Empty<string>();
        MixEnum mix;
        if (segments.Length == 0)
        {
            mix = ScoreCalculatorMixes.All.Contains(currentMix) ? currentMix : ScoreCalculatorMixes.All[0];
        }
        else if (segments.Length == 1 && ChartSlugs.TryParseMixSlug(segments[0], out mix) &&
                 ScoreCalculatorMixes.All.Contains(mix))
        {
        }
        else
        {
            return null;
        }

        var name = mix.GetName();
        var title = _localizer["Phoenix Score Calculator — {0}", name];
        var description = mix == MixEnum.Phoenix2
            ? _localizer[
                "The Pump It Up Phoenix 2 score formula and letter grades: judgement-weighted accuracy out of 1,000,000, floors A 800k · A+ 900k · AA 920k · AA+ 940k, what each judgement costs, and what real scores look like at every level."].Value
            : _localizer[
                "The Pump It Up Phoenix score formula and letter grades: judgement-weighted accuracy out of 1,000,000, floors A 750k · A+ 825k · AA 900k · AA+ 925k, what each judgement costs, and what real scores look like at every level."].Value;
        return new StaticHeadModel(title, description, null,
            $"https://piuscores.arroweclip.se{ScoreCalculatorMixes.PathFor(mix)}",
            ScoreCalculator: new ScoreCalculatorHeadModel(name));
    }

    private StaticHeadModel ResolveMarchOfMurlocsRules()
    {
        return new StaticHeadModel(
            "March of Murlocs · " + _localizer["How March of Murlocs works"],
            _localizer["One session of 1 hour 45 minutes. Play as many charts as you can and bank points for how hard each one is and how well you played it. The board ranks sessions, so every attempt is its own shot."],
            null,
            $"https://piuscores.arroweclip.se{MoMText.RulesRoute}");
    }

    private async Task<StaticHeadModel?> ResolveMarchOfMurlocs(Guid? seasonId, MixEnum currentMix,
        CancellationToken cancellationToken)
    {
        var mix = currentMix.HasMarchOfMurlocs() ? currentMix : MixEnum.Phoenix;
        var page = await _mediator.Send(new GetMoMSeasonPageQuery(mix, seasonId), cancellationToken);
        if (page == null) return null;
        var sessions = page.Boards.Sum(b => b.Rows.Count);
        var canonical = page.Season.IsLive ? MoMText.SeasonRoute : MoMText.SeasonPath(page.Season.Id);
        return new StaticHeadModel(
            $"March of Murlocs · {page.Season.Name}",
            _localizer["The quarterly Pump It Up stamina ladder: 1 hour 45 minutes to bank as many points as you can. {0} sessions on the {1} boards.",
                sessions, page.Season.Name],
            null,
            $"https://piuscores.arroweclip.se{canonical}");
    }

    private async Task<StaticHeadModel> ResolveWeeklyCharts(MixEnum currentMix,
        CancellationToken cancellationToken)
    {
        var mix = currentMix.HasWeeklyBoard() ? currentMix : MixEnum.Phoenix;
        var drawn = (await _mediator.Send(new GetWeeklyChartsQuery(mix), cancellationToken)).Select(c => c.ChartId).ToArray();
        var daily = await _mediator.Send(new GetDailyStepQuery(mix), cancellationToken);

        var jacketChartId = daily?.ChartId ?? await FirstOfTheWeek(mix, drawn, cancellationToken);
        var jacket = jacketChartId is { } id
            ? (await _charts.FindChart(id, mix, cancellationToken))?.Song.ImagePath.ToString()
            : null;

        return new StaticHeadModel(
            _localizer["Weekly Charts"],
            _localizer[
                "{0} Pump It Up challenge charts this week, a daily chart with live standings, and the monthly PUMBILITY board.",
                drawn.Length],
            jacket,
            "https://piuscores.arroweclip.se/WeeklyCharts");
    }

    private async Task<Guid?> FirstOfTheWeek(MixEnum mix, IReadOnlyCollection<Guid> drawn, CancellationToken cancellationToken)
    {
        var charts = (await _mediator.Send(new GetChartsQuery(mix, ChartIds: drawn), cancellationToken)).ToDictionary(c => c.Id);
        return drawn.OrderBy(id => WeeklyBoardOrder.SortKey(charts.GetValueOrDefault(id))).Select(id => (Guid?)id).FirstOrDefault();
    }
}
