using ScoreTracker.Web.Services.ToolCode;

namespace ScoreTracker.Tests.Api.ToolGuides;

public sealed class GuideEndpointsTests
{
    private const string OnlyForAPlayer = "/api/v2/players/me/";

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    public void EveryEndpointAToolKeyOpensHasItsWordsInTheGuide()
    {
        var open = TheSite.AddressesAToolKeyOpens().Where(address => !address.StartsWith(OnlyForAPlayer)).Order().ToArray();

        Assert.True(open.Length > 20, $"Only {open.Length} endpoints found: the scan no longer sees the API.");
        Assert.Equal(open, GuideEndpoints.WithWords.Order());
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-027")]
    [InlineData("**`/api/v2/players`** Every player this key can read. Start here: the others take a `userId` from it.\n- Takes: `community` (a name as the site shows it; narrows, never adds), `cursor`, `limit`\n- A row: `userId`, `username`, `country`?, `avatarUrl`, `isPublic`, `gameTag`?")]
    [InlineData("- Takes: `mix`, the chart filters, `cursor`, `limit`\n- A row: `id`, `mix`,")]
    [InlineData("`bucket` (minimums, such as `S19:8` or `S21,S22:4`), `channel`, the version filters\n")]
    [InlineData("`isStageBroken`, `judgments`? (`perfects`, `greats`, `goods`, `bads`, `misses`, `maxCombo`?)")]
    [InlineData("**`/api/v2/mixes`** Every mix, the oldest first. `name` is what `mix` takes everywhere.\n- A row: `name`,")]
    [InlineData("**`/api/v2/charts/{chartId}`** One chart, as that mix has it.\n- Takes: `mix`\n- Answers: `id`,")]
    [InlineData("- A row: `rank`, `previousRank`?, `player` (`playerId`, `gameTag`, `avatarUrl`?, `isSupplemented`), `rating`,")]
    [InlineData("`tiers` (each `rank`, `value`, `weekDelta`?,")]
    public async Task WhatAnEndpointTakesAndAnswersComesFromTheSchema(string says)
    {
        Assert.Contains(says, new GuideEndpoints(await TheSite.SchemaAsync()).InWords());
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    public async Task TheGuidesOwnAddressIsNotInTheSchema()
    {
        Assert.DoesNotContain((await TheSite.SchemaAsync()).Paths.Keys, address => address.Contains("guide", StringComparison.OrdinalIgnoreCase));
    }
}
