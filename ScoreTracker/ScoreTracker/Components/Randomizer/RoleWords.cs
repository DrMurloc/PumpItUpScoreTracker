using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Randomizer;

public static class RoleWords
{
    public static string RoleOf(this IStringLocalizer<App> L, TournamentRole role) => role switch
    {
        TournamentRole.HeadTournamentOrganizer => L["Head TO"],
        TournamentRole.TournamentOrganizer => L["Role: TO"],
        _ => L["Assistant"]
    };
}
