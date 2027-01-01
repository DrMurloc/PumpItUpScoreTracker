using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Patches;

internal sealed class PlaceInTheCatalog(SongCatalog catalog, string version, IReadOnlyCollection<PatchSongRecord> update)
{
    private static readonly MixEnum[] OfRise = [MixEnum.Rise, MixEnum.RiseArcade];

    public static PatchPlanRecord For(PatchPlanRecord plan, SongCatalog catalog)
    {
        var place = new PlaceInTheCatalog(catalog, plan.Version, plan.Songs);
        return plan with { Songs = plan.Songs.Select(song => song.Standing == PatchStanding.IsIn ? song : place.Of(song)).ToArray() };
    }

    public PatchSongRecord Of(PatchSongRecord song)
    {
        var placed = Placed(song);
        return placed with { Disagreements = placed.Disagreements.OrderBy(about => about is ChangedSince or NotWritten).ToArray() };
    }

    private PatchSongRecord Placed(PatchSongRecord song)
    {
        var (said, known) = (new List<PatchDisagreement>(), (CatalogSong?)null);
        song = song with { Charts = song.Charts.Select(chart => chart with { Joins = null, IsThere = false }).ToArray(), Disagreements = song.Disagreements.Where(about => !IsAboutTheCatalog(about)).ToArray(), SongId = null };
        if (song.HalfDoubles is { } wished) return OfRiseMix(song, wished);

        var key = SongKey.Of(song.Name);
        var same = catalog.Songs.Where(each => SongKey.Of(each.Name) == key).ToArray();
        if (same.Where(each => each.On(MixEnum.Phoenix2).Count > 0).ToArray() is [var inAlready]) same = [inAlready];
        if (same.Length > 1)
        {
            var several = new SeveralInTheCatalog(same.Select(each => each.Name).ToArray());
            if (song.ChoiceIn(several) == null) return Is(PatchStanding.Doubtful, several);
        }
        else known = same.FirstOrDefault();

        if (same.Length == 0 && Alike(song, key) is { } like)
            if (song.ChoiceIn(like) is not { } which) return Is(PatchStanding.Doubtful, like);
            else if (catalog.Songs.Where(each => each.Name == which).ToArray() is { Length: > 0 } chosen)
                if (chosen is [var one]) known = one;
                else return Is(PatchStanding.Doubtful, new SeveralInTheCatalog(chosen.Select(each => each.Name).ToArray()));

        var others = known?.Charts.Select(chart => chart.Mix).Distinct().Where(mix => mix != MixEnum.Phoenix2 && !OfRise.Contains(mix)).ToArray() ?? [];
        if (known != null && known.On(MixEnum.Phoenix2).Count == 0 && (others.Length > 0 || known.On(MixEnum.Rise).Count == 0))
        {
            if (song.ChoiceIn(new OnOtherMixes(others)) == null) return Is(PatchStanding.Doubtful, new OnOtherMixes(others));
            known = null;
        }

        if (known is { Artist: { } onRise } && known.On(MixEnum.Phoenix2).Count == 0 && !ArtistsOf(song).Contains(ArtistKey(onRise)))
        {
            var another = new SameNameByAnother(known.Name, onRise);
            if (song.ChoiceIn(another) is not { } choice) return Is(PatchStanding.Doubtful, another);
            if (choice == PatchQuestions.IsNew) known = null;
        }

        if (known?.On(MixEnum.Phoenix2) is { Count: > 0 } there) return OnPhoenix2(song with { SongId = known.Id }, known, there);
        if (SharesItsKoreanName(song, known) is { Count: > 0 } sharing) return Is(PatchStanding.Doubtful, new KoreanNameTaken(song.KoreanName!, sharing));
        if (known == null) return Is(PatchStanding.New);
        song = song with { SongId = known.Id, Charts = Paired(song, known.On(MixEnum.Rise), said, true) };
        return Is(PatchStanding.Joins);

        PatchSongRecord Is(PatchStanding standing, params PatchDisagreement[] why) => song with { Standing = standing, Disagreements = [.. song.Disagreements, .. said, .. why] };
    }

