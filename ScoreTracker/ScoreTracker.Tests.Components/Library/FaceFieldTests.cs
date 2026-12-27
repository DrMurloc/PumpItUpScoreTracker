using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class FaceFieldTests : ComponentTestBase
{
    private const string WhoPlayed = "Those who played in the last 7 days, the latest first";

    private static readonly DateTimeOffset Now = new(2026, 12, 26, 20, 0, 0, TimeSpan.Zero);

    private readonly List<Member> _heard = [];

    public FaceFieldTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-029")]
    public void WhoeverPlayedLastComesFirstAndThoseLongAgoAreSmallLights()
    {
        var field = Draw(Crowd(3, 5, 20));

        Assert.Equal(Enumerable.Range(0, 8).Select(at => $"P{at}, {at}h ago"), field.FindAll("li > button").Select(face => face.TextContent));
        Assert.Equal(WhoPlayed, field.Find("ul").GetAttribute("aria-label"));
        Assert.Equal($"22211111{new string('0', 20)}", field.Find(".piu-facefield").GetAttribute("data-played"));
        Assert.Equal(["0", .. Enumerable.Repeat("-1", 7)], field.FindAll("li > button").Select(face => face.GetAttribute("tabindex")));
    }

    [Theory]
    [InlineData(1, 0, 19, 20, false)]
    [InlineData(1, 0, 20, 1, false)]
    [InlineData(0, 0, 40, 40, true)]
    public void SmallCommunitiesAndQuietOnesShowEveryFace(int bright, int lit, int dim, int faces, bool isQuiet)
    {
        var field = Draw(Crowd(bright, lit, dim));

        Assert.Equal(faces, field.FindAll("li > button").Count);
        Assert.Equal(isQuiet, field.Find(".piu-facefield").HasAttribute("data-quiet"));
        Assert.Equal(faces > 1 ? null : WhoPlayed, field.Find("ul").GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-029")]
    public void EightOrFewerEachHaveALineOf28DaysWithTheLastToPlayFirst()
    {
        var field = Draw(
        [
            Played("Kiri", null), Played("OTTERPOP", 180, 27, 7) with { Note = "#3" }, Played("NIGHTJAR", 23, 1) with { Note = "#1", IsYou = true }, Played("PADAWAN", 5, 27, 23, 0) with { Note = "#2" }
        ]);
        var lines = field.FindAll("li > button");

        Assert.Equal(["PADAWAN", "NIGHTJARYou", "OTTERPOP", "Kiri"], lines.Select(line => line.QuerySelector(".name")!.TextContent));
        Assert.Equal(["#2 · 5h ago", "#1 · 23h ago", "#3 · 180h ago", ""], lines.Select(line => line.QuerySelector(".note")!.TextContent));
        Assert.Equal([", 3 days in four weeks", ", 1 day in four weeks", ", 2 days in four weeks", null], lines.Select(line => line.QuerySelector(".piu-hide")?.TextContent));
        Assert.All(lines, line => Assert.Equal(28, line.QuerySelectorAll(".days > i").Length));
        Assert.Equal([(0, "1"), (4, "1"), (27, "2")], lines[0].QuerySelectorAll(".days > i").Select((day, at) => (at, day.GetAttribute("data-v")!)).Where(day => day.Item2 != null));
        Assert.Equal(9, Draw(Crowd(0, 9, 0)).FindAll("canvas ~ ul > li").Count);
    }

    [Fact]
    public void AStatThatIsOnIsSaidAndTurnsTheLightsGold()
    {
        var field = Draw([Played("PADAWAN", 5, 23, 0) with { Played = Light.Bright, Shines = Light.Dim }], "titles");

        Assert.Equal(", 2 days with titles in four weeks", field.Find(".piu-hide").TextContent);
        Assert.Equal(("2", "0"), (field.Find(".piu-facefield").GetAttribute("data-played"), field.Find(".piu-facefield").GetAttribute("data-lights")));
        Assert.True(field.Find(".piu-facefield").HasAttribute("data-earned"));
    }

    [Theory]
    [InlineData("1", "P1")]
    [InlineData("25", "P25")]
    public async Task ThePageHearsWhoWasPickedAsItsOwnRecord(string at, string name)
    {
        var field = Draw(Crowd(3, 5, 20));

        await field.Find(".piu-facefield").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 1, To = at });

        Assert.Equal([(name, int.Parse(at))], _heard.Select(member => (member.Player.Name, member.Id)));
    }

    [Fact]
    public void TheOneThePageShowsHasTheRing()
    {
        var crowd = Crowd(3, 5, 20);
        crowd[2] = crowd[2] with { Picked = true };

        var field = Draw(crowd);

        Assert.Equal("P2, 2h ago", field.Find("[aria-current=true]").TextContent);
        Assert.Equal("2", field.Find(".piu-facefield").GetAttribute("data-holds"));
    }

    private static Member[] Crowd(int bright, int lit, int dim) => Enumerable.Range(0, bright + lit + dim)
        .Select(at => Played($"P{at}", at) with { Id = at, Played = at < bright ? Light.Bright : at < bright + lit ? Light.Lit : Light.Dim }).ToArray();

    private static Member Played(string name, int? hoursAgo, params int[] days) => new(new PlayerCard(name)) { Last = hoursAgo is { } hours ? Now.AddHours(-hours) : null, Ago = hoursAgo == null ? null : $"{hoursAgo}h ago", Days = days };

    private IRenderedComponent<FaceField<Member>> Draw(IReadOnlyList<Member> members, string? earned = null) =>
        RenderComponent<FaceField<Member>>(p => p.Add(f => f.Players, members.Reverse().OrderBy(member => member.Last == null).ToArray()).Add(f => f.Earned, earned).Add(f => f.OnPick, EventCallback.Factory.Create<Member>(this, _heard.Add)));

    public sealed record Member(PlayerCard Player) : FieldPlayer(Player)
    {
        public int Id { get; init; }
    }
}
