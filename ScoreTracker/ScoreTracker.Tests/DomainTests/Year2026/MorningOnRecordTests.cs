using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.Recaps.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.Tests.TestHelpers.AMadeUpYear;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class MorningOnRecordTests
{
    private static readonly RecapMaker Maker = new(NullLogger<RecapMaker>.Instance);

    private readonly Everybody _everybody = AYearOfTwelvePeopleWhoDoALittleOfEverything();
    private readonly Morning _morning;

    public MorningOnRecordTests()
    {
        (_morning, _) = Maker.Make(_everybody, new Dictionary<Guid, RecapSummary>(), InDecember);
    }

    private static Everybody AYearOfTwelvePeopleWhoDoALittleOfEverything()
    {
        var singles = Charts(12, 21);
        var doubles = Charts(6, 22, ChartType.Double);
        var titles = Phoenix2TitleList.BuildList().Select(title => title.Name).ToArray();
        RecapPlayBuilder APlay(int i, int player)
        {
            var play = new RecapPlayBuilder().On(i % 3 == 0 ? doubles[i % 6] : singles[(i + player) % 12]).Judged(misses: 4 * player);
            return i % 7 == 0 ? play.Failed() : play.Scoring(900_000 + 1_000 * player + i);
        }

        var players = Enumerable.Range(0, 12).Select(player => new RecapPlayerBuilder()
            .From(player % 2 == 0 ? "Peru" : "Korea").AtLevel(20 + .1 * player).Holding(titles.Skip(player).Take(3))
            .Played(Enumerable.Range(0, 60).Select(i => APlay(i, player)).InSessionsOf(20))
            .Passed(singles, 900_000 + 5_000 * player).Passed(doubles, 990_000 - 5_000 * player)
            .Played(singles[..5].Select(chart => new RecapPlayBuilder().On(chart).At(AMondayEvening).Build()), MixEnum.Rise)
            .Passed(singles[..5], 950_000 + player, MixEnum.Rise)
            .OnWorldBoards(singles[player].Id).Placed(singles[player], 2 + player).InFirst(singles[player / 2], 2, AMondayEvening).Build()).ToArray();
        return new EverybodyBuilder().With(players).WithACommunityOf(players[..6]).WithTheMostPlayedFirst(singles)
            .WithHardmodeCharts(doubles).WithAWeeklyChart(new DateOnly(2026, 9, 21), singles[0]).WithBrackets(singles[1], .8m).Build();
    }

    private static string TextOf(Recap? recap)
    {
        return RecapJson.Write(recap!.Summary) + RecapJson.Write(recap.Deck);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    public void WhoeverIsComparedWithAMorningReadBackGetsTheVerySameRecap()
    {
        var written = MorningOnRecord.Write(_morning);
        var readBack = MorningOnRecord.Read(written)!;
        readBack.UseTheChartsThereAreNow(_everybody.Charts);

        Assert.Contains(_everybody.Players, player => Maker.MakeOne(player, null, _morning)!.Deck.InTheWorld is { InFirstToo.Count: 1 });
        Assert.Equal(written, MorningOnRecord.Write(readBack));
        Assert.All(_everybody.Players, player => Assert.Equal(TextOf(Maker.MakeOne(player, null, _morning)),
            TextOf(Maker.MakeOne(player, null, readBack))));
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-021")]
    public void AMorningThatWasCutOffOrDamagedIsNone()
    {
        var written = MorningOnRecord.Write(_morning);

        Assert.All(new[] { 0, 1, 31, 32, 33, written.Length / 2, written.Length - 1 },
            bytes => Assert.Null(MorningOnRecord.Read(written[..bytes])));
        Assert.All(new[] { 0, 40, written.Length - 1 }, place =>
        {
            var damaged = written.ToArray();
            damaged[place] ^= 1;
            Assert.Null(MorningOnRecord.Read(damaged));
        });
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-021")]
    public void AMorningOfOtherRulesOrAnotherShapeIsNone()
    {
        Assert.NotNull(MorningOnRecord.Read(MorningOnRecord.Write(_morning, MorningOnRecord.MadeOf)));
        Assert.StartsWith($"{RulesOf2026.Version}\n", MorningOnRecord.MadeOf);

        var shape = MorningOnRecord.MadeOf[MorningOnRecord.MadeOf.IndexOf('\n')..];
        Assert.Null(MorningOnRecord.Read(MorningOnRecord.Write(_morning, RulesOf2026.Version - 1 + shape)));
        Assert.Null(MorningOnRecord.Read(MorningOnRecord.Write(_morning, MorningOnRecord.MadeOf.Replace("Int32", "Int64"))));
    }

    private enum Mood { Fine = 1, Tired = 5 }

    private readonly record struct Step(Mood Mood, DateOnly? Day);

    private sealed record Walk(IReadOnlyDictionary<Guid, Step[]> Steps, Walk? Before);

    private sealed record Weighed(float Kilos);

    private sealed record Surprised(Action By);

    [Fact]
    public void AShapeNamesEveryFieldAndEveryChoiceHoweverDeepItLies()
    {
        var shape = new Forms().ShapeOf(typeof(Walk));

        Assert.All(new[] { "<Steps>", "<Before>", "<Mood>", "<Day>", "Fine 1, Tired 5", "DateOnly: day" },
            part => Assert.Contains(part, shape));
        Assert.DoesNotContain("<Steps>", new Forms(typeof(IReadOnlyDictionary<Guid, Step[]>)).ShapeOf(typeof(Walk)));
        Assert.All(new[] { typeof(Weighed), typeof(Surprised) },
            type => Assert.Throws<NotSupportedException>(() => new Forms().ShapeOf(type)));
    }
}
