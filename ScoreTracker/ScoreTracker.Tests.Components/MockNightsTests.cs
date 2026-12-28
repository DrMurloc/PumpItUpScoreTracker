using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

[Trait("Verifies", "BUILTON-001")]
[Trait("Verifies", "BUILTON-002")]
[Trait("Verifies", "BUILTON-018")]
[Trait("Verifies", "BUILTON-020")]
public sealed class MockNightsTests : BuiltOnTestBase
{
    private const ChartType S = ChartType.Single;
    private const ChartType D = ChartType.Double;

    private static IEnumerable<string> RungsUpTo(PumbilityPool pool, int rating) => PumbilityLadders.For(MixEnum.Phoenix2, pool).Where(rung => rung.CompletionRequired <= rating).Select(rung => rung.Name.ToString());

    private Play PastPhoenix(Play play, int score, int by)
    {
        PhoenixBests[play.Chart] = score - by;
        return play.Scoring(score);
    }

    private Play[] Again(int many = 1) => Enumerable.Repeat(new Play(Nights.Chart(S, 10).Id, ScoreEventClassification.Played), many).ToArray();

    private void WeeklyBefore(DateTimeOffset lastWeek, int weeks, int charts, int firsts)
    {
        var start = lastWeek.AddDays(-7 * (weeks - 1));
        var entered = Enumerable.Range(0, charts).Select(at => (Chart: Chart(S, 10, $"Weekly {at}"), On: start.AddDays(at % weeks * 7))).ToArray();
        Nights.Night(start, entered.Select(entry => new Play(entry.Chart.Id, ScoreEventClassification.Played).On(start, entry.On)).ToArray());
        foreach (var (entry, at) in entered.Select((entry, at) => (entry, at))) Nights.Placed(entry.Chart, entry.On.AddHours(1), at < firsts ? 1 : 2);
    }

    private void Weekly(DateTimeOffset noted, params (Chart Chart, int Place, int Score)[] places)
    {
        foreach (var (chart, place, score) in places) Nights.Placed(chart, noted, place, score: score);
    }

    private void Hardmode(Guid night, double from, double to) => Nights.Moved(night, MilestoneKind.HardmodePumbilityGain, from, to, "68|400");

    private void Level(Guid night, MilestoneKind type, double from, double to) => Nights.Moved(night, type, from, to);

