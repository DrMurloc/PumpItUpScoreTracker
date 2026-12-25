using System.Globalization;
using System.Text.Json;
using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Web.Pages.Dev;

public sealed class MockedDoors(JsonElement told, Func<string, Guid> chartCalled, Func<string, Guid> idOf, MockedThings things)
{
    private const int SongsBesideTheirs = 4;

    private readonly MockedProofs _proofs = new(chartCalled);

    public MoreSlide? More()
    {
        return MockedDeck.SlideOf(told, "more") is { } slide ? new MoreSlide(MockedDeck.LinesOf(slide).Select(DoorOf).ToArray()) : null;
    }

    public InTheWorld? InTheWorld()
    {
        if (MockedDeck.FactsOf(told, "world") is not { } facts || !facts.TryGetProperty("places", out var places)
                                                               || places.GetArrayLength() == 0) return null;

        var isFirst = facts.TryGetProperty("tied", out var tied) && tied.ValueKind == JsonValueKind.Object && places[0][0].GetInt32() == 1;
        return new InTheWorld(Rows(places).Select(place => new PlaceOnAChart(place[0].GetInt32(), Chart(place[1]))).ToArray())
        {
            Boards = facts.GetProperty("year").GetInt32(), BoardsStillThere = facts.GetProperty("boards").GetInt32(),
            OthersInFirst = isFirst ? tied.GetProperty("names").GetInt32() : null,
            InFirstToo = isFirst ? Rows(tied.GetProperty("people")).Select(person => idOf(person.GetRawText())).ToArray() : []
        };
    }

    public WholeSetSlide? TheWholeSet()
    {
        if (MockedDeck.SlideOf(told, "book") is not { } slide) return null;

        var yours = MockedDeck.LinesOf(slide).First();
        return new WholeSetSlide(MockedDeck.TextOf(yours).StartsWith("{0}") ? yours.GetProperty("a")[0].GetProperty("v").GetInt32() : 0)
        {
            WhatYouDid = WhatTheyDid("badges", 1).Concat(WhatTheyDid("feats", 2)).Concat(AnyDayNow()).ToArray()
        };
    }

    public Guid[] Known()
    {
        var closest = MockedDeck.FactsOf(told, "crew") is { } crew
            ? Rows(crew.GetProperty("members")).Select(member => member[0].GetRawText()).ToList()
            : [];
        return told.GetProperty("people").EnumerateObject().Select(person => person.Name).Where(person => person != "0")
            .OrderBy(person => closest.IndexOf(person) is >= 0 and var place ? place : int.MaxValue).ThenBy(int.Parse).Select(idOf).ToArray();
    }

    private IEnumerable<Proof> WhatTheyDid(string kind, int say)
    {
        return MockedDeck.FactsOf(told, kind) is { } facts
            ? Rows(facts).Select(done => _proofs.Read(things.NameOf(done[0].GetString()!), done[say]))
            : [];
    }

    private IEnumerable<Proof> AnyDayNow()
    {
        return MockedDeck.FactsOf(told, "anyday") is { } facts
            ? [new AchievementProof.AnyDayNow(Chart(facts.GetProperty("chart")), facts.GetProperty("plays").GetInt32(), facts.GetProperty("best").GetInt32())]
            : [];
    }

    private MoreDoor DoorOf(JsonElement line)
    {
        var said = line.TryGetProperty("a", out var values) ? values : default;
        return line.GetProperty("sheet").GetString() switch
        {
            "sh-hard" => new MoreDoor.HardestPass(Chart(said[0].GetProperty("t")), Number(said[1]))
            {
                OfTheOtherType = Fact("hard").GetProperty("other") is { ValueKind: JsonValueKind.Object } other
                    ? new ScoreOnAChart(Chart(other.GetProperty("chart").GetProperty("label")), other.GetProperty("score").GetInt32())
                    : null
            },
            "sh-stuck" => Stuck(said),
            "sh-blame" => Blame(said),
            "sh-love" => new MoreDoor.YourLoveLife(Rows(line.GetProperty("all")).Select(SongIn).ToArray()),
            "sh-old" => new MoreDoor.YouVersusTheOldYou(Number(said[0]), Number(said[1]), Number(said[2]))
                { BeatenByTheMost = ThenAndNow(Fact("old").GetProperty("best")), StillStanding = ThenAndNow(Fact("old").GetProperty("worst")) },
            "sh-dance" => Dance(said),
            "sh-world" => new MoreDoor.WorldFamous(Number(said[0]), Chart(said[1].GetProperty("t"))),
            "sh-time" => new MoreDoor.WhereTheTimeWent(Number(said[0]), Number(said[1]))
                { MinutesAtTheArcade = MinutesOf("arcade"), MinutesOfSongs = MinutesOf("song") },
            "sh-feat" => new MoreDoor.WhatYouPulledOff((AchievementProof)_proofs.Read(said[0].GetProperty("t").GetString()!, line.GetProperty("then")[0])),
            "sh-fan" => new MoreDoor.MoreThanMost(said[0].GetProperty("t").GetString()!, said[1].GetProperty("v").GetDouble())
            {
                IsFanClubPresident = line.GetProperty("name").GetProperty("k").GetString() == "Fan Club President",
                Plays = Fact("fan").GetProperty("plays").GetInt32(), Songs = InSessions(Fact("fan").GetProperty("songs"), atLeast: 1).Take(3).ToArray()
            },
            "sh-owes" => new MoreDoor.OwesYouOne(Chart(said[0].GetProperty("t")), Number(said[1]))
            {
                Score = MockedDeck.FactsOf(told, "owes") is { } owes && owes.GetProperty("chart").GetString() == said[0].GetProperty("t").GetString()
                    ? owes.GetProperty("score").GetInt32()
                    : null
            },
            "sh-third" => new MoreDoor.ThirdCabinetsTheCharm(Number(said[0])) { Best = ThenAndNow(Fact("third").GetProperty("list")) },
            "sh-coops" => new MoreDoor.WhosGotPlayer2(Number(said[0])) { PassedOnPhoenix2ByPlayers = MockedPlays.ByPlayers(Fact("coop"), "by") },
            _ => new MoreDoor.AnyDayNow(Chart(said[0].GetProperty("t")), Number(said[1])) { Best = Fact("anyday").GetProperty("best").GetInt32() }
        };
    }

