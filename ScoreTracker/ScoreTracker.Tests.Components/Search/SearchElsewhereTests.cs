using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services.Search;
using Xunit;

namespace ScoreTracker.Tests.Components.Search;

public sealed class SearchElsewhereTests
{
    private static readonly JsonSerializerOptions Readable = new(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly MixInAList[] Mixes =
    [
        new(MixEnum.Phoenix2, 2026, 2, 9, 1, []), new(MixEnum.NxAbsolute, 2008, 1, 4, 1, []), new(MixEnum.Pro, null, 0, 0, 0, [])
    ];

    private static readonly SongToFind Adios = ASong("Adios", "Eun Ji Won", "adios-eun-ji-won", MixEnum.NxAbsolute);

    [Fact]
    [Trait("Verifies", "SEARCH-029")]
    public void ASongSaysItsPageAndItsMixAndNothingOfItsCharts()
    {
        var file = FileOf(new Elsewhere([Adios, ASong("Slam", "Novasonic", null, MixEnum.Phoenix2)], [], []));

        Assert.Equal("""{"name":"Adios","korean":"아디오스","artist":"Eun Ji Won","picture":"https://piu.test/adios.png","page":"adios-eun-ji-won","on":1,"isTwin":true}""", file["songs"]![0]!.ToJsonString(Readable));
        Assert.Equal("""{"name":"Slam","artist":"Novasonic","picture":"https://piu.test/slam.png","page":"slam"}""", file["songs"]![1]!.ToJsonString());
        Assert.Equal("""[{"name":"Phoenix 2","to":"/Mixes/phoenix-2","year":2026,"songs":2,"logo":"Phoenix2"},{"name":"NX Absolute","short":"NXA","to":"/Mixes/nx-absolute","year":2008,"songs":1}]""", file["mixes"]!.ToJsonString());
    }

    [Fact]
    [Trait("Verifies", "SEARCH-029")]
    public void SomebodysSongsAreFoundInWhicheverFileHoldsThemAndOnlyWhoMadeTwoHasAPage()
    {
        var onTheMix = ASong("Good Night", "Dreamcatcher", null, MixEnum.Phoenix2).Song;
        var file = FileOf(new Elsewhere([Adios],
            [
                new PersonToFind("MAX", "/Artists/max", 2, true, [onTheMix, Adios.Song]) { KnownAs = ["SLAM"], AlsoIn = ["SLAM & Nato"] },
                new PersonToFind("Nato", "/Songs/adios-eun-ji-won", 1, false, [Adios.Song])
            ], []));

        Assert.Equal("""[{"name":"MAX","page":"max","made":2,"isHere":true,"knownAs":["SLAM"],"alsoIn":["SLAM & Nato"],"songs":["good-night",0]},{"name":"Nato","made":1,"songs":[0]}]""", file["songArtists"]!.ToJsonString(Readable));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-026")]
    public void WhatTheMixsOwnFileLacksIsSaidOfTheSongsThatNeedIt()
    {
        var file = FileOf(new Elsewhere([], [], [])
        {
            OnTheMix =
            [
                ASong("STEP", "SID-Sound", "step-sid-sound", MixEnum.Phoenix2), ASong("Solfeggietto", "Unknown", null, MixEnum.Phoenix2) with { Artist = "Fiverwater" },
                ASong("Bust Back", "Unknown", null, MixEnum.Phoenix2) with { Artist = null }, ASong("Slam", "Novasonic", null, MixEnum.Phoenix2),
                ASong("PICK ME", "PRODUCE 101", "pick-me-produce-101-prime-2", MixEnum.Phoenix2), ASong("PICK ME", "PRODUCE 101", "pick-me-produce-101-prime-2-2", MixEnum.Phoenix2)
            ]
        });

        Assert.Equal("""{"step":{"page":"step-sid-sound","isTwin":true},"solfeggietto":{"artist":"Fiverwater"},"bust-back":{"artist":""},"pick-me":{"isTwin":true,"songs":2}}""", file["onTheMix"]!.ToJsonString());
    }

    private static JsonNode FileOf(Elsewhere found)
    {
        return JsonNode.Parse(Encoding.UTF8.GetString(SearchFile.Holding(SearchElsewhere.From(found, Mixes, new Dictionary<Name, Name> { ["Adios"] = "아디오스", ["Slam"] = "Slam" })).Content))!;
    }

    private static SongToFind ASong(string name, string artist, string? address, MixEnum lastOn)
    {
        var picture = string.Concat(name.Where(char.IsLetter)).ToLowerInvariant();
        return new SongToFind(new Song(name, SongType.Arcade, new Uri($"https://piu.test/{picture}.png"), TimeSpan.FromMinutes(2), artist, null) { Address = address }, lastOn, artist, address != null);
    }
}
