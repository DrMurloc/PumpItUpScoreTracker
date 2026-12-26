using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Web.Components.Recaps.Parts;

public static class Poses
{
    public static readonly Pose AtEase = new(new(12, .7), [new(12, 14), new(12, 22)],
            [[new(9.2, 12.8), new(3.4, 17.8), new(5.6, 23.4)], [new(14.8, 12.8), new(24.2, 9.4), new(25, .6)]],
            [[new(10.4, 24), new(8.6, 37.8)], [new(13.6, 24), new(15.4, 37.8)]])
        { MovedToTheMiddleBy = -1.6 };

    public static readonly Pose Cheering = new(new(12, .9), [new(12, 14), new(12, 22)],
        [[new(9.2, 12.8), new(-1.6, 1.8)], [new(14.8, 12.8), new(25.6, 1.8)]],
        [[new(10.4, 24), new(6.2, 37.8)], [new(13.6, 24), new(17.8, 37.8)]]);

    public static readonly Pose OnTheirHands = new(new(12, .9), [new(12, 14), new(12, 22)],
            [[new(9.2, 12.8), new(-4.4, -10.6)], [new(14.8, 12.8), new(28.4, -10.6)]],
            [[new(10.4, 24), new(4.6, 37.8)], [new(13.6, 24), new(19.4, 37.8)]])
        { Top = -12.3 };

    public static readonly Pose Waving = new(new(12.4, 0.8), [new(12.2, 14), new(12, 22)],
            [[new(9.2, 12.8), new(2.4, 16.6), new(7, 21.4)], [new(14.8, 12.6), new(22.2, 5.6), new(21.6, -6.4)]],
            [[new(10.2, 24), new(6.4, 37.8)], [new(13.8, 24), new(18.8, 30.4), new(17.4, 37.8)]]);

    public static readonly Pose RunningAhead = new(new(12.6, .9), [new(12.3, 14), new(11.7, 21.8)],
        [[new(9.6, 13), new(1.4, 15.4), new(2.8, 23.2)], [new(15, 12.4), new(24, 7.2), new(23.4, -3.8)]],
        [[new(13.2, 23.8), new(20.2, 27), new(17.6, 34.6)], [new(10.4, 23.8), new(7.6, 30.8), new(4.4, 38)]]);