    private MoreDoor.StuckInYourFeet Stuck(JsonElement said)
    {
        var (song, facts) = (said[0].GetProperty("t").GetString(), Fact("stuck"));
        return new MoreDoor.StuckInYourFeet(chartCalled(song!), Number(said[1]))
        {
            OtherSongs = InSessions(facts.GetProperty("songs"), song).Take(SongsBesideTheirs).ToArray(),
            Charts = InSessions(facts.GetProperty("usual")).ToArray(),
            Months = Rows(facts.GetProperty("months")).Select(month => new SongOfAMonth(month[0].GetInt32(), Chart(month[1]))).ToArray()
        };
    }

    private MoreDoor.BlameAndThankThesePeople Blame(JsonElement said)
    {
        var facts = Fact("blame");
        var steps = Artists(facts.GetProperty("steps")).ToList();
        double? times = null;
        if (facts.GetProperty("more") is { ValueKind: JsonValueKind.Object } more)
        {
            times = more.GetProperty("times").GetDouble();
            var named = more.GetProperty("name").GetString()!;
            if (steps.TrueForAll(artist => artist.Artist != named)) steps.Add(new ArtistInSessions(named, more.GetProperty("sessions").GetInt32()));
        }

        return new MoreDoor.BlameAndThankThesePeople(said[0].GetProperty("t").GetString()!, said[1].GetProperty("t").GetString()!)
        {
            TimesTheUsual = times, Sessions = told.GetProperty("meta").GetProperty("sessions").GetInt32(), StepArtists = steps,
            SongArtists = Artists(facts.GetProperty("songs")).ToArray()
        };
    }

    private MoreDoor.DancePartner Dance(JsonElement said)
    {
        var facts = Fact("dance");
        var won = facts.GetProperty("won") is { ValueKind: JsonValueKind.Array } both ? (both[0].GetInt32(), both[1].GetInt32()) : (0, 0);
        return new MoreDoor.DancePartner(idOf(facts.GetProperty("who").GetRawText()), Number(said[0]), Number(said[1]))
        {
            ChartsOfTheSongs = Rows(facts.GetProperty("list")).Take(6).Select(Chart).ToArray(), OnTheSameChart = won.Item1 + won.Item2,
            WonByYou = won.Item1, WonByThem = won.Item2
        };
    }

    private SongInYourLife SongIn(JsonElement line)
    {
        var song = line.GetProperty("a")[0].GetProperty("t").GetString()!;
        var facts = Fact("love").GetProperty(song);
        return new SongInYourLife(line.GetProperty("role").GetString() switch
        {
            "is" => PartInYourLife.ItsComplicated,
            "ex" => PartInYourLife.TheEx,
            "new" => PartInYourLife.NewCrush,
            _ => PartInYourLife.TheFling
        }, chartCalled(song))
        {
            Plays = facts.GetProperty("plays").GetInt32(), Passes = facts.GetProperty("passes").GetInt32(),
            Sessions = facts.GetProperty("sessions").GetInt32(), FirstDay = Day(facts.GetProperty("first")), LastDay = Day(facts.GetProperty("last"))
        };
    }

    private IEnumerable<ChartInSessions> InSessions(JsonElement rows, string? butNot = null, int atLeast = 2)
    {
        return Rows(rows).Where(row => row[0].GetString() != butNot && row[1].GetInt32() >= atLeast)
            .Select(row => new ChartInSessions(Chart(row[0]), row[1].GetInt32()));
    }

    private ThenAndNow[] ThenAndNow(JsonElement rows)
    {
        return Rows(rows).Select(row => new ThenAndNow(Chart(row[0]), row[1].GetInt32(), row[2].GetInt32())).ToArray();
    }

    private static IEnumerable<ArtistInSessions> Artists(JsonElement rows)
    {
        return Rows(rows).Select(row => new ArtistInSessions(row[0].GetString()!, row[1].GetInt32()));
    }

    private int MinutesOf(string kind)
    {
        return (int)Math.Round(Fact("time").GetProperty(kind).GetDouble() * 60);
    }

    private JsonElement Fact(string name)
    {
        return told.GetProperty("facts").GetProperty(name);
    }

    private Guid Chart(JsonElement label)
    {
        return chartCalled(label.GetString()!);
    }

    private static int Number(JsonElement value)
    {
        return value.GetProperty("v").GetInt32();
    }

    private static DateOnly Day(JsonElement day)
    {
        return DateOnly.Parse(day.GetString()!, CultureInfo.InvariantCulture);
    }

    private static IEnumerable<JsonElement> Rows(JsonElement list)
    {
        return list.EnumerateArray();
    }
}
