using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

public sealed class HelpText
{
    public static readonly HelpText Pumbility = new(L => new HelpWords(
        L["The sum of your 50 best-rated charts. What each is worth comes from its level, your grade and your plate."], L["PUMBILITY"],
        "/PumbilityCalculator") { Picture = HelpPicture.WhatOneIsWorth });

    public static readonly HelpText CompetitiveLevel = new(L => new HelpWords(
        L["The level you play at: the average of your 100 best passes. A pass counts as its chart’s level at 965,000, and as one more or less for every 17,500. Singles from 20 up count a little higher."],
        L["Competitive Level"]) { Picture = HelpPicture.OneLevelUpAndDown });

    public static readonly HelpText ProjectedScore = new(L => new HelpWords(
        L["What you’d likely score on a chart: the middle score of the players near your PUMBILITY. Your own score never counts, and with fewer than five of theirs there is none."],
        L["Projected Score"]) { Picture = HelpPicture.TheMiddleOfFive });

    public static readonly HelpText Plates = new(L => new HelpWords(
        L["How few notes went wrong, whatever your score and grade. A broken play has no plate."], L["Plates"]) { Picture = HelpPicture.EveryPlate });

    public static readonly HelpText Peers = new(L => new HelpWords(
        L["Players whose PUMBILITY is at most 500 below yours or 250 above. Singles and Doubles are counted apart."], L["Peers"]));

    private readonly Func<IStringLocalizer, HelpWords> _words;

    private HelpText(Func<IStringLocalizer, HelpWords> words)
    {
        _words = words;
    }

    public static implicit operator HelpText(string words) => new(_ => new HelpWords(words));

    public static implicit operator HelpText(LocalizedString words) => words.Value;

    internal HelpWords In(IStringLocalizer L) => _words(L);
}

internal sealed record HelpWords(string Text, string? Label = null, string? Href = null)
{
    public HelpPicture Picture { get; init; }
}

internal enum HelpPicture
{
    None,
    WhatOneIsWorth,
    OneLevelUpAndDown,
    TheMiddleOfFive,
    EveryPlate
}
