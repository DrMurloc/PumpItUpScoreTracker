using System;
using System.Linq;
using ScoreTracker.Domain.Services;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ArtistsTests
{
    [Theory]
    [Trait("Verifies", "Y26BADGE-021")]
    [Trait("Verifies", "PQL-026")]
    [InlineData("BanYa", "BanYa")]
    [InlineData("BanYa Production", "BanYa Production")]
    [InlineData("HyuN & MIIM", "HyuN|MIIM")]
    [InlineData("t+pazolite + Ginkiha + Hommarju", "t+pazolite|Ginkiha|Hommarju")]
    [InlineData("Palami feat.neur6sia", "Palami|neur6sia")]
    [InlineData("Yakikaze & Cashew (feat. KuTiNA)", "Yakikaze|Cashew|KuTiNA")]
    [InlineData("Doin remixed by SUNNY", "Doin|SUNNY")]
    [InlineData("Apo11o program＆NOMA ft.Hana Kagenui＆K", "Apo11o program|NOMA|Hana Kagenui|K")]
    [InlineData("IVE (아이브)", "IVE")]
    [InlineData("(G)I-DLE", "(G)I-DLE")]
    [InlineData("The Featherweights", "The Featherweights")]
    public void ACreditNamesItsArtists(string credit, string artists)
    {
        Assert.Equal(artists.Split('|'), Artists.OfSongs.Credited(credit).Select(artist => artist.ToString()));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-021")]
    [Trait("Verifies", "PQL-026")]
    [InlineData("YAHPP", "Yahpp")]
    [InlineData("SLAM & Nato", "MAX|Nato")]
    [InlineData("litmus* x Ester", "litmus*")]
    [InlineData("INFX feat. Miori Celesta", "HyuN|Miori Celesta")]
    [InlineData("Jehezukiel?KAZEMURA?Hideky", "Jehezukiel|KAZEMURA|Hideky")]
    [InlineData("Dasu feat. Kagamine Len", "Dasu")]
    [InlineData("Lunatic Sounds", "Cosmograph")]
    [InlineData("Seo Taiji & Boys", "Seo Taiji & Boys")]
    [InlineData("TaroNuke and Kimsynth", "TaroNuke|Kimsynth")]
    [InlineData("Energy presents", "Energy")]
    [InlineData("DM Ashura feat. MC Jay and Veronica", "DM Ashura|MC Jay|Veronica")]
    [InlineData("Archefluxx & Kesean Beat - Kimsynth", "Archefluxx|Kesean Beat|Kimsynth")]
    [InlineData("BanYa Production - Yahpp", "BanYa Production|Yahpp")]
    [InlineData("Unknown", "")]
    public void TheSpellingsNoRuleCanKnowComeFromTheList(string credit, string artists)
    {
        Assert.Equal(artists.Split('|', StringSplitOptions.RemoveEmptyEntries),
            Artists.OfSongs.Credited(credit).Select(artist => artist.ToString()));
    }

    [Theory]
    [Trait("Verifies", "PQL-026")]
    [InlineData("SUNNY & BME", "SUNNY|BME")]
    [InlineData("ANDAMIRO & BPM", "BPM")]
    [InlineData("ANDAMIRO", "")]
    [InlineData("DAEGUOSU & OSING", "OSING")]
    [InlineData("SHIN(BPM?)", "SHIN")]
    [InlineData("K//ETERNAL & KETERNAL", "K//ETERNAL")]
    [InlineData("K. PROCTOR EDITED BY ZELLLOOO", "K. PROCTOR|ZELLLOOO")]
    public void TheCompanyIsNoStepArtist(string credit, string artists)
    {
        Assert.Equal(artists.Split('|', StringSplitOptions.RemoveEmptyEntries),
            Artists.OfSteps.Credited(credit).Select(artist => artist.ToString()));
    }

    [Theory]
    [Trait("Verifies", "ARTIST-008")]
    [InlineData("SLAM & Nato", "[SLAM=MAX] & [Nato=Nato]")]
    [InlineData("BanYa", "[BanYa=BanYa]")]
    [InlineData("IVE (아이브)", "[IVE=IVE] (아이브)")]
    [InlineData("Yakikaze & Cashew (feat. KuTiNA)", "[Yakikaze=Yakikaze] & [Cashew=Cashew] (feat. [KuTiNA=KuTiNA])")]
    [InlineData("Apo11o program＆NOMA ft.Hana Kagenui＆K", "[Apo11o program=Apo11o program]＆[NOMA=NOMA] ft.[Hana Kagenui=Hana Kagenui]＆[K=K]")]
    [InlineData("TaroNuke and Kimsynth", "[TaroNuke=TaroNuke] and [Kimsynth=Kimsynth]")]
    [InlineData("litmus* as Ester", "[litmus* as Ester=litmus*]")]
    [InlineData("Dasu feat. Kagamine Len", "[Dasu=Dasu] feat. Kagamine Len")]
    [InlineData("V.A.", "V.A.")]
    public void ACreditReadsAsItsPrintedWithEachPersonInItsPlace(string credit, string pieces)
    {
        Assert.Equal(pieces, string.Concat(Artists.OfSongs.Pieces(credit).Select(piece => piece.Person is { } person ? $"[{piece.Words}={person}]" : piece.Words)));
    }
}
