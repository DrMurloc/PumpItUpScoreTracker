using Microsoft.Extensions.Localization;
using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.Account.Settings;

public static class GoingPublic
{
    public static IReadOnlyList<(IconName Icon, string Words)> WhatFollows(IStringLocalizer<App> l)
    {
        return
        [
            (IconName.OfficialPlace, l["Anyone can open your page and see your scores and progress."]), (IconName.Communities, l["You join the World community."]),
            (IconName.CommunityTools, l["Community tools can read your scores. You can turn that off right after."]), (IconName.Sessions, l["If you were public before, whoever followed you sees your progress again."])
        ];
    }
}