    private static readonly IReadOnlyDictionary<PlayerType2026, Pose> UpClose = new Dictionary<PlayerType2026, Pose>
    {
        [PlayerType2026.Regular] = new(new(12, 0.7), [new(12, 14), new(12, 22)],
            [[new(9.4, 12.8), new(0.4, 11), new(0.4, 1.6)], [new(14.6, 12.3), new(25, 12.3)]],
            [[new(10, 24), new(10, 37.8)], [new(14, 24), new(14, 37.8)]]),
        [PlayerType2026.PartyPlayer] = new(new(12, 0.9), [new(12, 14), new(12, 22)],
            [[new(9.2, 12.8), new(-1.6, 1.8)], [new(14.8, 12.8), new(25.6, 1.8)]],
            [[new(10.4, 24), new(6.2, 37.8)], [new(13.6, 24), new(17.8, 37.8)]])
            { MovedToTheMiddleBy = -1 },
        [PlayerType2026.PumpMashter] = new(new(12, 2.3), [new(12, 15.6), new(12, 22.4)],
            [[new(8.8, 14.4), new(1.4, 14.4), new(1.4, 5.4)], [new(15.2, 14.4), new(22.6, 14.4), new(22.6, 5.4)]],
            [[new(10, 24.6), new(6.4, 30.6), new(6.4, 37.4)], [new(14, 24.6), new(21, 25.6), new(20.4, 33)]])
            { Boots = [[new(3.2, 38), new(7.4, 38)], [new(18.4, 33.6), new(23, 33.6)]], TrunkWidth = 8.6 },
        [PlayerType2026.WildCard] = new(new(8.4, 1.3), [new(9, 14.2), new(10.8, 21.6)],
            [[new(6.4, 13.4), new(2, 19.4)], [new(11.6, 13.2), new(17, 17.4)]],
            [[new(10, 24), new(9.2, 37.8)], [new(12.4, 22.8), new(23.6, 10.4)]]),
        [PlayerType2026.Collector] = new(new(12, 7.7), [new(12, 20.6), new(12, 26)],
            [[new(9.2, 19.4), new(0.2, 13), new(3.8, -3.6)], [new(14.8, 19.4), new(23.8, 13), new(20.2, -3.6)]],
            [[new(10, 28), new(10, 37.8)], [new(14, 28), new(14, 37.8)]])
            { Holds = "M4.8-11.4H19.2V-8.800C19.2-5.2 16.6-3.2 13.8-3.2H10.2C7.4-3.2 4.8-5.2 4.8-8.800Z", Top = -11.8, MovedToTheMiddleBy = -1.6 },
        [PlayerType2026.Trendsetter] = new(new(11.4, 1.1), [new(11.4, 14), new(12.4, 22)],
            [[new(14.4, 12.6), new(22.6, 8.6), new(26, -2.4)], [new(8.6, 12.8), new(1.8, 17.6), new(8.4, 21.8)]],
            [[new(11, 24), new(8.4, 37.8)], [new(14, 24), new(21.4, 37.2)]])
            { MovedToTheMiddleBy = -2.4 },
        [PlayerType2026.Hipster] = new(new(12, 0.7), [new(12, 14), new(12, 22)],
            [[new(8.8, 12.8), new(4.6, 18.2), new(15, 18.2)], [new(15.2, 12.8), new(19.4, 18.2), new(9, 18.2)]],
            [[new(10.6, 24), new(15.2, 37.8)], [new(13.4, 24), new(8.8, 37.8)]]),
        [PlayerType2026.Specialist] = new(new(12, 0.7), [new(12, 14), new(12, 22)],
            [[new(9.4, 12.6), new(-1.4, 12.6)], [new(14.6, 12.6), new(25.4, 12.6)]],
            [[new(11, 24), new(11.4, 37.8)], [new(13.6, 24), new(19.4, 27.8), new(14.8, 32.6)]]),
        [PlayerType2026.Perfectionist] = new(new(12, 3.1), [new(12, 16), new(12, 23)],
            [[new(9.4, 14.8), new(0, 7), new(1.6, -3.8), new(9.4, -8.6)], [new(14.6, 14.8), new(24, 7), new(22.4, -3.8), new(14.6, -8.6)]],
            [[new(10.6, 25), new(11.8, 38)], [new(13.4, 25), new(12.2, 38)]])
            { Top = -10.4, MovedToTheMiddleBy = -2.6 },
        [PlayerType2026.Grinder] = new(new(17.2, 4.7), [new(13.6, 16.4), new(9.2, 23.4)],
            [[new(15, 15.4), new(25, 16.2)], [new(13, 18.4), new(24.4, 21)]],
            [[new(8, 25), new(1.8, 37.6)], [new(9.8, 25), new(15.4, 29.6), new(12.6, 37.8)]]),
        [PlayerType2026.CoolHead] = new(new(12, 10.3), [new(12, 23), new(12, 31)],
            [[new(9, 22), new(4.2, 28), new(6.6, 33)], [new(15, 22), new(19.8, 28), new(17.4, 33)]],
            [[new(10.6, 33.4), new(3, 35.2), new(12, 37.6), new(21, 35.2), new(13.4, 33.4)]])
            { Holds = "M10.2 34.2h3.6v2.200h-3.600z" },
        [PlayerType2026.QuickStop] = new(new(12.8, 0.7), [new(12.6, 14), new(12, 22)],
            [[new(15, 12.6), new(24.8, 10.4), new(25, 0.8)], [new(9.8, 12.8), new(4.6, 18.6), new(1.4, 22)]],
            [[new(11.2, 24), new(8.6, 31), new(3, 37.4)], [new(13, 24), new(16.8, 30.8), new(18.4, 37.8)]])
            { MovedToTheMiddleBy = -1.6 },
        [PlayerType2026.Explorer] = new(new(10.6, 1.1), [new(10.6, 14.2), new(10.6, 22)],
            [[new(13.4, 12.8), new(25, 8.4), new(20.4, -2.2)], [new(7.8, 13), new(1.4, 17.8), new(7, 22)]],
            [[new(9, 24), new(8.6, 37.8)], [new(12.6, 24), new(19.4, 25.4), new(19, 32.6)]])
            { Holds = "M13.4 39.8 15.2 35h7.4L24 39.8z", MovedToTheMiddleBy = -2 },
        [PlayerType2026.PassPusher] = new(new(13, 1.3), [new(12.8, 14), new(11.8, 20.6)],
            [[new(15.4, 12.4), new(26, 5.2)], [new(10.2, 12.8), new(-0.6, 8.6)]],
            [[new(12.6, 23), new(22, 24.6)], [new(10.6, 23), new(5.6, 28.4), new(1.8, 35)]]),
        [PlayerType2026.Marathoner] = new(new(15.2, 0.7), [new(13.6, 13.8), new(11.4, 21.6)],
            [[new(12, 12.8), new(4.6, 15), new(3, 8)], [new(15.6, 13.8), new(18.2, 19.4), new(23, 17)]],
            [[new(12, 23.6), new(18.6, 26.6), new(17.2, 34.6)], [new(10.6, 23.6), new(8, 31.4), new(1, 31.8)]]),
        [PlayerType2026.Loyalist] = new(new(9.6, 8.7), [new(9.6, 21.8), new(9.8, 28.4)],
            [[new(12.4, 20.4), new(23, 16.8)]],
            [[new(11, 30.4), new(18.4, 30.4), new(18.4, 37.8)], [new(8.8, 30.4), new(8.4, 37), new(1.8, 37.4)]])
            { Holds = "M24 6.600 28.800 11.4 24 16.2 19.2 11.4z" }
    };

