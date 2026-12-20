using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace ScoreTracker.Tests.E2E.Support;

internal static class PiuGameStubs
{
    public const string GameTag = "E2EPLAYER";

    public const string CardId = "9990001";

    public const string SessionId = "e2e-session-token";

    public static void MapPiuGameSite(this WireMockServer server)
    {
        server.Given(Request.Create().WithPath("/bbs/login_check.php").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Set-Cookie", $"sid={SessionId}; Path=/")
                .WithBody("OK"));

        server.Given(Request.Create().WithPath("/my_page/title.php").UsingGet())
            .RespondWith(HtmlFixture("AccountTitles.html"));

        server.Given(Request.Create().WithPath("/my_page/game_id_information.php").UsingGet())
            .RespondWith(HtmlFixture("GameCards.html"));

        server.Given(Request.Create().WithPath("/my_page/my_best_score.php").UsingGet())
            .RespondWith(HtmlFixture("BestScores_SinglePage.html"));

        server.Given(Request.Create().WithPath("/my_page/recently_played.php").UsingGet())
            .RespondWith(HtmlFixture("RecentlyPlayed.html"));

        server.Given(Request.Create().WithPath("/ajax/sub_profile.php").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody("OK"));

        server.Given(Request.Create().WithPath("/").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody("<html></html>"));
    }

    public static void MapPhoenix2BestScorePages(this WireMockServer server)
    {
        server.Given(Request.Create().WithPath("/my_page/my_best_score.php").WithParam("page", "1").UsingGet())
            .RespondWith(HtmlFixture("BestScores_Phoenix2_Page1.html"));
        server.Given(Request.Create().WithPath("/my_page/my_best_score.php").WithParam("page", "2").UsingGet())
            .RespondWith(HtmlFixture("BestScores_Phoenix2_Page2.html"));
        server.Given(Request.Create().WithPath("/").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/html; charset=utf-8")
                .WithBody("<!DOCTYPE html><html><body></body></html>"));
    }

    public static void MapPiuGameInvalidLogin(this WireMockServer server)
    {
        server.Given(Request.Create().WithPath("/bbs/login_check.php").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Set-Cookie", $"sid={SessionId}; Path=/")
                .WithBody("OK"));

        server.Given(Request.Create().WithPath("/my_page/title.php").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/html; charset=utf-8")
                .WithBody("<html><body><div class=\"login_wrap\"></div></body></html>"));

        server.Given(Request.Create().WithPath("/").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody("<html></html>"));
    }

    private static IResponseBuilder HtmlFixture(string fileName)
    {
        return Response.Create()
            .WithStatusCode(200)
            .WithHeader("Content-Type", "text/html; charset=utf-8")
            .WithBodyFromFile(Path.Combine(AppContext.BaseDirectory, "PiuGame", "Fixtures", fileName));
    }
}
