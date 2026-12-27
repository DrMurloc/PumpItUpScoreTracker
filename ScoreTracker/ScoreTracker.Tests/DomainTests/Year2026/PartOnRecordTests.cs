using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.Recaps.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestData;
using Xunit;
using static ScoreTracker.Tests.TestHelpers.AMadeUpYear;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class PartOnRecordTests
{
    private static readonly RecapMaker Maker = new(NullLogger<RecapMaker>.Instance);

    private static EverybodyBuilder TwelvePeopleWhoDoALittleOfEverything()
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
            .WithHardmodeCharts(doubles).WithAWeeklyChart(new DateOnly(2026, 9, 21), singles[0]).WithBrackets(singles[1], .8m);
    }

    private static IReadOnlyDictionary<Guid, JsonArray> RecapsComparedWith(EverybodyBuilder people, Func<TheirPart, TheirPart> kept)
    {
        var there = people.WhatThereWas();
        var charts = new ChartsOfTheYear(there);
        var everybody = new Everybody(there, charts, people.Players.ToDictionary(player => player.Id, player => kept(Maker.PartOf(player, charts)!)),
            new Dictionary<Guid, Guid>(), InDecember) { Recaps = new Dictionary<Guid, RecapSummary>() };
        return Maker.RecapsOf(people.Players, everybody).Recaps
            .ToDictionary(recap => recap.Key, recap => new JsonArray(JsonNode.Parse(RecapJson.Write(recap.Value.Summary)),
                JsonNode.Parse(RecapJson.Write(recap.Value.Deck))));
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    [Trait("Verifies", "DECK-028")]
    public void WhoeverIsComparedWithPartsReadBackGetsTheVerySameRecap()
    {
        var people = TwelvePeopleWhoDoALittleOfEverything();

        var recaps = RecapsComparedWith(people, part => part);
        var readBack = RecapsComparedWith(people, part => PartOnRecord.ReadWhereItStillCan(PartOnRecord.Write(part))!);

        Assert.Equal((12, 12), (recaps.Count, readBack.Count));
        Assert.All(recaps, recap => Assert.True(JsonNode.DeepEquals(recap.Value, readBack[recap.Key])));
    }

    [Fact]
    [Trait("Verifies", "DECK-028")]
    public void APartThatLacksWhatIsKeptOfAPlayerNowIsNone()
    {
        static byte[] Packed(string json)
        {
            using var written = new MemoryStream();
            using (var packed = new BrotliStream(written, CompressionLevel.Fastest)) packed.Write(Encoding.UTF8.GetBytes(json));
            return written.ToArray();
        }

        Assert.NotNull(PartOnRecord.ReadWhereItStillCan(Packed("""{"bestPasses":{"Phoenix2":[]},"year":null}""")));
        Assert.Null(PartOnRecord.ReadWhereItStillCan(Packed("""{"bestPasses":{},"year":{"person":"c9ac7e64-1c5d-4e40-b2a9-9d1f2c3b4a55"}}""")));
        Assert.Null(PartOnRecord.ReadWhereItStillCan(Packed("""{"bestPasses":{"Phoenix9":[]},"year":null}""")));
        Assert.Null(PartOnRecord.ReadWhereItStillCan(Packed("""{"bestPasses":null,"year":null}""")));
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-028")]
    public void APartThatIsDamagedIsNoneAndStopsNobodyElsesFromBeingRead()
    {
        var written = PartOnRecord.Write(new TheirPart(new Dictionary<MixEnum, BestPass[]>
            { [MixEnum.Phoenix2] = [new BestPass(Guid.NewGuid(), 950_000), new BestPass(Guid.NewGuid(), 960_000)] }, null));

        Assert.NotNull(PartOnRecord.ReadWhereItStillCan(written));
        Assert.All(new[] { 0, 1, written.Length / 2, written.Length - 1 }, bytes => Assert.Null(PartOnRecord.ReadWhereItStillCan(written[..bytes])));
        Assert.Null(PartOnRecord.ReadWhereItStillCan([0xFF, 0xFF, 0xFF, 0xFF, 0xFF]));
    }

    [Fact]
    [Trait("Verifies", "DECK-028")]
    public void EverythingKeptOfAYearHasToBeThereWhenItsReadBack()
    {
        Assert.All(typeof(YearForOthers).GetProperties().Where(kept => kept.CanWrite),
            kept => Assert.True(kept.IsDefined(typeof(RequiredMemberAttribute), false), kept.Name));
    }
}
