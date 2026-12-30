using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ScoreTracker.CommunityTools.Wiring;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.E2E.Support;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class SessionDeliveryTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private readonly WireMockServer _maker = WireMockServer.Start();
    private Guid _player;

    private CommunityToolsConfiguration Configuration => fixture.Site.GetRequiredService<IOptions<CommunityToolsConfiguration>>().Value;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        Configuration.AllowPrivateWebhookTargets = true;
    }

    public Task DisposeAsync()
    {
        Configuration.AllowPrivateWebhookTargets = false;
        _maker.Stop();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "PGSESS-009")]
    public async Task ASessionIsHandedOverOnceWhateverTheServerAnswers()
    {
        _maker.Given(Request.Create().WithPath("/piu").UsingPost()).RespondWith(Response.Create().WithStatusCode(503));
        using var itsSlowFirstAnswer = new HttpClient();
        using var answer = await itsSlowFirstAnswer.PostAsync($"{_maker.Urls[0]}/piu", new StringContent("{}"));
        _maker.ResetLogEntries();
        var tool = Guid.NewGuid();
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlAsync($"""
            INSERT INTO [scores].[Tool] ([Id], [OwnerUserId], [Name], [Description], [Visibility], [AcceptsAllToolsShare], [WebhookMode], [WebhookUrl], [WebhookUrlVerifiedAt], [WebhookVerificationSecretHash], [CreatedAt], [AgreedToRulesAt], [Kind])
            VALUES ({tool}, {_player}, 'Arrow Almanac', 'What to play next', 'Private', 1, 'PiuGameSession', {_maker.Urls[0] + "/piu"}, SYSDATETIMEOFFSET(), 'made-up', SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 'Integrated');
            INSERT INTO [scores].[ToolShare] ([Id], [ToolId], [UserId], [Source], [GrantedAt]) VALUES (NEWID(), {tool}, {_player}, 'Direct', SYSDATETIMEOFFSET());
            """);

        await using var scope = fixture.Site.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISessionDeliveryClient>().DeliverSession(_player, MixEnum.Phoenix2, RedactedString.From("made-up"), "NIGHTJAR#7");

        Assert.Single(_maker.LogEntries);
    }
}
