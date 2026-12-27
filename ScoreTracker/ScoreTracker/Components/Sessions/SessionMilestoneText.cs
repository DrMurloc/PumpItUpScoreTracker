using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components;

internal static class SessionMilestoneText
{
    internal static string Of(PlayerMilestoneRecord milestone, IStringLocalizer<App> l)
    {
        return milestone.Kind switch
        {
            MilestoneKind.PumbilityGain =>
                $"{milestone.OldValue:N0} → {milestone.NewValue:N0} (+{PumbilityFormat.Gain(milestone.NewValue!.Value - milestone.OldValue!.Value)})",
            MilestoneKind.SinglesPumbilityGain =>
                $"{l["Singles"]} {milestone.OldValue:N0} → {milestone.NewValue:N0} (+{PumbilityFormat.Gain(milestone.NewValue!.Value - milestone.OldValue!.Value)})",
            MilestoneKind.DoublesPumbilityGain =>
                $"{l["Doubles"]} {milestone.OldValue:N0} → {milestone.NewValue:N0} (+{PumbilityFormat.Gain(milestone.NewValue!.Value - milestone.OldValue!.Value)})",
            MilestoneKind.HardmodePumbilityGain =>
                $"{milestone.OldValue:N0} → {milestone.NewValue:N0} (+{PumbilityFormat.Gain(milestone.NewValue!.Value - milestone.OldValue!.Value)})",
            MilestoneKind.HardmodeSinglesPumbilityGain =>
                $"{l["Singles"]} {milestone.OldValue:N0} → {milestone.NewValue:N0} (+{PumbilityFormat.Gain(milestone.NewValue!.Value - milestone.OldValue!.Value)})",
            MilestoneKind.HardmodeDoublesPumbilityGain =>
                $"{l["Doubles"]} {milestone.OldValue:N0} → {milestone.NewValue:N0} (+{PumbilityFormat.Gain(milestone.NewValue!.Value - milestone.OldValue!.Value)})",
            MilestoneKind.SinglesCompetitiveGain =>
                $"{l["Singles"]} {milestone.OldValue:0.00} → {milestone.NewValue:0.00}",
            MilestoneKind.DoublesCompetitiveGain =>
                $"{l["Doubles"]} {milestone.OldValue:0.00} → {milestone.NewValue:0.00}",
            MilestoneKind.TitleCompleted => $"{l["Completed"]} {milestone.Title}",
            MilestoneKind.FolderPassLamp => l["All {0} passed", milestone.Detail ?? string.Empty],
            MilestoneKind.FolderGradeLamp => FolderFloor(milestone, l),
            MilestoneKind.FolderPlateLamp => FolderFloor(milestone, l),
            MilestoneKind.FolderProgress => FolderProgress(milestone, l),
            MilestoneKind.WeeklyPlacement => $"#{milestone.NewValue:0} — {milestone.Title} {milestone.Detail}",
            MilestoneKind.OfficialPumbilityRank => OfficialRank(milestone, l),
            _ => milestone.Detail ?? string.Empty
        };
    }

    private static string FolderProgress(PlayerMilestoneRecord milestone, IStringLocalizer<App> l)
    {
        var detail = FolderProgressDetail.TryParse(milestone.Detail);
        if (detail == null) return milestone.Detail ?? string.Empty;

        var lamp = detail.IsLamp ? " 🎉" : string.Empty;
        return detail.GradeText == null
            ? $"{detail.Folder} — {detail.CompletionText}{lamp}"
            : l["{0} — {1} at {2}", detail.Folder, detail.CompletionText, detail.GradeText] + lamp;
    }

    private static string OfficialRank(PlayerMilestoneRecord milestone, IStringLocalizer<App> l)
    {
        var board = milestone.Detail switch
        {
            OfficialPumbilityBoardNames.Singles => $"PUMBILITY {l["Singles"]}",
            OfficialPumbilityBoardNames.Doubles => $"PUMBILITY {l["Doubles"]}",
            _ => "PUMBILITY"
        };
        return milestone.OldValue is { } was
            ? $"{board} ~#{was:0} → ~#{milestone.NewValue:0}"
            : $"{board} ~#{milestone.NewValue:0}";
    }

    private static string FolderFloor(PlayerMilestoneRecord milestone, IStringLocalizer<App> l)
    {
        var parts = (milestone.Detail ?? string.Empty).Split('|');
        return parts.Length == 2
            ? l["All {0} at {1} or better", parts[0], parts[1]]
            : milestone.Detail ?? string.Empty;
    }
}
