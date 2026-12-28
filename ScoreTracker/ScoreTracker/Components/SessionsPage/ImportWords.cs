using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record BarWords(string Title, string? Note = null, Tone Tone = Tone.Plain, bool AsksAgain = false);

public sealed class ImportWords(IStringLocalizer L, string site)
{
    public ImportWords(IStringLocalizer L, LastImport? import, PiuGameConfiguration sites) : this(L, import is { Mix: var mix } && mix.HasOfficialSite() ? new Uri(sites.BaseUrlFor(mix)).Host : "")
    {
    }

    public string Site => site;

    public BarWords Nothing => new(L["Nothing new"], L["No new scores on {0}.", site], Tone.Info);

    public BarWords AlreadyRunning => new(L["An import is already running."], null, Tone.Info);

    public BarWords LoginNotTaken => new(L["Invalid username or password."], L["{0} didn’t take the saved password.", site], Tone.Danger);

    public BarWords OutOfReach => new(L["Could not reach PIUGAME, try again later"], null, Tone.Caution);

    public string TitleOf(string? card) => card is { Length: > 0 } tag ? L["Import from the card {0}", tag] : L["Import from {0}", site];

    public BarWords TooSoon(int minutes) => new(L["Sessions: You can import again in {0} min.", minutes], null, Tone.Info);

    public BarWords NoneLeft(DateTimeOffset now) => new(L["None left, next on {0}", SessionDays.Long(NextMonthOf(now))], null, Tone.Info);

    public BarWords Found(ImportCheckCompletedEvent check) => check.Added > 0
        ? new BarWords(L["Added {0} scores PIUGAME had that were missing here.", Count(check.Added)], null, Tone.Good)
        : new BarWords(L["Nothing missing"], L["All {0} scores match {1}.", Count(check.Checked), site], Tone.Good);

    public BarWords Of(LastImport last) => last.IsRunning ? new BarWords(TitleOf(last.NextCard), Leave) : last.Run switch
    {
        null => new BarWords(L["Sessions: Import your scores"]),
        { Outcome: ImportOutcome.Completed } run => new BarWords(L["Last import {0}", L["{0}, {1}", SessionDays.WithItsWeekday(SessionDays.DayOf(run.StartedAt)), SessionDays.TimeOf(run.StartedAt)]], ScoresFrom(run.ScoreCount ?? 0, last.Card)),
        { Outcome: ImportOutcome.CredentialRejected } => Failed(ImportFailure.SignInRefused),
        { Outcome: ImportOutcome.PiuGameError } => Failed(ImportFailure.OfficialSite),
        { Outcome: ImportOutcome.PiuScoresError } => Failed(ImportFailure.PiuScores),
        _ => new BarWords(L["The last import was cut short"], L["Everything it saved is already in. Importing again picks up the rest."], Tone.Caution, AsksAgain: true)
    };

    public BarWords Failed(ImportFailure why) => why switch
    {
        ImportFailure.SignInRefused => LoginNotTaken with { AsksAgain = true },
        ImportFailure.OfficialSite => new BarWords(L["{0} stopped answering", site], L["Nothing was lost. Try again in a few minutes."], Tone.Caution, AsksAgain: true),
        ImportFailure.NoGameProfile => new BarWords(L["Your account is not associated with a game profile yet. Play a game on your account first, then try again."], null, Tone.Caution, AsksAgain: true),
        ImportFailure.NoRoomForADeepScan => new BarWords(L["Another deep scan is running — try again in a few minutes"], null, Tone.Caution),
        _ => new BarWords(L["PIU Scores hit an error finishing your last import."], L["The error is logged and your existing scores are untouched. Try again shortly."], Tone.Caution, AsksAgain: true)
    };

    public BarWords While(ImportRun run) => new(run switch
    {
        { Stage: ImportRunStage.Saving, Step: { } step } => L["{0} of {1} saved", Count(step.Saved), Count(step.Total)],
        { Stage: ImportRunStage.Counting, Step: { } step } => L["Counting your scores level by level ({0} of {1})", Count(step.Level), Count(step.Levels)],
        { Stage: ImportRunStage.Reading, Step: { IsOfEveryPage: true, Page: { } page } } => L["Reading every page of your best scores (page {0})", Count(page)],
        { Stage: ImportRunStage.Reading, Step.Page: { } page } => L["Reading page {0}", Count(page)],
        { Stage: ImportRunStage.SigningIn } => L["Signing in to {0}", site],
        _ => TitleOf(run.Card)
    }, Leave);

    public BarWords Saved(int scores) => new(scores == 1 ? L["{0} score saved", 1] : L["{0} scores saved", Count(scores)], L["Working out what they moved."]);

    public BarWords JustNow(int scores, string? card) => new(L["Last import just now"], ScoresFrom(scores, card));

    public string Spoken(BarWords words) => words.Note == null ? words.Title : Sentences.Joined(Sentences.Ended(words.Title, L), words.Note);

    private string Leave => L["You can leave this page, it runs on by itself."];

    private string ScoresFrom(int scores, string? card) => (scores, string.IsNullOrWhiteSpace(card)) switch
    {
        (1, true) => Sentences.Ended(L["{0} score", 1], L),
        (1, _) => L["{0} score from the card {1}.", 1, card!],
        (_, true) => Sentences.Ended(L["{0} scores", Count(scores)], L),
        _ => L["{0} scores from the card {1}.", Count(scores), card!]
    };

    private static DateOnly NextMonthOf(DateTimeOffset now) => new DateOnly(now.UtcDateTime.Year, now.UtcDateTime.Month, 1).AddMonths(1);

    private static string Count(int many) => many.ToString("N0");
}