    private PatchSongRecord OnPhoenix2(PatchSongRecord song, CatalogSong known, IReadOnlyList<CatalogChart> there)
    {
        var charts = there.Select(chart => chart.Chart).ToArray();
        song = song with { Charts = song.Charts.Select(chart => chart with { IsThere = charts.Contains(chart.Chart) }).ToArray() };
        var (missing, more) = (song.Charts.Where(chart => !chart.IsThere).Select(chart => chart.Chart).ToArray(), charts.Except(song.Charts.Select(chart => chart.Chart)).ToArray());
        if (missing.Length == 0) return song with { Standing = PatchStanding.IsIn, Disagreements = [] };
        if (more.Length > 0 || there.Any(chart => chart.AddedIn == null || PatchNumber.Of(chart.AddedIn) != PatchNumber.Of(version)))
            return song with { Standing = PatchStanding.IsIn, Disagreements = [new OtherChartsOnPhoenix2(InOrder(more), InOrder(missing))] };

        var said = new List<PatchDisagreement>();
        var left = known.On(MixEnum.Rise).Where(chart => there.All(each => each.Id != chart.Id)).ToArray();
        song = song with { Standing = PatchStanding.IsPartlyIn, Charts = Paired(song, left, said, false) };
        return song with { Disagreements = [.. song.Disagreements.Where(about => about switch { NotOneVideo one => missing.Contains(one.Chart), NothingSays { What: PatchDetail.StepArtist } nobody => nobody.Charts.Intersect(missing).Any(), _ => false }), .. said] };
    }

    private static PatchChartRecord[] Paired(PatchSongRecord song, IReadOnlyCollection<CatalogChart> rise, List<PatchDisagreement> said, bool saysWhatIsLeft)
    {
        var singles = rise.Where(chart => chart.Chart.Type == ChartType.Single).ToLookup(chart => chart.Chart.Level, chart => chart.Id);
        var pairs = RisePairs.Of(song.Charts.Where(chart => chart is { Chart.Type: ChartType.Single, IsThere: false }).Select(chart => chart.Chart.Level), singles.Select(level => level.Key));
        var riseOf = pairs.RiseOf.ToDictionary();
        foreach (var (arcade, near) in pairs.Open)
        {
            var open = new PairLeftOpen(new UpdateChart(ChartType.Single, arcade), near);
            if (song.ChoiceIn(open) is not { } choice) said.Add(open);
            else if (int.TryParse(choice, out var level)) riseOf[arcade] = level;
        }

        if (saysWhatIsLeft && pairs.Left.Count > 0 && song.ChoiceIn(new RiseSinglesLeft(pairs.Left)) == null) said.Add(new RiseSinglesLeft(pairs.Left));
        return song.Charts.Select(chart => chart is { Chart.Type: ChartType.Single, IsThere: false } && riseOf.TryGetValue(chart.Chart.Level, out var level) ? chart with { Joins = singles[level].First() } : chart).ToArray();
    }

