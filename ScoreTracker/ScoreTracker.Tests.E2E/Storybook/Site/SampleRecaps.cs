using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps;
using ScoreTracker.Web.Components.Recaps.Boards;
using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

internal static class SampleRecaps
{
    public const string AVeryLongName = "Somebody Who Typed A Very Long Name In Here";
    public const string Address = "/Player/00000001-0000-0000-0000-000000000000/Recap/2026";

    public static readonly RecapPerson You = Somebody(1, "NIGHTJAR");
    public static readonly RecapPerson Kestrel = Somebody(2, "KESTREL");
    public static readonly RecapPerson Wren = Somebody(3, "WREN");
    public static readonly IReadOnlyList<RecapPerson> Known = [Kestrel, Wren];
    public static readonly IReadOnlyList<RecapPerson> TheRest = [Somebody(4, "DUNLIN"), Somebody(5, "LINNET")];
    public static readonly IReadOnlyList<RecapPerson> Everybody = [You, .. Known, .. TheRest];

    private static readonly RecapShared Shared = new(40)
    {
        PlayersOnPhoenix2 = 30, PlayersOnRise = 4,
        PlayersOfEachType = new Dictionary<PlayerType2026, int> { [PlayerType2026.Regular] = 6, [PlayerType2026.Hipster] = 5 },
        PlayersOfEachKind = new Dictionary<KindOfYear2026, int> { [KindOfYear2026.TheRebuild] = 39, [KindOfYear2026.TheDebut] = 1 },
        BadgeHolders = new Dictionary<Badge2026, int> { [Badge2026.PumpMashter] = 12, [Badge2026.LeftItOnRead] = 9 },
        AchievementHolders = new Dictionary<Achievement2026, int> { [Achievement2026.TacoCat] = 8, [Achievement2026.ACoolMillion] = 7 }
    };

    private static readonly RecapDeck Deck = new([])
    {
        Numbers = new NumbersSlide([new MixInNumbers(MixEnum.Phoenix2, 442, 452_671, 817)], false)
        {
            Judged = new JudgedPlays(430, 473_212, 16_510, 8_316, 3_437, 5_921), Passes = 435, Songs = 250, Charts = 377,
            Grades = new Dictionary<PhoenixLetterGrade, int> { [PhoenixLetterGrade.SSS] = 65, [PhoenixLetterGrade.AA] = 370 },
            Plates = new Dictionary<PhoenixPlate, int> { [PhoenixPlate.PerfectGame] = 9, [PhoenixPlate.RoughGame] = 426 }
        },
        TheWholeSet = new WholeSetSlide(), KnownFrom = new Dictionary<Guid, IReadOnlyList<Guid>> { [Guid.Empty] = [Kestrel.Id] }
    };

    public static OpenedRecap Of(string what, bool isWaiting, string? behind)
    {
        var people = Everybody.ToDictionary(person => person.Id);
        if (what == Recaps.LongName) people[You.Id] = You with { Name = AVeryLongName };
        return new OpenedRecap(RecapEditions.Year2026, new SeenRecap(You.Id, false, people, isWaiting ? null : Deck)
        {
            InItsPlace = isWaiting ? new InPlaceOfARecap.OnItsWay() : null, IsPrivate = what == Recaps.Private, Shared = Shared,
            Summaries = new Dictionary<Guid, RecapSummary> { [You.Id] = new(false) { Year = KindOfYear2026.TheRebuild, Badges = [Badge2026.PumpMashter] }, [Kestrel.Id] = new(false) { Badges = [Badge2026.PumpMashter] } }
        }, []) { Behind = behind };
    }

    public static IReadOnlyList<KindOfGroup> Boards(OpenedRecap recap) =>
    [
        new("flags", "flags", "Flags", null, RankedAmong.Flags, [Board("K-Pop"), Board("Songs")]),
        new("crew", "teams", "Communities", null, RankedAmong.Communities, [Board("Days"), Board("Steps")])
    ];

    private static BoardOfGroups Board(string name) => new(name, null, [new RowOnABoard(1, "Korea", new AroundANumber([], "90", "", []), 1)]);

    private static RecapPerson Somebody(int number, string name) => new(new Guid(number, 0, 0, new byte[8]), name, null);
}
