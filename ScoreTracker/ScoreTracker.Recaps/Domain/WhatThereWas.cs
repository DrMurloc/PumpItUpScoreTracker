using ScoreTracker.Domain.Records;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain;

internal sealed record WhatThereWas(
    RecapEdition Edition,
    IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> Charts,
    IReadOnlyList<PlayerMadeCommunity> Communities,
    IReadOnlyDictionary<Guid, double> Popularity,
    IReadOnlySet<Guid> HardmodeCharts,
    IReadOnlySet<WeeklyBoardChart> WeeklyCharts,
    IReadOnlyDictionary<Guid, decimal> BracketShares);
