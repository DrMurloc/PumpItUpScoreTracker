using Microsoft.Extensions.Localization;

namespace ScoreTracker.Web.Components.Pql;

public static class PqlBadgeWords
{
    public static string? Of(string badge, IStringLocalizer<App> L)
    {
        return badge switch
        {
            "Twists" => L["You turn sideways"],
            "Runs Without Twists" => L["Runs facing the screen"],
            "Runs" => L["Foot after foot, without a stop"],
            "Anchor Runs" => L["Runs where one arrow keeps coming back"],
            "Bracket Runs" => L["Runs with two arrows under one foot"],
            "Drills" => L["The same two arrows, over and over"],
            "Bracket Drills" => L["Drills with two arrows under one foot"],
            "Bursty" => L["Short runs with rests between"],
            "Sustained" => L["Long stretches without a rest"],
            "Brackets" => L["Two arrows under one foot"],
            "Staggered Brackets" => L["One foot, two arrows, one just after the other"],
            "Bracket Jumps" => L["Three or four arrows at once"],
            "Bracket Twists" => L["Brackets while you turn"],
            "Jacks" => L["The same arrow again and again, one foot"],
            "Jumps" => L["Both feet at once"],
            "Doublesteps" => L["One foot twice in a row"],
            "Footswitches" => L["The same arrow, the other foot"],
            "5-Stairs" => L["A run across one pad"],
            "10-Stairs" => L["A run across both pads"],
            "Mid-4 Doubles" => L["Only the four arrows in the middle"],
            "Mid-6 Doubles" => L["Only the six arrows in the middle"],
            "Side-3 Singles" => L["Only the three arrows on one side"],
            "Splits" => L["Your feet far apart"],
            "Hands" => L["More arrows than two feet can take"],
            "Hold Footswitches" => L["You change feet on an arrow you’re holding"],
            "Hold Footslides" => L["The foot on a hold presses other arrows too"],
            "Yog Walks" => L["A long zigzag across both pads, two arrows on and one back"],
            "Cross-pad Transitions" => L["Four steps from one pad to the other"],
            "Co-op Pad Transitions" => L["Six steps from one edge of the two pads to the other"],
            _ => (string?)null
        };
    }
}