    [Fact]
    public void Rest_FortyPassesAndATitleThatWasLongInComing()
    {
        var (digitalis, flower, eagle) = (Chart(D, 24, "Digitalis"), Chart(D, 24, "OVERNIGHT FLOWER"), Chart(D, 24, "Eagle Strike"));
        var (poseidon, cannon) = (Chart(D, 21, "Poseidon - SHORT CUT -"), Chart(D, 22, "Cannon X.1"));
        var weekly = new[] { Chart(D, 22, "Burn Out"), Chart(D, 20, "Murdoch vs Otada - SHORT CUT -"), Chart(D, 19, "INFINITY"), Chart(D, 21, "Hi Bi") };
        WeeklyBefore(At(11, 16, 12), 12, 63, 44);
        Nights.Night(At(9, 6), Nights.New(D, 23, 25));
        Nights.Night(At(9, 28), New(poseidon));
        var reached = Nights.Night(At(10, 2), New(digitalis));
        Completed(reached, "[D] ADVANCED LV.9");
        Doubles(reached, 17_380, 17_400);
        Singles(reached, 17_200, 17_300);
        for (var night = 1; night <= 18; night++) Doubles(Nights.Night(At(10, 3 + night), Again()), 17_400 + 15 * (night - 1), 17_400 + 15 * night);
        Singles(Nights.Night(At(11, 16), New(flower)), 17_300, 17_450.43);
        var tonight = Nights.Night(At(11, 25), [.. Nights.New(D, 23, 4), New(eagle), PastPhoenix(New(cannon), 956_824, 25_577), PastPhoenix(Nights.New(D, 21)[0], 961_000, 23_765), PastPhoenix(Nights.New(D, 19)[0], 987_000, 11_002),
            .. Nights.New(S, 18, 20), .. Nights.New(D, 15, 12), Better(poseidon).Scoring(961_200, 958_300), .. weekly.Select(chart => new Play(chart.Id, ScoreEventClassification.Played))]);
        Weekly(At(11, 25, 23), (cannon, 1, 956_824), (weekly[0], 1, 960_000), (weekly[1], 1, 960_000), (weekly[2], 1, 960_000), (weekly[3], 2, 960_000));
        Hardmode(tonight, 10_220.43, 10_559.79);
        Debut(eagle, 3);
        Completed(tonight, "[D] ADVANCED LV.10");
        Doubles(tonight, 17_685.66, 17_707.31);
        Singles(tonight, 17_450.43, 17_462.51);
        Folders(tonight, "D23|20|AAA|0|", "S18|20|SS||S+", "D15|20|SS+||SS", "D21|40|AAA+||AAA");
        Nights.Fill(D, 24, 134);
        Nights.Fill(D, 23, 131);

        Assert.Equal([
            "LARGE [D] ADVANCED LV.10 Completed | 20 sessions added to it since 2 Oct. Next, EXPERT LV.1: 2%, 293 to go | 54 days after LV.9",
            "1st on 4 of 5 Weekly Charts | 68 so far, 1st on 48 | 13 weeks in a row",
            "[P.B] SILVER Hardmode | 10,560 rating, +339. 1,940 to go | 22% from 9%",
            "The 3rd Double 24 | The first was Digitalis, on 2 Oct | 3 of 134 passed",
            "D23 is 20% passed | 4 more on top of 25. The first was on 6 Sep | 29 of 131 passed",
            "3 scores past the Phoenix best | Furthest on Cannon X.1 D22",
            "[S] EXPERT LV.1 | Singles PUMBILITY is 17,463, +12. 37 to go | 85% from 80%",
            "3 folders at a better grade | The grade each one holds across its passed part",
            "1 better score | Poseidon - SHORT CUT - D21, first passed on 28 Sep"
        ], Cards());
        Assert.Equal("The most of any session so far. [D] ADVANCED LV.10 is complete, 54 days after LV.9.", Sentence());
    }

