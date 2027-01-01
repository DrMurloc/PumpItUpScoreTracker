using System.Globalization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public static class StepChartWords
{
    private static readonly IReadOnlyList<(StepChartStep Step, string Title)> Steps =
    [
        (StepChartStep.Files, "Take the new step files"), (StepChartStep.Analysis, "Work out feet, skills and lookalikes"), (StepChartStep.Comparison, "Compare with the release before"), (StepChartStep.Loading, "Load it")
    ];

    public static string Title(this StepFilesRecord files) => files.Version == null ? "New step files are published" : $"{files.Version}’s step files are published";

    public static string InWords(this StepFilesRecord files)
    {
        var missing = files.NotInTheCatalog;
        return missing.Count == 0
            ? $"{PatchWords.Songs(files.Songs, files.Charts)}, by The Resistance."
            : $"{TroubleWords.Times(files.Songs, "song")}, by The Resistance. The catalog doesn’t have {PatchWords.Listed(missing)}, so nothing says how many charts there are.";
    }

    public static IReadOnlyList<TickStep> InSteps(this StepFilesLookRecord look)
    {
        var state = look.StoppedBy != null ? TickState.Failed : look.IsOver ? TickState.Done : TickState.Running;
        return [new TickStep("Look at The Resistance’s files", state) { Note = look.StoppedBy?.AsASentence() ?? look.Nothing?.InWords() }];
    }

    public static IReadOnlyList<TickStep> InSteps(this StepChartWorkRecord work)
    {
        return Steps.Select(each => new TickStep(each.Title, StateOf(each.Step)) { Note = StateOf(each.Step) == TickState.Failed ? work.StoppedBy?.AsASentence() : Found(each.Step) }).ToArray();

        TickState StateOf(StepChartStep step) => step < work.Step || work.IsLoaded ? TickState.Done : step > work.Step ? TickState.Waiting : work.StoppedBy != null ? TickState.Failed : TickState.Running;

        string Found(StepChartStep step) => step switch
        {
            StepChartStep.Files => work.Release is { } taken ? PatchWords.Songs(taken.Songs, taken.ChartsTaken) : work.Files.NotInTheCatalog.Count == 0 ? PatchWords.Songs(work.Files.Songs, work.Files.Charts) : TroubleWords.Times(work.Files.Songs, "song"),
            StepChartStep.Analysis => $"Done on GitHub{(work.Release is { } all ? $", over all {Figure(all.Charts)} charts" : "")}",
            StepChartStep.Comparison => work.Release is { } release ? $"{Unchanged(release)}, none is missing" : "No chart is missing",
            _ => $"{work.Files.Version ?? "The update"} has its step charts, badges and skills"
        };
    }

    private static string InWords(this NoNewStepFiles nothing) => $"Nothing newer than {nothing.Than ?? "what’s taken in"}, from {Eastern.Day(nothing.Day)}";

    private static string Unchanged(ReleaseInNumbers release)
    {
        var others = release.Charts - release.New;
        return release.Unchanged == others ? $"The other {Figure(others)} charts are unchanged" : $"{Figure(release.Unchanged)} of the other {Figure(others)} charts are unchanged";
    }

    private static string Figure(int number) => number.ToString("N0", CultureInfo.InvariantCulture);
}
