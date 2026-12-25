using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

public sealed record OlderMixesSlide(IReadOnlyList<SongsOfAMix> Mixes)
{
    private const int MissingAtMost = 3;
    private const int YearsOfATimeMachine = 15;

    public bool IsOnRise { get; init; }

    public TwoSongsOfADay? TwoSongs { get; init; }

    public OlderMixesForm Form()
    {
        if (!IsOnRise && Missing().Count <= MissingAtMost
                      && Mixes.Any(mix => mix is { Mix: MixEnum.FirstDanceFloor, Songs: > 0 }))
            return OlderMixesForm.EveryPump;

        return TwoSongs?.YearsApart() >= YearsOfATimeMachine
            ? OlderMixesForm.TimeMachine
            : OlderMixesForm.OlderPumps;
    }

    public IReadOnlyList<MixEnum> Missing()
    {
        return Mixes.Where(mix => mix.Songs == 0).Select(mix => mix.Mix).ToArray();
    }
}

public enum OlderMixesForm
{
    EveryPump,
    TimeMachine,
    OlderPumps
}

[ExcludeFromCodeCoverage]
public sealed record SongsOfAMix(MixEnum Mix, int Songs);

public sealed record TwoSongsOfADay(DateOnly Day, SongOfAMix Oldest, SongOfAMix Newest, int MinutesApart)
{
    private const int MinutesWorthTelling = 90;

    public int YearsApart()
    {
        return Newest.CameOutIn() - Oldest.CameOutIn();
    }

    public bool WerePlayedCloseTogether()
    {
        return MinutesApart <= MinutesWorthTelling;
    }
}

public sealed record SongOfAMix(Guid ChartOfTheSongId, MixEnum Mix)
{
    public int CameOutIn()
    {
        return OlderMixes.CameOutIn[Mix];
    }
}
