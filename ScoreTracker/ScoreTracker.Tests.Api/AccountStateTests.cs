using System.Text.Json;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Dtos.Api;
using ScoreTracker.Web.Dtos.ApiV2;

namespace ScoreTracker.Tests.Api;

public sealed class AccountStateTests
{
    private static readonly User FromOregon = ApiTestData.PublicUser.LivingIn(Places.UnitedStates, UsState.From("OR"));

    private static string[] FieldsOf(object player) =>
        JsonSerializer.SerializeToElement(player).EnumerateObject().Select(field => field.Name).ToArray();

    [Fact]
    public void NeitherVersionTellsThePlayersState()
    {
        Assert.Equal(new[] { "Username", "GameTag", "Country", "AvatarUrl" }, FieldsOf(new PlayerDto(FromOregon)));
        Assert.Equal(new[] { "UserId", "Username", "Country", "AvatarUrl", "IsPublic", "GameTag" },
            FieldsOf(new PlayerV2Dto(FromOregon, null)));
    }
}