    [Fact]
    public void Weekly_NoTitleSoEightWeeklyChartsLead()
    {
        var (digitalis, flower, prima, witch) = (Chart(D, 24, "Digitalis"), Chart(D, 24, "OVERNIGHT FLOWER"), Chart(D, 22, "PRiMA MATERiA - SHORT CUT -"), Chart(S, 21, "Love Witch"));
        var known = Nights.New(D, 20, 8);
        var tried = new[] { Chart(S, 15, "A"), Chart(S, 14, "B") };
        var weekly = Enumerable.Range(0, 8).Select(at => Chart(D, 23 - at, $"Weekly of tonight {at}")).ToArray();
        WeeklyBefore(At(11, 9, 12), 11, 55, 37);
        Nights.Night(At(9, 3), [.. Nights.New(D, 15, 17), .. Nights.New(S, 21, 20)]);
        Nights.Night(At(9, 6), [.. known, .. Nights.New(S, 17, 20)]);
        Nights.Night(At(9, 26), [Fail(prima), .. Nights.New(S, 16, 20)]);
        var october = Nights.Night(At(10, 2), Fail(prima), Fail(prima), New(digitalis));
        Completed(october, "[D] ADVANCED LV.9", "[S] ADVANCED LV.10");
        Nights.Night(At(10, 14), Fail(flower), Fail(flower));
        Nights.Night(At(10, 27), Fail(witch));
        Nights.Night(At(11, 11), Fail(prima), Fail(tried[0]), Fail(tried[1]));
        var tonight = Nights.Night(At(11, 16), [New(flower), New(prima), New(witch), .. tried.Select(New), .. Nights.New(D, 15),
            .. Nights.New(D, 17, 10).Select((play, at) => PastPhoenix(play.PassedElsewhere(), 970_000, 1_000 + at)), .. Nights.New(D, 18, 2).Select(play => play.PassedElsewhere()), .. known.Select(play => play with { What = ScoreEventClassification.Upscore }).Select(play => play.Scoring(961_000, 960_000)), .. weekly.Select(chart => new Play(chart.Id, ScoreEventClassification.Played))]);
        Weekly(At(11, 16, 23), weekly.Select((chart, at) => (chart, at < 7 ? 1 : 2, 960_000)).ToArray());
        Hardmode(tonight, 7_947.9, 8_599.05);
        Debut(flower, 2);
        Completed(tonight, "FEFEMZ FOLLOWER");
        Nights.TitleHolders["FEFEMZ FOLLOWER"] = 63;
        Doubles(tonight, 17_654.6, 17_665.9);
        Singles(tonight, 17_434.8, 17_450.4);
        Folders(tonight, "D15|20|SS|0|", "D17|20|SS||S+", "D20|40|AAA+||AAA", "D18|20|S||AAA");
        Nights.Fill(D, 24, 134);
        Nights.Fill(D, 15, 88);

        Assert.Equal([
            "LARGE 1st on 7 of 8 Weekly Charts | 63 so far, 1st on 44 | 12 weeks in a row",
            "[P.B] BRONZE Hardmode | 8,599 rating, +651. 1,401 to go | 86% from 79%",
            "The 2nd Double 24 | The first was Digitalis, on 2 Oct | 2 of 134 passed",
            "D15 is 20% passed | 1 more on top of 17. The first was on 3 Sep | 18 of 88 passed",
            "PRiMA MATERiA - SHORT CUT - | D22, passed on the 5th try | 51 days after the first try",
            "FEFEMZ FOLLOWER Completed | Held by 63 players here",
            "OVERNIGHT FLOWER | D24, passed on the 3rd try | 33 days after the first try",
            "Love Witch | S21, passed on the 2nd try | 20 days after the first try",
            "10 scores past the Phoenix best | 12 of the new passes were passed on another mix before",
            "2 more passed after a fail | Each was first tried in an earlier session",
            "8 better scores | On charts passed as long ago as 6 Sep",
            "[D] ADVANCED LV.10 | Doubles PUMBILITY is 17,666, +11. 34 to go | 89% from 85%",
            "[S] EXPERT LV.1 | Singles PUMBILITY is 17,450, +15. 50 to go | 80% from 74%",
            "3 folders at a better grade | The grade each one holds across its passed part"
        ], Cards());
        Assert.Equal("1st on 7 Weekly Charts. The 2nd Double 24 on Phoenix 2, OVERNIGHT FLOWER.", Sentence());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-004")]
    public void One_OnePlayAndABetterScore()
    {
        var houseplan = Chart(S, 17, "Houseplan");
        Nights.Night(At(9, 28), New(houseplan).Scoring(956_785));
        Nights.Night(At(10, 18), Better(houseplan).Scoring(963_824, 956_785));

        Assert.Equal(["LARGE Houseplan | S17, first passed with 956,785. 6,176 to S | +7,039 now 963,824"], Cards());
        Assert.Equal("Houseplan S17 is up 7,039.", Sentence());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-004")]
    public void Solo_AFolderBegunAndAChartWithAPast()
    {
        var stars = Chart(S, 17, "Falling Stars");
        Nights.Night(At(10, 30), New(stars).Scoring(957_622));
        Nights.Night(At(11, 3), Better(stars).Scoring(963_610, 957_622));
        Nights.Night(At(11, 28), [New(Chart(S, 4, "SUPER☆HARAGURO☆POP")), Better(stars).Scoring(964_100, 963_610), .. Nights.New(S, 4, 2), .. Nights.New(S, 3)]);
        Nights.Fill(S, 4, 163);

        Assert.Equal([
            "LARGE Falling Stars | S17, first passed with 957,622, better 2 times since. 5,900 to S | +490 now 964,100",
            "The first 3 Single 4s | SUPER☆HARAGURO☆POP and 2 more | 3 of 163 passed"
        ], Cards());
        Assert.Equal("Falling Stars S17 is up 490.", Sentence());
    }

    [Fact]
    public void Lone_ATitleInTheMakingAndGradesThatRoseTogether()
    {
        var before = Nights.Night(At(11, 9), [.. Nights.New(D, 20, 35), .. Nights.New(D, 19, 30), .. Nights.New(D, 21, 9)]);
        Completed(before, "[D] ADVANCED LV.5");
        Doubles(before, 16_100, 16_300);
        Doubles(Nights.Night(At(11, 22, 1), Again()), 16_300, 16_454.13);
        var tonight = Nights.Night(At(11, 22), Nights.New(D, 21, 3));
        Doubles(tonight, 16_454.13, 16_463.26);
        Folders(tonight, "D20|20|AA||A+", "D19|20|AA+||AA");

        Assert.Equal([
            "LARGE [D] ADVANCED LV.6 | Doubles PUMBILITY is 16,463, +9.1. 37 to go | 88% from 85%",
            "2 folders at a better grade | The grade each one holds across 20% of it"
        ], Cards());
        Assert.Equal("[D] ADVANCED LV.6 is 37 away. D20 is held at AA.", Sentence());
    }

    [Fact]
    public void Few_FivePlaysAndSevenCards()
    {
        var (see, you, janus) = (Chart(D, 13, "See"), Chart(D, 15, "YOU AND I"), Chart(D, 14, "JANUS"));
        Nights.Night(At(10, 7), [.. Nights.New(D, 13, 18), .. Nights.New(D, 15, 38)]);
        Nights.Night(At(10, 24), [New(janus), .. Nights.New(D, 11, 5)]);
        Nights.Night(At(10, 29), [Fail(see), .. Nights.New(D, 12, 5)]);
        Completed(Nights.Night(At(11, 7), Again()), "[D] ADVANCED LV.1");
        Nights.Night(At(11, 8), Fail(you));
        var tonight = Nights.Night(At(11, 11), [New(see), PastPhoenix(New(you), 970_000, 18_088), .. Nights.New(D, 12, 2), Better(janus).Scoring(975_000, 970_000)]);
        Folders(tonight, "D13|20|AAA|0|", "D15|40|AAA||AA+");
        Doubles(tonight, 15_244.65, 15_254.4);
        Nights.Fill(D, 13, 91);
        Nights.Fill(D, 15, 88);

        Assert.Equal([
            "LARGE D13 is 20% passed | 1 more on top of 18. The first was on 7 Oct | 19 of 91 passed",
            "See | D13, passed on the 2nd try | 13 days after the first try",
            "YOU AND I | D15, passed on the 2nd try | 3 days after the first try",
            "1 score past the Phoenix best | YOU AND I D15, by 18,088",
            "[D] ADVANCED LV.2 | Doubles PUMBILITY is 15,254, +9.7. 46 to go | 85% from 82%",
            "D15 held at AAA | AAA or better across 40% of the folder | 39 of 88 passed",
            "1 better score | JANUS D14, first passed on 24 Oct"
        ], Cards());
        Assert.Equal("D13 is 20% passed. See D13 passed 13 days after the first try.", Sentence());
    }

    [Fact]
    public void Most_ThreeFoldersInOneNightAndNoneOfThemAlone()
    {
        var (dignity, middle, gloria, burning, again) = (Chart(D, 25, "Dignity"), Chart(D, 25, "Another"), Chart(D, 25, "GLORIA"), Chart(D, 22, "Burning SuperNova feat. neur6sia"), Chart(D, 21, "Reincarnate in “A”"));
        var known = Nights.New(S, 19, 3);
        Nights.Night(At(7, 30), [.. Nights.New(S, 20, 26), .. Nights.New(D, 16, 30)]);
        Nights.Night(At(7, 31), Nights.New(D, 17, 73));
        Nights.Night(At(8, 3), [.. known, .. Nights.New(S, 23, 14), .. Nights.New(D, 16, 30)]);
        Nights.Night(At(10, 15), Fail(burning));
        Nights.Night(At(10, 28), Fail(again), Fail(again));
        var ten = Nights.Night(At(10, 30), Again());
        Completed(ten, "[D] ADVANCED LV.10", "[S] EXPERT LV.5");
        Doubles(ten, 17_690, 17_700);
        for (var night = 1; night <= 5; night++) Doubles(Nights.Night(At(11, 9 + night), night switch { 1 => [New(dignity)], 2 => [New(middle)], _ => Again() }), 17_700 + 50 * (night - 1), 17_700 + 50 * night);
        var tonight = Nights.Night(At(11, 28), [New(gloria), New(burning), New(again), .. Nights.New(D, 17), .. Nights.New(S, 20, 3), .. Nights.New(S, 23), .. Nights.New(D, 18, 38), .. known.Select(play => (play with { What = ScoreEventClassification.Upscore }).Scoring(961_000, 960_000))]);
        Debut(gloria, 3);
        Completed(tonight, "[D] EXPERT LV.1", "[TWIST S] LV.3");
        Nights.TitleHolders["[TWIST S] LV.3"] = 76;
        Doubles(tonight, 17_950, 18_133.8);
        Hardmode(tonight, 17_020.4, 17_105.9);
        Singles(tonight, 18_325.6, 18_336.2);
        Folders(tonight, "D17|60|SSS|40|", "S20|20|SSS|0|", "S23|20|SSS|0|");
        Nights.Fill(D, 25, 72);
        Nights.Fill(D, 17, 120);
        Nights.Fill(S, 20, 144);
        Nights.Fill(S, 23, 69);

        Assert.Equal([
            "LARGE [D] EXPERT LV.1 Completed | 7 sessions added to it since 30 Oct. Next, EXPERT LV.2: 67%, 66 to go | 29 days after LV.10",
            "[P.B] RED BERYL Hardmode | 17,106 rating, +85. 894 to go | 11% from 2%",
            "The 3rd Double 25 | The first was Dignity, on 10 Nov | 3 of 72 passed",
            "D17 is 60% passed | 1 more on top of 73. The first was on 31 Jul | 74 of 120 passed",
            "S20 is 20% passed | 3 more on top of 26. The first was on 30 Jul | 29 of 144 passed",
            "S23 is 20% passed | 1 more on top of 14. The first was on 3 Aug | 15 of 69 passed",
            "[TWIST S] LV.3 Completed | Held by 76 players here",
            "Burning SuperNova feat. neur6sia | D22, passed on the 2nd try | 44 days after the first try",
            "Reincarnate in “A” | D21, passed on the 3rd try | 31 days after the first try",
            "3 better scores | On charts passed as long ago as 3 Aug",
            "[S] EXPERT LV.6 | Singles PUMBILITY is 18,336, +10. 164 to go | 18% from 13%"
        ], Cards());
        Assert.Equal("[D] EXPERT LV.1 is complete, 29 days after LV.10. The 3rd Double 25 on Phoenix 2, GLORIA.", Sentence());
    }

    [Fact]
    public void Huge_SevenHundredPassesInAFirstSession()
    {
        TheFirstOfTwoLargeImports();

        Assert.Equal([
            "LARGE Up to Double 24 | 4 D24 charts passed in this session | 41 folders begun",
            "[P.B] DIAMOND Completed | From BRONZE up. Next, RED BERYL: 91%, 90 to go | 5 rungs in one session",
            "[S] EXPERT LV.2 Completed | From INTERMEDIATE LV.1 up. Next, EXPERT LV.3: 98%, 3 to go | 22 rungs in one session",
            "[D] ADVANCED LV.7 Completed | From INTERMEDIATE LV.1 up. Next, ADVANCED LV.8: 90%, 29 to go | 17 rungs in one session",
            "16 more titles Completed | The rarest one is held by 16 players here"
        ], Cards());
        Assert.Equal("This is where it starts. The highest is Double 24.", Sentence());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-003")]
    public void Second_FourHundredPassesOnTopOfThose()
    {
        var (passedFirst, namedTries, otherTries) = TheFirstOfTwoLargeImports();
        var start = At(7, 22);
        var (deadEnd, second, third) = (Chart(S, 25, "Dead End"), Chart(S, 24, "Second"), Chart(S, 24, "Third"));
        var tonight = Nights.Night(start, [.. new[] { (S, 16, 26), (S, 18, 37), (S, 19, 22), (S, 12, 252) }.SelectMany(folder => Nights.New(folder.Item1, folder.Item2, folder.Item3)).Concat(FoldersThatMoveUp.SelectMany(folder => InEach(folder, 1))).Select(play => play.On(start, At(8, 30))),
            New(second).On(start, At(9, 19)), New(third).On(start, At(10, 7)), New(deadEnd).On(start, At(10, 7, 21)), .. passedFirst.Take(102).Select(play => (play with { What = ScoreEventClassification.Upscore }).Scoring(962_000, 960_000).On(start, At(10, 12, 20))),
            .. otherTries.Concat(namedTries).Select(chart => New(chart).On(start, At(10, 12, 21)))]);
        Debut(second, 2);
        Debut(third, 3);
        Completed(tonight, "[P.B] RED BERYL", "[S] EXPERT LV.3", "[S] EXPERT LV.4", "[D] ADVANCED LV.8", "[D] ADVANCED LV.9", "DULKI FOLLOWER", "NIMGO ENTHUSIAST", "[EXCEED] SINGLE BOSS BREAKER", "[GIMMICK] LV.6");
        (Nights.TitleHolders["DULKI FOLLOWER"], Nights.TitleHolders["NIMGO ENTHUSIAST"], Nights.TitleHolders["[EXCEED] SINGLE BOSS BREAKER"], Nights.TitleHolders["[GIMMICK] LV.6"]) = (23, 3, 114, 105);
        Pumbility(tonight, 17_910.27, 18_218);
        Singles(tonight, 17_896.7, 18_153.26);
        Doubles(tonight, 17_070.66, 17_449.75);
        Level(tonight, MilestoneKind.SinglesCompetitiveGain, 22.5483, 23.1285);
        Level(tonight, MilestoneKind.DoublesCompetitiveGain, 21.345, 22.4093);
        Folders(tonight, [.. FoldersThatMoveUp.Select(folder => $"{folder}|20|AA|0|"), "S16|40|AAA|20|", "S18|40|AAA|20|", "S19|40|AAA|20|", .. FoldersThatGetBetter.Select(folder => $"{folder}|{(folder[0] == 'D' ? 20 : 40)}|S||AA")]);
        Nights.Fill(S, 16, 197);
        Nights.Fill(S, 18, 199);
        Nights.Fill(S, 19, 171);
        Nights.Fill(S, 24, 27);

        Assert.Equal([
            "LARGE [P.B] RED BERYL Completed | 2 sessions added to it since 8 Sep. Next, ALEXANDRITE: 22%, 782 to go | 34 days after DIAMOND",
            "The first Single 25 New hardest | Dead End | 74 days after the first S24",
            "[S] EXPERT LV.4 Completed | From EXPERT LV.3 up. Next, EXPERT LV.5: 27%, 147 to go | 2 rungs in one session",
            "[D] ADVANCED LV.9 Completed | From ADVANCED LV.8 up. Next, ADVANCED LV.10: 17%, 250 to go | 2 rungs in one session",
            "S16 is 40% passed | 26 more on top of 65. The first was on 4 Aug | 91 of 197 passed",
            "S18 is 40% passed | 37 more on top of 70. The first was on 9 Aug | 107 of 199 passed",
            "S19 is 40% passed | 22 more on top of 61. The first was on 9 Aug | 83 of 171 passed",
            "4 more titles Completed | The rarest one is held by 3 players here",
            "10 more folders moved up | How much of each is passed now",
            "The 3rd Single 24 | The first was QUATTUORUX, on 25 Jul | 3 of 27 passed",
            "Doubles level Past 22 | Past 22 for the first time on Phoenix 2 | 22.41 +1.06",
            "Conflict | D21, passed on the 2nd try | 82 days after the first try",
            "VANISH | S20, passed on the 2nd try | 82 days after the first try",
            "Extravaganza | S22, passed on the 2nd try | 80 days after the first try",
            "Singles level Past 23 | Past 23 for the first time on Phoenix 2 | 23.13 +0.58",
            "102 better scores | On charts passed as long ago as 21 Jul",
            "64 more passed after a fail | Each was first tried in an earlier session",
            "5 folders at a better grade | The grade each one holds across its passed part"
        ], Cards());
        Assert.Equal("[P.B] RED BERYL is complete, 34 days after DIAMOND. The first Single 25 on Phoenix 2, Dead End.", Sentence());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-004")]
    public void Coop_ACoOpsOwnWayUp()
    {
        var (chimera, campanella) = (Chart(ChartType.CoOp, 2, "Chimera"), Chart(ChartType.CoOp, 2, "Campanella"));
        var others = Nights.New(ChartType.CoOp, 2, 2);
        Nights.Night(At(7, 30), [New(chimera).Scoring(978_323), New(campanella).Scoring(970_000), .. others]);
        var happiness = Chart(ChartType.CoOp, 4, "Feel My Happiness");
        WeeklyBefore(At(11, 2), 1, 7, 2);
        PhoenixBests[chimera.Id] = 987_644;
        PhoenixBests[campanella.Id] = 971_406;
        Nights.Night(At(11, 17), [Better(chimera).Scoring(988_121, 978_323), Better(campanella).Scoring(976_585, 970_000), .. others.Select(play => (play with { What = ScoreEventClassification.Upscore }).Scoring(961_627, 960_000)), .. Again(55), new Play(happiness.Id, ScoreEventClassification.Played)]);
        Weekly(At(11, 22), (happiness, 2, 960_000));

        Assert.Equal([
            "LARGE Chimera | Co-op ×2, first passed with 978,323. 1,879 to SSS | +9,798 now 988,121",
            "2nd on a Weekly Chart | 8 so far, 1st on 2",
            "2 scores past the Phoenix best | Furthest on Campanella Co-op ×2",
            "4 better scores | On charts passed as long ago as 30 Jul"
        ], Cards());
        Assert.Equal("2nd on the weekly Co-op ×4. Chimera Co-op ×2 is up 9,798.", Sentence());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-003")]
    public void Wall_ANightWithoutAPass()
    {
        var (canCan, cleaner) = (Chart(D, 25, "Can-can ~Orpheus in The Party Mix~ - SHORT CUT -"), Nights.New(D, 23, 3));
        var open = new[] { ("ERRORCODE: 0", 27, 8), ("Aragami", 26, 6), ("Neo Catharsis - SHORT CUT -", 25, 5), ("Shub Niggurath", 26, 5), ("Escape", 26, 5) }.Select(chart => (Chart: Chart(D, chart.Item2, chart.Item1), Tries: chart.Item3)).ToArray();
        Nights.Night(At(8, 6), Fail(open[0].Chart));
        Nights.Night(At(8, 7), [New(canCan).Scoring(948_945), .. cleaner]);
        Nights.Night(At(8, 13), open.Skip(1).Select(chart => Fail(chart.Chart)).ToArray());
        var before = Nights.Night(At(9, 28), open.SelectMany(chart => Enumerable.Repeat(Fail(chart.Chart), chart.Tries - 2)).ToArray());
        Completed(before, "[D] ADVANCED LV.9");
        Doubles(before, 17_390, 17_487.4);
        PhoenixBests[canCan.Id] = 948_945;
        var tonight = Nights.Night(At(9, 29), [Better(canCan).Scoring(951_504, 948_682), .. cleaner.Select(play => (play with { What = ScoreEventClassification.Upscore }).Scoring(962_000, 960_000)), .. open.Select(chart => Fail(chart.Chart))]);
        Completed(tonight, "SPHAM FOLLOWER");
        Nights.TitleHolders["SPHAM FOLLOWER"] = 40;
        Doubles(tonight, 17_487.4, 17_498.4);

        Assert.Equal([
            "LARGE [D] ADVANCED LV.10 | Doubles PUMBILITY is 17,498, +11. 202 to go | 33% from 29%",
            "SPHAM FOLLOWER Completed | Held by 40 players here",
            "1 score past the Phoenix best | Can-can ~Orpheus in The Party Mix~ - SHORT CUT - D25, by 2,559",
            "4 better scores | On charts passed as long ago as 7 Aug",
            "ERRORCODE: 0 | D27, still open | 8 tries since 6 Aug",
            "Aragami | D26, still open | 6 tries since 13 Aug",
            "3 more are still open | Each was tried again"
        ], Cards());
        Assert.Equal("SPHAM FOLLOWER is complete. Can-can ~Orpheus in The Party Mix~ - SHORT CUT - D25 is 2,559 past the Phoenix best.", Sentence());
    }

    [Fact]
    public void Begin_ABeginnersFirstTen()
    {
        var karyawisata = Chart(D, 7, "Karyawisata");
        var night = Nights.Night(At(11, 28), [PastPhoenix(New(karyawisata), 996_425, 42_514), PastPhoenix(Nights.New(D, 6)[0], 981_000, 27_938), PastPhoenix(Nights.New(D, 7)[0], 981_630, 12_818), .. Nights.New(D, 7, 4), .. Nights.New(S, 7), .. Nights.New(S, 6, 2)]);
        Completed(night, "BEGINNER");
        Nights.TitleHolders["BEGINNER"] = 717;
        Folders(night, "D7|40|S|0|");
        Nights.Fill(D, 7, 15);

        Assert.Equal([
            "LARGE Up to Double 7 | 6 D7 charts passed in this session | 4 folders begun",
            "D7 is 40% passed | All 6 in this session | 6 of 15 passed",
            "BEGINNER Completed | Held by 717 players here",
            "3 scores past the Phoenix best | Furthest on Karyawisata D7"
        ], Cards());
        Assert.Equal("This is where it starts. The highest is Double 7.", Sentence());
    }

    private static readonly string[] FoldersThatMoveUp = ["S5", "S14", "S22", "S23", "D15", "D16", "D17", "D18", "D19", "D20"];
    private static readonly string[] FoldersThatGetBetter = ["S15", "S17", "S20", "S21", "D14"];

    private Play[] InEach(string folder, int many) => Nights.New(folder[0] == 'S' ? S : D, int.Parse(folder[1..]), many);

    private (Play[] PassedFirst, Chart[] NamedTries, Chart[] OtherTries) TheFirstOfTwoLargeImports()
    {
        var (start, end) = (At(7, 21), At(9, 8, 22));
        var low = Enumerable.Range(1, 13).Except([5]).Select(level => (S, level)).Concat(Enumerable.Range(4, 9).Select(level => (D, level))).ToArray();
        var passedFirst = low.SelectMany((folder, at) => Nights.New(folder.Item1, folder.Item2, at == 0 ? 37 : 19)).ToArray();
        var ten = FoldersThatMoveUp.Concat(FoldersThatGetBetter).SelectMany(folder => InEach(folder, 10));
        Chart[] named = [Chart(D, 21, "Conflict"), Chart(S, 20, "VANISH"), Chart(S, 22, "Extravaganza")];
        var others = Enumerable.Range(0, 64).Select(at => Chart(S, 10, $"Tried {at}")).ToArray();
        var night = Nights.Night(start, [.. passedFirst.Select(play => play.On(start, start)), .. named.Take(2).Select(chart => Fail(chart).On(start, At(7, 22))), Fail(named[2]).On(start, At(7, 24)),
            New(Chart(S, 24, "QUATTUORUX")).On(start, At(7, 25)), .. Nights.New(S, 16, 65).Select(play => play.On(start, At(8, 4))), .. Nights.New(S, 18, 70).Concat(Nights.New(S, 19, 61)).Select(play => play.On(start, At(8, 9))),
            .. Nights.New(D, 24, 4).Concat(ten).Select(play => play.On(start, end)), .. others.Select(chart => Fail(chart).On(start, end.AddHours(3)))]);
        Pumbility(night, 0, 17_910.27);
        Singles(night, 0, 17_896.7);
        Doubles(night, 0, 17_070.66);
        Level(night, MilestoneKind.SinglesCompetitiveGain, 1, 22.5483);
        Level(night, MilestoneKind.DoublesCompetitiveGain, 1, 21.345);
        var titles = Enumerable.Range(1, 16).Select(which => $"[TWIST S] LV.{which}").ToArray();
        for (var at = 0; at < titles.Length; at++) Nights.TitleHolders[titles[at]] = 40 - at - 9;
        Completed(night, RungsUpTo(PumbilityPool.Total, 17_910).Concat(RungsUpTo(PumbilityPool.Singles, 17_896)).Concat(RungsUpTo(PumbilityPool.Doubles, 17_070)).Concat(titles));
        return (passedFirst, named, others);
    }
}