    private static readonly IReadOnlyDictionary<PlayerType2026, IReadOnlyList<Pose>> FromAfar =
        new Dictionary<PlayerType2026, IReadOnlyList<Pose>>
        {
            [PlayerType2026.Regular] =
            [
                new(new(12, 5), [new(12, 14), new(12, 22)],
                    [[new(9.4, 12.8), new(4.6, 10.4), new(4.6, 2)], [new(14.6, 12.3), new(22.2, 12.3)]],
                    [[new(10, 24), new(10, 37.8)], [new(14, 24), new(14, 37.8)]])
            ],
            [PlayerType2026.PartyPlayer] =
            [
                new(new(12, 5.2), [new(12, 14), new(12, 22)],
                    [[new(9.2, 12.8), new(1.8, 4)], [new(14.8, 12.8), new(22.2, 4)]],
                    [[new(10.4, 24), new(6.2, 37.8)], [new(13.6, 24), new(17.8, 37.8)]])
            ],
            [PlayerType2026.PumpMashter] =
            [
                new(new(12, 6.6), [new(12, 15.6), new(12, 22.4)],
                    [[new(8.8, 14.4), new(2.4, 14.4), new(2.4, 7)], [new(15.2, 14.4), new(21.6, 14.4), new(21.6, 7)]],
                    [[new(10, 24.6), new(6.4, 30.6), new(6.4, 37.4)], [new(14, 24.6), new(21, 25.6), new(20.4, 33)]])
                    { Boots = [[new(3.2, 38), new(7.4, 38)], [new(18.4, 33.6), new(23, 33.6)]], TrunkWidth = 8.6 }
            ],
            [PlayerType2026.WildCard] =
            [
                new(new(8.4, 5.6), [new(9, 14.2), new(10.8, 21.6)],
                    [[new(6.4, 13.4), new(2, 19.4)], [new(11.6, 13.2), new(17, 17.4)]],
                    [[new(10, 24), new(9.2, 37.8)], [new(12.4, 22.8), new(22, 12)]]),
                        new(new(12, 34.6), [new(12, 26), new(12, 18)],
                    [[new(9.4, 27), new(4.4, 38)], [new(14.6, 27), new(19.6, 38)]],
                    [[new(10.6, 16), new(4.4, 9), new(7.6, 2)], [new(13.4, 16), new(19, 10), new(22, 2.4)]]),
                        new(new(12, 5), [new(12, 14), new(12, 22)],
                    [[new(9.4, 12.8), new(3.4, 12.8), new(3.4, 21)], [new(14.6, 12.8), new(20.6, 12.8), new(20.6, 4.4)]],
                    [[new(10, 24), new(5.6, 30.4), new(7.8, 37.8)], [new(14, 24), new(18.4, 30.4), new(16.2, 37.8)]]),
                        new(new(5.6, 29.4), [new(11, 23), new(17.4, 18.6)],
                    [[new(10.6, 26.4), new(9.4, 37.6)], [new(9, 20.6), new(2.4, 14.6)]],
                    [[new(18.6, 16.4), new(14.6, 3)], [new(19.8, 18.8), new(22.6, 31)]]),
                        new(new(12, 7), [new(12, 15.6), new(12, 21)],
                    [[new(9.2, 14.4), new(1.8, 9.6)], [new(14.8, 14.4), new(22.2, 9.6)]],
                    [[new(10.6, 23), new(2.6, 30)], [new(13.4, 23), new(21.4, 30)]])
            ],
            [PlayerType2026.Collector] =
            [
                new(new(12, 12), [new(12, 20.6), new(12, 26)],
                    [[new(9.2, 19.4), new(4, 14.6), new(5.4, 7)], [new(14.8, 19.4), new(20, 14.6), new(18.6, 7)]],
                    [[new(10, 28), new(10, 37.8)], [new(14, 28), new(14, 37.8)]])
                    { Holds = "M6.6.6H17.4V2.6C17.4 5.4 15.4 7 13.2 7H10.8C8.6 7 6.6 5.4 6.6 2.6Z" }
            ],
            [PlayerType2026.Trendsetter] =
            [
                new(new(11.4, 5.4), [new(11.4, 14), new(12.4, 22)],
                    [[new(14.4, 12.6), new(22.2, 2.4)], [new(8.6, 12.8), new(3.8, 17.6), new(8.8, 21.8)]],
                    [[new(11, 24), new(8.4, 37.8)], [new(14, 24), new(21.4, 37.2)]])
            ],
            [PlayerType2026.Hipster] =
            [
                new(new(12, 5), [new(12, 14), new(12, 22)],
                    [[new(8.8, 12.8), new(4.6, 18.2), new(15, 18.2)], [new(15.2, 12.8), new(19.4, 18.2), new(9, 18.2)]],
                    [[new(10.6, 24), new(15.2, 37.8)], [new(13.4, 24), new(8.8, 37.8)]])
            ],
            [PlayerType2026.Specialist] =
            [
                new(new(12, 5), [new(12, 14), new(12, 22)],
                    [[new(9.4, 12.6), new(1.8, 12.6)], [new(14.6, 12.6), new(22.2, 12.6)]],
                    [[new(11, 24), new(11.4, 37.8)], [new(13.6, 24), new(19.4, 27.8), new(14.8, 32.6)]])
            ],
            [PlayerType2026.Perfectionist] =
            [
                new(new(12, 7.4), [new(12, 16), new(12, 23)],
                    [[new(9.4, 14.8), new(3.4, 8.4), new(9.8, 1.8)], [new(14.6, 14.8), new(20.6, 8.4), new(14.2, 1.8)]],
                    [[new(10.6, 25), new(11.8, 38)], [new(13.4, 25), new(12.2, 38)]])
            ],
            [PlayerType2026.Grinder] =
            [
                new(new(17.2, 9), [new(13.6, 16.4), new(9.2, 23.4)],
                    [[new(15, 15.4), new(23, 14.6)], [new(13, 18.4), new(22.4, 19.6)]],
                    [[new(8, 25), new(1.8, 37.6)], [new(9.8, 25), new(15.4, 29.6), new(12.6, 37.8)]])
            ],
            [PlayerType2026.CoolHead] =
            [
                new(new(12, 14.6), [new(12, 23), new(12, 31)],
                    [[new(9, 22), new(4.2, 28), new(6.6, 33)], [new(15, 22), new(19.8, 28), new(17.4, 33)]],
                    [[new(10.6, 33.4), new(3, 35.2), new(12, 37.6), new(21, 35.2), new(13.4, 33.4)]])
            ],
            [PlayerType2026.QuickStop] =
            [
                new(new(12.8, 5), [new(12.6, 14), new(12, 22)],
                    [[new(15, 12.6), new(20.6, 10), new(20.6, 2.8)], [new(9.8, 12.8), new(6, 18.6), new(2.6, 22)]],
                    [[new(11.2, 24), new(8.6, 31), new(3, 37.4)], [new(13, 24), new(16.8, 30.8), new(18.4, 37.8)]])
            ],
            [PlayerType2026.Explorer] =
            [
                new(new(10.6, 5.4), [new(10.6, 14.2), new(10.6, 22)],
                    [[new(13.4, 12.8), new(19.8, 10.6), new(16, 3.6)], [new(7.8, 13), new(3, 17.8), new(7.4, 22)]],
                    [[new(9, 24), new(8.6, 37.8)], [new(12.6, 24), new(19.4, 25.4), new(19, 32.6)]])
                    { Holds = "M13.4 39.8 15.2 35h7.4L24 39.8z" }
            ],
            [PlayerType2026.PassPusher] =
            [
                new(new(13, 5.6), [new(12.8, 14), new(11.8, 20.6)],
                    [[new(15.4, 12.4), new(22.4, 5.4)], [new(10.2, 12.8), new(2.6, 8.6)]],
                    [[new(12.6, 23), new(22, 24.6)], [new(10.6, 23), new(5.6, 28.4), new(1.8, 35)]])
            ],
            [PlayerType2026.Marathoner] =
            [
                new(new(15.2, 5), [new(13.6, 13.8), new(11.4, 21.6)],
                    [[new(12, 12.8), new(5.4, 14.6), new(3.8, 9)], [new(15.6, 13.8), new(18.2, 19.4), new(23, 17)]],
                    [[new(12, 23.6), new(18.6, 26.6), new(17.2, 34.6)], [new(10.6, 23.6), new(8, 31.4), new(1, 31.8)]])
            ],
            [PlayerType2026.Loyalist] =
            [
                new(new(9.6, 13), [new(9.6, 21.8), new(9.8, 28.4)],
                    [[new(12.4, 20.4), new(20, 15.4)]],
                    [[new(11, 30.4), new(18.4, 30.4), new(18.4, 37.8)], [new(8.8, 30.4), new(8.4, 37), new(1.8, 37.4)]])
                    { Holds = "M20.6 8.2 23.8 11.4 20.6 14.6 17.4 11.4z" }
            ]
        };

    public static Pose Of(PlayerType2026? type)
    {
        return type is { } own ? UpClose[own] : AtEase;
    }

    public static Pose OfOneAmongMany(PlayerType2026 type, int which)
    {
        return FromAfar[type][which % FromAfar[type].Count];
    }
}
