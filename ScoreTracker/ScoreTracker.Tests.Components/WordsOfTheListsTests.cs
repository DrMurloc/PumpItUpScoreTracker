using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.Songs;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class WordsOfTheListsTests : RecapTestBase
{
    private const char StaysTogether = '\u2060';
    private const char FirstWideLetter = '\u1100';
    private const int MostInATileOf360 = 12;
    private const int MostBesideAFieldOf360 = 23;

    private IStringLocalizer<App> Texts => Services.GetRequiredService<IStringLocalizer<App>>();

    public static TheoryData<string> Languages => new("en-US", "es-ES", "es-MX", "fr-FR", "it-IT", "ja-JP", "ko-KR", "pt-BR", "en-ZW");

    private static int WidthOf(string words) => words.Sum(letter => letter >= FirstWideLetter ? 2 : 1);

    [Theory]
    [Trait("Verifies", "MIXKIT-011")]
    [MemberData(nameof(Languages))]
    public void TheSentenceOverAListOfPeopleLeavesAPhoneTheRoomToReadWhatIsTyped(string language)
    {
        In(language);

        Assert.All(new[] { Texts["{0} song artists called", 427].Value, Texts["{0} step artists called", 147].Value }, sentence => Assert.InRange(WidthOf(sentence), 1, MostBesideAFieldOf360));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-005")]
    [MemberData(nameof(Languages))]
    public void NoWordOfAKindOfChangeIsWiderThanItsTile(string language)
    {
        In(language);

        Assert.All(new[] { "Uprated", "Downrated", "New songs", "New charts", "Came back", "Charts: Left", "Re-stepped" }.SelectMany(kind => Texts[kind].Value.Split(' ', '-')), word => Assert.InRange(WidthOf(word), 1, MostInATileOf360));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-010")]
    public void InJapaneseUpratedAndDownratedFromMayGoOnInTheNextLine()
    {
        In("ja-JP");

        Assert.All(new[] { Texts["Uprated from {0}", "Phoenix"].Value, Texts["Downrated from {0}", "Phoenix"].Value }, words => Assert.DoesNotContain(StaysTogether, words));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-001")]
    public void InKoreanTheSongsSomebodyMadeAreNotCalledPlayed()
    {
        In("ko-KR");

        var page = new PeopleListPage([new PersonInAList("BanYa", "/Artists/banya", 92) { From = 1999, To = 2026 }], 1, 1, 92);
        var list = RenderComponent<PeopleList>(p => p.Add(people => people.Page, page).Add(people => people.Asked, ChartListAddress.Empty with { Of = Listed.SongArtists }).Add(people => people.Name, "BanYa"));
        var beside = RenderComponent<ShortListOfPeople>(p => p.Add(people => people.Title, "BanYa").Add(people => people.People, [new PersonInShort("MAX", "/Artists/max", 8)]).Add(people => people.AreCountedInSongs, true));

        Assert.Equal(("92곡", "8곡"), (list.Find(".n").TextContent, beside.Find(".of").TextContent));
    }
}
