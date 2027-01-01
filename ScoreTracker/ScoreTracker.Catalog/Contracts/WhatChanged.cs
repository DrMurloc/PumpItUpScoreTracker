using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Contracts;

public enum MixChange
{
    Uprated,
    Downrated,
    NewSongs,
    NewCharts,
    Back,
    Left,
    Restepped
}

[ExcludeFromCodeCoverage]
public sealed record WhatChanged(MixEnum From, MixEnum To, IReadOnlyDictionary<MixChange, int> Counts)
{
    public bool AreOnOneScale { get; init; }

    public MixChange? Shown { get; init; }

    public IReadOnlyList<SongWithCharts> Songs { get; init; } = [];

    public IReadOnlyList<ChangedChart> Charts { get; init; } = [];

    public int NotesNobodyKnows { get; init; }

    public SongsFromElsewhere? CameOver { get; init; }

    public ChartsInTheList? InTheChartList { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record ChangedChart(Chart Chart, Chart? Before = null);

[ExcludeFromCodeCoverage]
public sealed record SongsFromElsewhere(int Songs, MixEnum? Mix);

[ExcludeFromCodeCoverage]
public sealed record ChartsInTheList(MixEnum On, string Filter, int Charts);