    private PatchSongRecord OfRiseMix(PatchSongRecord song, IReadOnlyList<int> wished)
    {
        var (nowhere, called) = (new NotOnRise(null, []), song.ChoiceIn(new NotOnRise(null, [])));
        if (called == PatchQuestions.None) return song with { Standing = PatchStanding.IsIn, Charts = [], Disagreements = [] };
        var key = SongKey.Of(called ?? song.Name);
        if (catalog.Songs.Where(each => SongKey.Of(each.Name) == key && HalfDoublesOf(each).Count > 0).ToArray() is not [var known]) return song with { Standing = PatchStanding.OfRiseMix, Charts = [], Disagreements = [nowhere] };

        var (onRise, said) = (HalfDoublesOf(known), new List<PatchDisagreement>());
        var levels = wished.Count == 0 ? onRise.Select(chart => chart.Chart.Level).ToHashSet() : wished.Where(level => onRise.Any(chart => chart.Chart.Level == level)).ToHashSet();
        foreach (var missing in wished.Where(level => onRise.All(chart => chart.Chart.Level != level)).Select(level => new NotOnRise(new UpdateChart(ChartType.HalfDouble, level), onRise.Select(chart => chart.Chart).Where(chart => !wished.Contains(chart.Level)).ToArray())))
            if (song.ChoiceIn(missing) is not { } choice) said.Add(missing);
            else if (onRise.FirstOrDefault(chart => chart.Chart.ToString() == choice) is { } instead) levels.Add(instead.Chart.Level);

        var onPhoenix2 = known.Charts.Where(chart => chart.Mix == MixEnum.Phoenix2).Select(chart => chart.Id).ToHashSet();
        var charts = onRise.Where(chart => levels.Contains(chart.Chart.Level)).OrderBy(chart => chart.Chart.Level).Select(chart => new PatchChartRecord(chart.Chart, null, null, chart.Id) { IsThere = onPhoenix2.Contains(chart.Id) }).ToArray();
        return song with { Name = called == null ? known.Name : song.Name, SongId = known.Id, Artist = known.Artist, Jacket = known.Jacket, Charts = charts, Disagreements = said, Standing = said.Count == 0 && charts.All(chart => chart.IsThere) ? PatchStanding.IsIn : PatchStanding.OfRiseMix };

        static IReadOnlyList<CatalogChart> HalfDoublesOf(CatalogSong song) => song.On(MixEnum.Rise).Where(chart => chart.Chart.Type == ChartType.HalfDouble).ToArray();
    }

    private static HashSet<string> ArtistsOf(PatchSongRecord song) => new[] { song.Artist, song.ArtistInTheNotice }.OfType<string>().Select(ArtistKey).ToHashSet();

    private SomethingLikeIt? Alike(PatchSongRecord song, string key)
    {
        var by = ArtistsOf(song);
        var alike = catalog.Songs.Where(each => each.Artist != null && by.Contains(ArtistKey(each.Artist)) && SongKey.IsAlike(SongKey.Of(each.Name), key)).Select(each => each.Name).ToArray();
        return alike.Length > 0 ? new SomethingLikeIt(alike) : null;
    }

    private IReadOnlyList<string> SharesItsKoreanName(PatchSongRecord song, CatalogSong? known)
    {
        if (song.KoreanName is not { } korean) return [];
        var (key, own) = (SongKey.Of(korean), new[] { song.Name, known?.Name ?? song.Name }.Select(SongKey.Of).ToArray());
        return
        [
            .. catalog.KoreanNames.Where(each => SongKey.Of(each.Korean) == key && !own.Contains(SongKey.Of(each.Song))).Select(each => each.Song),
            .. update.Where(other => !other.IsOfRiseMix && !own.Contains(SongKey.Of(other.Name)) && other.KoreanName == korean && catalog.KoreanNames.All(each => SongKey.Of(each.Song) != SongKey.Of(other.Name))).Select(other => other.Name)
        ];
    }

    public static bool IsAboutTheCatalog(PatchDisagreement about) => about is KoreanNameTaken or SomethingLikeIt or SeveralInTheCatalog or OtherChartsOnPhoenix2 or OnOtherMixes or SameNameByAnother or RiseSinglesLeft or PairLeftOpen or NotOnRise;

    private static UpdateChart[] InOrder(IEnumerable<UpdateChart> charts) => charts.OrderBy(chart => chart.Type).ThenBy(chart => chart.Level).ToArray();

    private static string ArtistKey(string artist) => SongKey.WithoutKorean(artist) is { Length: > 0 } key ? key : SongKey.Of(artist);
}
