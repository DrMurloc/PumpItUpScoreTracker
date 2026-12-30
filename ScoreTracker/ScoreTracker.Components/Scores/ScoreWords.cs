using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

internal sealed record ScoreWords(string More, string Perfect, string Under, string Stays, string Above, string Same, string TooHigh, string Offer, string Only, string Short, string OneShort, string OverAPass, string First)
{
    private static readonly JsonSerializerOptions WithoutTheMissing = new(JsonSerializerOptions.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public string? OverAPassBesideAnOffer { get; init; }

    public string? Top { get; init; }

    public string? OneGreatFrom { get; init; }

    public string? GreatsFrom { get; init; }

    public string? OneGreat { get; init; }

    public string? Greats { get; init; }

    public string? APerfectGame { get; init; }

    [JsonIgnore]
    public string ForTheScript => JsonSerializer.Serialize(this, WithoutTheMissing);

    public string InGreats(int many) => many == 1 ? OneGreat! : string.Format(Greats!, many.ToString("N0"));

    public string GreatsTo(int many, string? grade) => string.Format(many == 1 ? OneGreatFrom! : GreatsFrom!, many.ToString("N0"), grade ?? APerfectGame);

    public static ScoreWords Of(IStringLocalizer L) => new(
        L["{0} to {1} (next grade)"], L["{0} to a Perfect Game"], L["{0} under your score"], L["{0} under your score, which stays"], L["{0} over your score, which stays"], L["The same as your score"],
        L["A score is a number from 0 to {0}."], L["Library: {0}?"], L["Library: Only {0}"], L["{0} more digits"], L["1 more digit"], L["This replaces a pass"], L["Type a score first."]);
}
