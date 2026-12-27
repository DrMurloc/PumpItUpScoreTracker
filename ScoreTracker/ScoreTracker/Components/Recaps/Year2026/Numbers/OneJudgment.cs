using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Numbers;

public sealed record OneJudgment(string Name, int Count, string Color)
{
    public static readonly IReadOnlyList<string> Colors = ["sky", "acid", "gold", "bad", "miss"];

    public static IReadOnlyList<OneJudgment> In(JudgedPlays judged, IStringLocalizer<App> L)
    {
        return
        [
            new OneJudgment(L["Perfect"], judged.Perfects, Colors[0]), new OneJudgment(L["Great"], judged.Greats, Colors[1]),
            new OneJudgment(L["Recap: Good"], judged.Goods, Colors[2]), new OneJudgment(L["Bad"], judged.Bads, Colors[3]),
            new OneJudgment(L["Miss"], judged.Misses, Colors[4])
        ];
    }
}
