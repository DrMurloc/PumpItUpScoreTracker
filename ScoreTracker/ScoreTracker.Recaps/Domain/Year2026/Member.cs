using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Member
{
    private readonly long? _firstDatedPlay;
    private readonly DateTimeOffset? _firstPlayWithoutADate;
    private readonly IReadOnlySet<Guid> _passed;
    private readonly IReadOnlySet<Guid> _tried;

    public Member(RecapPlayer player)
    {
        Id = player.Id;
        PlaysPhoenix2 = player.Scores.Mixes.TryGetValue(MixEnum.Phoenix2, out var onPhoenix2);
        DaysForTheFlag = OwnDays.WithAPlayForTheFlag(player);
        DaysOnPhoenix2 = OwnDays.WithAPlayOnPhoenix2(player);
        _firstDatedPlay = OwnDays.FirstPlayOnPhoenix2(player)?.At.ToUnixTimeSeconds();
        _firstPlayWithoutADate = onPhoenix2?.Plays.FirstOrDefault(play => !play.HasADate)?.At;
        _passed = onPhoenix2?.PassedCharts.Keys.ToHashSet() ?? new HashSet<Guid>();
        _tried = onPhoenix2?.Plays.Select(play => play.Chart.Id).ToHashSet() ?? new HashSet<Guid>();
    }

    public Guid Id { get; }

    public bool PlaysPhoenix2 { get; }

    public IReadOnlySet<DateOnly> DaysForTheFlag { get; }

    public IReadOnlySet<DateOnly> DaysOnPhoenix2 { get; }

    public bool HasPassed(Guid chartId)
    {
        return _passed.Contains(chartId);
    }

    public bool HasTried(Guid chartId)
    {
        return _tried.Contains(chartId);
    }

    public bool HadScoredBefore(DateTimeOffset moment)
    {
        return _firstDatedPlay < moment.ToUnixTimeSeconds() || _firstPlayWithoutADate < moment;
    }
}
