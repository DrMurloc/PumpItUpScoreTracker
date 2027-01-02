using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;

namespace ScoreTracker.Tests.TestHelpers;

public abstract class MixTestBase : FilterHandlerTestBase
{
    private readonly List<Chart> _charts = [];
    private readonly List<VersionStamp> _versions = [];

    protected MixTestBase()
    {
        Charts.Setup(c => c.GetSongNames(It.IsAny<Name>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Name, Name>());
        foreach (var mix in Enum.GetValues<MixEnum>().Where(mix => mix is not (MixEnum.Pro or MixEnum.Pro2)))
            Update(mix, "1.00.0", new DateOnly(1999, 1, 1).AddMonths(mix.DisplayOrder()), 10);
    }

    private protected VersionStamp Update(MixEnum mix, string name, DateOnly? day, int order)
    {
        var update = new VersionStamp(mix, name, day, order);
        _versions.Add(update);
        return update;
    }

    private protected Guid A(string song, ChartType type, params AMixWithIt[] on)
    {
        var id = Guid.NewGuid();
        foreach (var there in on)
        {
            var chart = new ChartBuilder().WithId(id).WithSongName(song).WithArtist($"The maker of {song}").WithType(type).WithOriginalMix(on[0].Mix)
                .WithMix(there.Mix).WithLevel(there.Level).WithNoteCount(there.Notes);
            if (there.Slot is { } slot) chart.WithSlot(slot);
            _charts.Add(chart.Build() with { AddedIn = there.Update ?? _versions.First(version => version.Mix == there.Mix), IsGhost = there.IsGhost });
        }

        SeedCatalog(Catalogs.Of(_versions, _charts.ToArray()));
        return id;
    }

    private protected Guid A(string song, ChartType type, params (MixEnum Mix, int Level)[] on)
    {
        return A(song, type, on.Select(there => new AMixWithIt(there.Mix, there.Level)).ToArray());
    }

    private protected Task<MixPage> Page(MixEnum mix, MixEnum? from = null, MixChange? show = null, Guid? reader = null)
    {
        return MixPageHandler().Handle(new GetMixPageQuery(mix, reader) { ComparedWith = from, Show = show }, CancellationToken.None);
    }

    private protected Task<UpdateAtAnAddress> At(MixEnum mix, string update)
    {
        return UpdatePageHandler().Handle(new GetUpdatePageQuery(mix, update), CancellationToken.None);
    }

    private protected static string Said(SongWithCharts song)
    {
        return $"{song.Song.Name} {string.Join(" ", song.Charts.Select(chart => chart.DifficultyString))}";
    }

    private protected static string Said(ChangedChart chart)
    {
        return $"{chart.Chart.Song.Name} {chart.Chart.DifficultyString}{(chart.Before == null ? "" : $" from {chart.Before.DifficultyString}")}";
    }

    private protected sealed record AMixWithIt(MixEnum Mix, int Level)
    {
        public int? Notes { get; init; }

        public LegacySlot? Slot { get; init; }

        public VersionStamp? Update { get; init; }

        public bool IsGhost { get; init; }
    }
}
