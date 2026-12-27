using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Moq;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Pages.Dev;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class MockedRecapTests : IDisposable
{
    private const string Cast = """
        {"kicks": {"name": "KICKS", "meta": {"year": "The Crossover"},
          "slides": [{"id": "cover"}, {"id": "bye", "say": {"lines": [{"a": [{"as": "day", "v": "2026-08-01"}]}]}}, {"id": "numbers"}],
          "facts": {"games": ["Phoenix 2", "Rise Arcade"],
                    "stats": {"mixes": [{"mix": "Phoenix 2", "plays": 3, "steps": 2434, "minutes": 5}, {"mix": "Rise Arcade", "plays": 1, "steps": 900, "minutes": 2}],
                              "minutes": 8, "moreThan": {"steps": 66}, "judged": null, "combo": {"combo": 700, "song": "Log In", "type": "Single", "level": 20},
                              "passes": 4, "grades": {"SSS+": 3, "A": 1}, "plates": {"Perfect Game": 1}, "levels": {"Single": {"20": 4}}, "types": {"Single": 4},
                              "songs": 1, "charts": 1, "artists": 1, "stepArtists": 0, "perfectGames": 1, "withoutBadOrMiss": 0, "points": 3900000,
                              "dated": {"plays": 4, "days": 2, "sessions": 2, "arcadeMinutes": 60, "longest": {"minutes": 40, "plays": 3, "steps": 2434},
                                        "biggestDay": {"day": "2026-08-01", "steps": 2434}}, "months": [{"month": 8, "plays": 4}]},
                    "bye": {"passes": 415, "song": {"name": "Log In", "type": "Single", "level": 20}}},
          "people": {"0": {"name": "kicks", "face": "12"},
                     "1": {"name": "SOCKS", "face": "", "seen": {"friend": true, "stranger": true}},
                     "2": {"name": "SHOES", "face": "07", "seen": {"friend": true, "stranger": false}}}}}
        """;

    private readonly string _folder = Directory.CreateTempSubdirectory("recap-mocks").FullName;

    public MockedRecapTests()
    {
        File.WriteAllText(Path.Combine(_folder, "cast.json"), Cast);
        File.WriteAllText(Path.Combine(_folder, "jackets.json"), """{"Log In": "login"}""");
        Directory.CreateDirectory(Path.Combine(_folder, "faces"));
        File.WriteAllText(Path.Combine(_folder, "faces", "12.webp"), "a face");
    }

    public void Dispose()
    {
        Directory.Delete(_folder, true);
    }

    private static MockedRecapModel In(string environment, string? folder)
    {
        return new MockedRecapModel(Mock.Of<IWebHostEnvironment>(e => e.EnvironmentName == environment),
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["RecapMocks:Folder"] = folder })
                .Build());
    }

    private static IActionResult? BeforeAnyHandlerOf(PageModel page)
    {
        var asked = new PageHandlerExecutingContext(new PageContext(new ActionContext(new DefaultHttpContext(),
                new RouteData(), new CompiledPageActionDescriptor())), new List<IFilterMetadata>(), null,
            new Dictionary<string, object?>(), page);
        page.OnPageHandlerExecuting(asked);
        return asked.Result;
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void OutsideDevelopmentThereIsNoSuchPage(string environment)
    {
        Assert.IsType<NotFoundResult>(BeforeAnyHandlerOf(In(environment, _folder)));
    }

    [Fact]
    public void InDevelopmentItAsksForTheFolderOfTheMocks()
    {
        Assert.Null(BeforeAnyHandlerOf(In("Development", _folder)));
        Assert.Contains("RecapMocks:Folder", Assert.IsType<ContentResult>(BeforeAnyHandlerOf(In("Development", null))).Content);
    }

    [Fact]
    public void AMockedPlayersSlidesAreDrawnFromWhatTheMocksSay()
    {
        var page = In("Development", _folder);

        Assert.IsType<PageResult>(page.OnGet("kicks"));

        var recap = page.Recap;
        Assert.Equal("KICKS", recap.Player.Name);
        Assert.Equal(new[] { MixEnum.Phoenix2, MixEnum.RiseArcade }, recap.Deck.Cover!.Mixes);
        Assert.True(recap.Deck.Cover.IsOnKeyboard);
        Assert.Equal((415, new DateOnly(2026, 8, 1)), (recap.Deck.Goodbye!.PassedCharts, recap.Deck.Goodbye.LastSong!.Day));
        var numbers = recap.Deck.Numbers!;
        Assert.Equal((4, 3_334, 8, 66, 3, true), (numbers.Plays(), numbers.Steps(), numbers.Minutes(), numbers.PercentOfPlayersWithFewerSteps,
            numbers.Grades[PhoenixLetterGrade.SSSPlus], numbers.IsOnKeyboard));
        Assert.Equal((40, new DateOnly(2026, 8, 1)), (numbers.Time!.LongestSession!.Minutes, numbers.Time.DayWithTheMostSteps!.Day));
        var chart = recap.ChartOn(MixEnum.Phoenix2, recap.Deck.Goodbye.LastSong.ChartId)!;
        Assert.Equal(("Log In", "S20"), ((string)chart.Song.Name, chart.DifficultyString));
        Assert.Contains("jackets/login.jpg", chart.Song.ImagePath.ToString());
        Assert.IsType<NotFoundResult>(page.OnGet("nobody"));
    }

    [Theory]
    [InlineData("self", 3)]
    [InlineData("friend", 3)]
    [InlineData("stranger", 2)]
    public void AViewerSeesThePeopleTheMocksLetThemSee(string viewer, int people)
    {
        Assert.Equal(people, new RecapCast(_folder).Seen("kicks", viewer)!.People.Count);
        Assert.Equal(viewer == "self", new RecapCast(_folder).Seen("kicks", viewer)!.IsYours);
    }

    [Fact]
    public void ItsPicturesComeFromThatFolderAndNoOther()
    {
        var page = In("Development", _folder);

        var face = Assert.IsType<FileStreamResult>(page.OnGetPicture("faces/12.webp"));
        using (var picture = new StreamReader(face.FileStream)) Assert.Equal("a face", picture.ReadToEnd());
        Assert.Equal("image/webp", face.ContentType);
        Assert.IsType<NotFoundResult>(page.OnGetPicture("faces/13.webp"));
        File.WriteAllText(_folder + ".webp", "outside");
        try
        {
            Assert.IsType<NotFoundResult>(page.OnGetPicture($"../{Path.GetFileName(_folder)}.webp"));
        }
        finally
        {
            File.Delete(_folder + ".webp");
        }
    }
}
