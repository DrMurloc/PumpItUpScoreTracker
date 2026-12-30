using System.Net;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class SessionsPageTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int Sessions = 5;
    private const int MostQuestions = 13;
    private const string OldAddress = "/UploadPhoenixScores";

    private static readonly DateTimeOffset FirstNight = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);

    private Guid _player;

    private string Address => $"/Player/{_player}/Sessions";

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync("Skyline", "Live");
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [Trait("Verifies", "SESSION-025")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TheFirstResponseHoldsThePageAndAsksLittleAndNotToBeListed(bool isTheirs)
    {
        for (var night = 0; night < Sessions; night++)
        {
            var began = FirstNight.AddDays(night * 2);
            var session = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _player, began.AddMinutes(30), night + 1);
            for (var play = 0; play <= night; play++)
                await fixture.Seed.SeedJudgedPlayAsync(MixEnum.Phoenix2, _player, await fixture.Seed.SeedPhoenix2ChartAsync($"Song {night} {play}", 15 + play, play % 2 == 0 ? "Single" : "Double"), session,
                    began.AddMinutes(play * 3), 960_000 + play, "SuperbGame", new JudgementCounts(900, 20, 5, 1, 2, 400));
            await fixture.Seed.SeedMilestoneAsync(_player, session, began.AddMinutes(31), "PumbilityGain", 15_000 + night * 10, 15_010 + night * 10, mix: MixEnum.Phoenix2);
        }

        await fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, _player, 15_000 + Sessions * 10, singlesLevel: 1);
        using var reader = fixture.NewVisitor(MixEnum.Phoenix2);
        if (isTheirs) await reader.SignInAsync(_player);
        await reader.GetStringAsync(Address);

        HttpResponseMessage answer = null!;
        var asked = await fixture.Statements.During(async () => answer = await reader.GetAsync(Address));

        var page = WebUtility.HtmlDecode(await answer.Content.ReadAsStringAsync());
        Assert.All(["Session 5, ", "Song 4 0", "src=\"js/sessions."], part => Assert.Contains(part, page));
        Assert.Equal(["noindex"], answer.Headers.GetValues("X-Robots-Tag"));
        Assert.True(asked.Count is > 0 and <= MostQuestions, string.Join(Environment.NewLine, asked));
    }

    [Theory]
    [Trait("Verifies", "IMPORT-001")]
    [Trait("Verifies", "IMPORT-003")]
    [InlineData(MixEnum.Phoenix2, "/Login?returnUrl=%2FUploadPhoenixScores", true)]
    [InlineData(MixEnum.Phoenix, "/uploadphoenixscores/?from=discord", true)]
    [InlineData(MixEnum.Rise, "/Mix/Set?mix=Phoenix2&redirectUrl=/UploadPhoenixScores", true)]
    [InlineData(MixEnum.Phoenix2, "/Mix/Set?mix=Rise&redirectUrl=/UploadPhoenixScores", false)]
    public async Task EveryWayToTheOldAddressArrivesWhereItShould(MixEnum mix, string way, bool leadsToThePage)
    {
        using var reader = fixture.NewVisitor(mix, followsRedirects: true);
        await reader.SignInAsync(_player);

        using var answer = await reader.GetAsync(way);

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal(leadsToThePage ? $"{Address}?options=open" : OldAddress, answer.RequestMessage!.RequestUri!.PathAndQuery);
    }
}
