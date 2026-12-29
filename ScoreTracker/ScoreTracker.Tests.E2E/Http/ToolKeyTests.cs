using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class ToolKeyTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private static readonly string Key = $"piu_scores_live_{new string('a', 64)}";

    private readonly HttpClient _tool = new() { BaseAddress = new Uri(fixture.BaseUrl) };

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        var (tool, maker) = (Guid.NewGuid(), await fixture.Seed.SeedUserAsync("NIGHTJAR"));
        await ChangeAsync($"""
            INSERT INTO [scores].[Tool] ([Id], [OwnerUserId], [Name], [Description], [Visibility], [AcceptsAllToolsShare], [WebhookMode], [CreatedAt], [AgreedToRulesAt], [Kind])
            VALUES ({tool}, {maker}, 'Arrow Almanac', 'What to play next', 'Private', 1, 'None', SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 'Integrated');
            INSERT INTO [scores].[ToolApiKey] ([Id], [ToolId], [Name], [KeyHash], [Last4], [CreatedAt]) VALUES (NEWID(), {tool}, 'nightly-sync', {Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Key)))}, {Key[^4..]}, SYSDATETIMEOFFSET());
            """);
    }

    public Task DisposeAsync()
    {
        _tool.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "APIAUTH-003")]
    [Trait("Verifies", "APIAUTH-004")]
    public async Task AToolsKeyIsAnsweredUntilItIsRevokedAndNobodyIsWithoutOne()
    {
        Assert.Equal((HttpStatusCode.Unauthorized, ""), await AskAsync(null));

        var (answered, mixes) = await AskAsync(Key);
        Assert.Equal(HttpStatusCode.OK, answered);
        Assert.Contains("Phoenix 2", mixes);

        await ChangeAsync($"UPDATE [scores].[ToolApiKey] SET [RevokedAt] = SYSDATETIMEOFFSET()");
        Assert.Equal((HttpStatusCode.Unauthorized, ""), await AskAsync(Key));
    }

    private async Task<(HttpStatusCode Status, string Body)> AskAsync(string? key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v2/mixes");
        if (key != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        using var answer = await _tool.SendAsync(request);
        return (answer.StatusCode, await answer.Content.ReadAsStringAsync());
    }

    private async Task ChangeAsync(FormattableString sql)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlAsync(sql);
    }
}
