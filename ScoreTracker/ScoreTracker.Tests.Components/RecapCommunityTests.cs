using AngleSharp.Dom;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Year2026.Groups;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapCommunityTests : RecapTestBase
{
    private static readonly Guid Crew = Guid.NewGuid();
    private static readonly Guid Secret = Guid.NewGuid();
    private static readonly Guid Open = Guid.NewGuid();

    private static readonly RecapPerson[] People = PeopleNamed("PLAYERTWO", "PLAYERTHREE");

    private static RecapShared Boards(params (GroupBoard2026 Board, int Place)[] ours)
    {
        return new RecapShared(1_146)
        {
            Communities = new GroupBoards<Guid>(27, ours.ToDictionary(own => own.Board, own => (IReadOnlyList<Standing<Guid>>)
                new[] { new Standing<Guid>(Secret, 1, 90), new Standing<Guid>(Open, 2, 80), new Standing<Guid>(Crew, own.Place, 70) }
                    .OrderBy(standing => standing.Place).ToArray()))
        };
    }

    private static CommunitySlide With(params Somebody[] others)
    {
        return new CommunitySlide(Crew, others, others.Length + 1);
    }

    private IRenderedComponent<Web.Components.Recaps.Year2026.Deck> DrawCrew(CommunitySlide crew, RecapShared? shared = null,
        bool isYours = true, bool mayReadItsName = true, PlayerType2026 own = PlayerType2026.Regular, FlagSlide? flag = null)
    {
        var names = new Dictionary<Guid, string> { [Open] = "Step Club" };
        if (mayReadItsName) names[Crew] = "Example Crew";
        return Draw(Seen(SeenBy(DeckOf() with { Community = crew, Flag = flag, Type = AType(own) }, isYours, People) with
        {
            Shared = shared ?? new RecapShared(1_146), Communities = names
        }));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-004")]
    public void ItStandsWithItsNameItsPeopleAndHowManyPlayPhoenix2()
    {
        var deck = DrawCrew(With(new Somebody(People[0].Id, PlayerType2026.Hipster), new Somebody(Guid.NewGuid(), null)),
            Boards((GroupBoard2026.Songs, 1), (GroupBoard2026.Days, 1), (GroupBoard2026.KPop, 1)));

        Assert.Equal("Example Crew", Words(deck.Find(".crew h2")));
        Assert.Equal("Three players on Phoenix 2.", Words(deck.Find(".crew .many")));
        Assert.Equal("1st of 27 communities: Songs per player and Days on a pad per player.", Words(deck.Find(".crew .ground > b")));
        Assert.Equal(new[] { "1st" }, LabelsIn(deck.Find(".crew .ground")));
        Assert.Equal(new[] { "", "PLAYERTWO", "You" }, deck.FindAll(".crew .big b").Select(Words).Order());
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-004")]
    public void WhatTheFlagHasSaidIsLeftOutHere()
    {
        var shared = Boards((GroupBoard2026.KPop, 1), (GroupBoard2026.TitleCharts, 1)) with
        {
            Flags = new GroupBoards<string>(18, new Dictionary<GroupBoard2026, IReadOnlyList<Standing<string>>>
                { [GroupBoard2026.KPop] = [new Standing<string>("Chile", 1, .3)] })
        };

        var deck = DrawCrew(With(Hidden(4, null)), shared, flag: new FlagSlide("Chile", Hidden(6, null), 0));

        Assert.Equal("1st of 27 communities: Title charts.", Words(deck.Find(".crew .ground > b")));
    }

    [Theory]
    [InlineData(3, "Three Grinders among them.")]
    [InlineData(2, "Every board")]
    [Trait("Verifies", "Y26FLAG-004")]
    public void OnNoBoardsTopItIsTheMostCommonOtherType(int grinders, string says)
    {
        var deck = DrawCrew(With([.. Hidden(5, PlayerType2026.Regular), .. Hidden(grinders, PlayerType2026.Grinder)]),
            Boards((GroupBoard2026.Songs, 9)));

        Assert.Equal(says, Words(deck.Find(".crew .ground > b")));
    }

    [Theory]
    [InlineData(1, "Five players here this year, and you’re the one on Rise.")]
    [InlineData(2, "Five players here this year. Two of them play Rise.")]
    [Trait("Verifies", "Y26FLAG-004")]
    public void WhoOnlyPlayedRiseReadsHowManyOthersDo(int onRise, string says)
    {
        Assert.Equal(says, Words(DrawCrew(With(Hidden(4, null)) with { PlayersOnRise = onRise }).Find(".crew .many")));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-004")]
    public void WhoDoesTheirTypesThingMostThereReadsThatNobodyDoesItMore()
    {
        var deck = DrawCrew(With(Hidden(4, null)) with { NobodyDoesItMore = true });

        Assert.Equal("Nobody shows up more than you.", Words(deck.Find(".crew h2")));
        Assert.Equal("Example Crew", Words(deck.Find(".crew .cloth")));
        Assert.Equal("Five players on Phoenix 2, in Example Crew.", Words(deck.Find(".crew .many")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "Y26FLAG-005")]
    public void WhoMayNotReadItsNameReadsYourCommunityAndNothingGivesItAway(bool nobodyDoesItMore)
    {
        var deck = DrawCrew(With([new Somebody(People[0].Id, PlayerType2026.Grinder), .. Hidden(3, null)]) with { NobodyDoesItMore = nobodyDoesItMore },
            Boards((GroupBoard2026.Songs, 3)), false, false);

        Assert.Equal("Your community", Words(deck.Find(".crew .cloth")));
        Assert.Equal("Five players on Phoenix 2.", Words(deck.Find(".crew .many")));
        Assert.Equal(new[] { "A community", "Step Club", "Your community" }, Behind(deck, "sh-boards").QuerySelectorAll(".row .nm").Select(Words));
        Assert.DoesNotContain("Example Crew", deck.Markup);
        Assert.DoesNotContain(Crew.ToString(), deck.Markup);
        Assert.DoesNotContain(Secret.ToString(), deck.Markup);
        Assert.DoesNotContain("private", deck.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-005")]
    public void ThePlayerReadsThatACommunityTheyAreNotInIsPrivate()
    {
        var page = Behind(DrawCrew(With(Hidden(4, null)), Boards((GroupBoard2026.Songs, 3))), "sh-boards");

        Assert.Equal(new[] { "A private community", "Step Club", "Example Crew" }, page.QuerySelectorAll(".row .nm").Select(Words));
        Assert.Equal("27 communities with five players or more.", Words(page.QuerySelector(".rule")!));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-008")]
    [Trait("Verifies", "DECK-014")]
    public void EverybodyIsThereByTypeTheHiddenOnesOnlyCounted()
    {
        var hidden = Hidden(3, PlayerType2026.Grinder);
        var deck = DrawCrew(With([
            .. hidden, new Somebody(People[0].Id, PlayerType2026.Grinder), new Somebody(People[1].Id, PlayerType2026.Grinder),
            .. Hidden(12, PlayerType2026.Loyalist), .. Hidden(1, null)
        ]), isYours: false, mayReadItsName: false);

        Assert.Equal("sh-crew-community", deck.Find(".crew .gate button").GetAttribute("data-sheet"));
        var page = Behind(deck, "sh-crew-community");
        Assert.Equal("Your community", Words(page.QuerySelector("h2")!));
        Assert.Equal(new[] { "5 Grinders", "1 Regular", "12 Loyalists", "1 too early to call" }, page.QuerySelectorAll("h3").Select(Words));
        Assert.Equal(new[] { "PLAYERTWO", "PLAYERTHREE", "and 3 more" }, page.QuerySelectorAll("section:first-child li").Select(NameIn));
        Assert.Equal(People.Select(person => $"sh-who-{person.Id}"), page.QuerySelectorAll("button[data-sheet]").Select(door => door.GetAttribute("data-sheet")));
        Assert.Equal("19 players on Phoenix 2.", Words(page.QuerySelector(".top .many")!));
        Assert.All(hidden, one => Assert.DoesNotContain(one.Id.ToString(), deck.Markup));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-008")]
    public void WhereEverybodyStandsInFrontThereIsNoPageBehind()
    {
        Assert.Empty(DrawCrew(With(Hidden(13, PlayerType2026.Grinder))).FindAll("template[data-behind=sh-crew-community]"));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-004")]
    [Trait("Verifies", "DECK-014")]
    public void ACommunityOfNinetySixHasEverybodyInThePhotoOnEveryScreen()
    {
        var people = PeopleNamed(Enumerable.Range(0, 95).Select(i => $"PLAYER {(char)('A' + i % 26)}{new string('X', i % 9)}").ToArray());
        var deck = Draw(Seen(SeenBy(DeckOf() with
        {
            Community = new CommunitySlide(Crew, people.Select((person, i) => new Somebody(person.Id, (PlayerType2026)(i % 16))).ToArray(), 96)
        }, true, people[..60]) with { Communities = new Dictionary<Guid, string> { [Crew] = "Example Crew" } }));

        foreach (var screen in new[] { "p", "t", "q", "w", "x" })
        {
            var named = deck.FindAll($".crew .stand .pp:not(.no-{screen})").Count + deck.FindAll($".crew .front button:not(.no-{screen})").Count
                - deck.FindAll($".crew .front li.no-{screen} button").Count;
            var counted = int.Parse(new string(Words(deck.Find($".crew .gate.{screen}")).Where(char.IsDigit).ToArray()));
            Assert.Equal(95, named + counted);
        }
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-004")]
    public void SomebodyWithAShortNameTakesTheRoomTheirFaceNeeds()
    {
        var you = new InAGroup(PlayerTwo, PlayerType2026.Regular, true);
        var people = PeopleNamed(Enumerable.Range(0, 40).Select(i => $"P{i}").ToArray())
            .Select(person => new InAGroup(person, PlayerType2026.Regular)).ToArray();

        Assert.All(PhotoScreen.All, screen =>
        {
            var photo = PhotoOfACrowd.On(screen, screen.High, you, people, [], [], 5);

            Assert.Equal(40, photo.Named.Sum(row => row.Count));
            Assert.All(photo.Named, row => Assert.InRange(row.Count * photo.Face, 1, screen.Wide + .001));
        });
    }

    private static string NameIn(IElement item)
    {
        foreach (var face in item.QuerySelectorAll(".face")) face.Remove();
        return Words(item);
    }
}
