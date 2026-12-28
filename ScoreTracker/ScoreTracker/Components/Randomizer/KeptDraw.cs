using ScoreTracker.Randomizer.Contracts;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed record KeptDraw(OpenDraw Draw, string? Name = null, string? WhosPlaying = null)
{
    public static KeptDraw Of(LyingDraw lies, OwnMatch? match)
    {
        var draw = lies.AsItWasDealt();
        return new KeptDraw(draw with { Cards = draw.Cards.Select(card => card with { State = match?.Marks.GetValueOrDefault(card.Id) ?? DrawCardState.None }).ToArray() }, match?.Name, match?.WhosPlaying);
    }
}
