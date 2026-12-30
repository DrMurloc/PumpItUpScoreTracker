using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public static class SampleLives
{
    public static readonly IReadOnlyList<LifeEvent> Rerated =
    [
        new(MixEnum.Phoenix, LifeEventKind.Debuted) { Day = new DateOnly(2023, 7, 4), Patch = "v1.00.0", Level = 20 },
        new(MixEnum.Phoenix2, LifeEventKind.Rerated) { Day = new DateOnly(2026, 7, 9), Patch = "v1.00.0", Level = 21, Harder = 1 }
    ];

    public static readonly IReadOnlyList<LifeEvent> BackAgain =
    [
        new(MixEnum.Prime, LifeEventKind.Debuted) { Level = 22 },
        new(MixEnum.Prime2, LifeEventKind.Rerated) { Day = new DateOnly(2016, 11, 28), Level = 23, Harder = 1 },
        new(MixEnum.Phoenix, LifeEventKind.Removed) { Day = new DateOnly(2023, 7, 4), Patch = "v1.00.0" },
        new(MixEnum.Phoenix, LifeEventKind.Revived) { Day = new DateOnly(2024, 5, 27), Patch = "v2.00.0", Level = 22, Harder = -1 }
    ];

    public static readonly IReadOnlyList<LifeEvent> OnlyItsDebut = [new(MixEnum.XX, LifeEventKind.Debuted) { Day = new DateOnly(2019, 1, 7), Level = 21 }];
}
