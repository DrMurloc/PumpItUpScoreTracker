using System;
using System.Linq;
using ScoreTracker.Recaps.Domain.Year2026;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class ArtistsTests
{
    [Theory]
    [Trait("Verifies", "Y26BADGE-021")]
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
    [InlineData("YAHPP", "Yahpp")]
    [InlineData("SLAM & Nato", "MAX|Nato")]
    [InlineData("litmus* x Ester", "litmus*")]
    [InlineData("INFX feat. Miori Celesta", "HyuN|Miori Celesta")]
    [InlineData("Jehezukiel?KAZEMURA?Hideky", "Jehezukiel|KAZEMURA|Hideky")]
    [InlineData("Dasu feat. Kagamine Len", "Dasu")]
    [InlineData("Unknown", "")]
    public void TheSpellingsNoRuleCanKnowComeFromTheList(string credit, string artists)
    {
        Assert.Equal(artists.Split('|', StringSplitOptions.RemoveEmptyEntries),
            Artists.OfSongs.Credited(credit).Select(artist => artist.ToString()));
    }

    [Theory]
    [InlineData("SUNNY & BME", "SUNNY|BME")]
    [InlineData("ANDAMIRO & BPM", "BPM")]
    [InlineData("ANDAMIRO", "")]
    [InlineData("DAEGUOSU & OSING", "OSING")]
    [InlineData("SHIN(BPM?)", "SHIN")]
    public void TheCompanyIsNoStepArtist(string credit, string artists)
    {
        Assert.Equal(artists.Split('|', StringSplitOptions.RemoveEmptyEntries),
            Artists.OfSteps.Credited(credit).Select(artist => artist.ToString()));
    }
}
