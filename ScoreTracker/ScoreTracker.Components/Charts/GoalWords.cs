using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

internal sealed record GoalWords(IStringLocalizer L)
{
    public string APerfectGame => L["Chart Details: a Perfect Game"];

    public string OneGreatFrom => L["{0} Great from {1}"];

    public string GreatsFrom => L["{0} Greats from {1}"];

    public string NameOf(GradeGoal goal) => goal.Player is { } player
        ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? $"{player.Name}さん" : player.Name
        : goal.Grade?.GetName() ?? APerfectGame;

    public string Greats(int many) => many == 1 ? L["1 Great"] : L["{0} Greats", many.ToString("N0")];

    public string GreatsTo(int many, string name) => string.Format(many == 1 ? OneGreatFrom : GreatsFrom, many.ToString("N0"), name);

    public RenderFragment From(GradeGoal goal, int best)
    {
        var points = (goal.Score - best).ToString("N0");
        return goal.Greats is { } greats
            ? InASentence.Bold(GreatsTo(greats, NameOf(goal)), Greats(greats), goal.Player?.Name)
            : InASentence.Bold(L["{0} to {1} (next grade)", points, NameOf(goal)], points, goal.Player?.Name);
    }

    public RenderFragment Before(GradeGoal goal)
    {
        var score = goal.Score.ToString("N0");
        return goal.Greats is { } greats
            ? InASentence.Bold(greats == 1 ? L["Room for {0} Great at {1}", greats, NameOf(goal)] : L["Room for {0} Greats at {1}", greats.ToString("N0"), NameOf(goal)], Greats(greats), goal.Player?.Name)
            : InASentence.Bold(L["{0} gets you {1}", score, NameOf(goal)], score, goal.Player?.Name);
    }
}
