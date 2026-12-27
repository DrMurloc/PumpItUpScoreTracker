using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed class PlayWords(IStringLocalizer<App> L, SessionsAnswers answers)
{
    private const int TriesWorthSaying = 5;

    private readonly SkylineWords _words = new(L, answers.Skyline);

    private string Mix => answers.Skyline.Mix.GetName();

    private string Name => answers.Player.Name;

    public string NameOf(PlayKind kind) => kind switch
    {
        PlayKind.Highlights => L["Highlights"],
        PlayKind.NewPasses => L["New Passes"],
        PlayKind.Upscores => L["Upscores"],
        PlayKind.PlayedBefore => L["Played before"],
        PlayKind.Breaks => L["Breaks"],
        _ => L["Sessions: All plays"]
    };

    public (string Words, Tone Tone) TagOf(SessionPlay play) => play.Play.Classification switch
    {
        ScoreEventClassification.NewPass => (L["New Pass"], Tone.Good),
        ScoreEventClassification.Upscore => (play.By > 0 ? L["Upscore {0}", $"+{play.By:N0}"] : L["Upscore"], Tone.Info),
        ScoreEventClassification.Break => (L["Break"], Tone.Plain),
        _ => (L["Played"], Tone.Plain)
    };

    public string? PlaceInFolderOf(SessionPlay play)
    {
        if (play.PlaceInFolder is not { } place || answers.IsBeingWorkedOut) return null;
        var (category, level) = (play.Chart.Type.Category(), (int)play.Chart.Level);
        return place == 1 ? L["The first {0} on {1}.", _words.NameOf(category, level), Mix] : L["{0} {1}.", Counted(place), _words.ShortNameOf(category, $"{level}")];
    }

    public string PastOf(SessionPlay play)
    {
        var (past, saysTheTry) = play switch
        {
            { Play: { Classification: ScoreEventClassification.Upscore, PreviousBest: not null } } => (WhatItBeat(play), false),
            { Play.Classification: not (ScoreEventClassification.NewPass or ScoreEventClassification.Upscore), BestSoFar: { } best } => (L["The best stays {0}", best.ToString("N0")], false),
            { HasEarlierPlays: false } => (play.Play.IsReclear ? L["First play here, passed on another mix before"] : L["First play"], false),
            { Play.Classification: ScoreEventClassification.NewPass } => (Try(play, L["On the {0} try", Counted(play.Play.PlayNumber)], day => L["On the {0} try, first tried on {1}", Counted(play.Play.PlayNumber), day]), true),
            _ => (Try(play, L["{0} try", Counted(play.Play.PlayNumber)], day => L["{0} try, first tried on {1}", Counted(play.Play.PlayNumber), day]), true)
        };
        return saysTheTry || play.Play.PlayNumber < TriesWorthSaying ? past : Sentences.Joined(Sentences.Ended(past, L), L["Attempt {0}", play.Play.PlayNumber]);
    }

    public IReadOnlyList<PlayMark> MarksOf(SessionPlay play) => Marks(play).ToArray();

    public static ScoreEntry ScoreOf(SessionPlay play) => play switch
    {
        { Play.IsStageBroken: true } => new ScoreEntry(EndOf(play)),
        { Play.Score: { } score } => new ScoreEntry(PhoenixScore.From(score), play.IsBroken ? ScoreResult.Broken : play.Plate),
        { IsBroken: true } => ScoreEntry.Broken,
        _ => ScoreEntry.Passed
    };

    public string? StandingOf(SessionPlay play, PeerStanding? standing) => PeerStandingText.Standing(standing, play.Play.Score == PhoenixScore.Max, L);

    public ScoreTracker.Components.PeerStanding InTheBox(PeerStanding standing) => new(standing.PeerCount, standing.Passed, standing.Better, standing.Sources.Select(BoardOf).ToArray())
    {
        Broke = standing.Broke, PerfectGames = standing.PerfectGames, OfficialAsOf = standing.OfficialAsOf
    };

    private IEnumerable<PlayMark> Marks(SessionPlay play)
    {
        var (earned, detail, isYours) = (play.Flags, play.Detail, answers.IsYours);
        if (earned.HasFlag(HighlightFlags.PumbilityTop50))
            yield return new PlayMark(PlayMarkKind.Top50, Placed(detail?.PumbilityRank), isYours ? L["In your PUMBILITY top 50"] : L["In {0}’s PUMBILITY top 50", Name]);
        if (detail?.PumbilityGain is > 0 and var gain)
            yield return new PlayMark(PlayMarkKind.Gain, $"+{PumbilityFormat.Gain(gain)}", isYours ? L["What this play added to your PUMBILITY"] : L["What this play added to {0}’s PUMBILITY", Name]);
        if (earned.HasFlag(HighlightFlags.HardmodeTop50))
            yield return new PlayMark(PlayMarkKind.Hardmode, Placed(detail?.HardmodeRank), isYours ? L["In your Hardmode fifty"] : L["In {0}’s Hardmode fifty", Name]);
        if (detail?.HardmodeGain is > 0 and var hardGain)
            yield return new PlayMark(PlayMarkKind.HardmodeGain, $"+{PumbilityFormat.Gain(hardGain)}", isYours ? L["What this play added to your Hardmode pool"] : L["What this play added to {0}’s Hardmode pool", Name]);
        if (earned.HasFlag(HighlightFlags.FolderCompletion90)) yield return new PlayMark(PlayMarkKind.Folder, null, L["Nearly complete folder"]);
        if (play.Rates is { } rates)
            yield return new PlayMark(PlayMarkKind.Rates, rates.ToString("N1"), isYours ? L["What this score rates, against your level when the session reached it"] : L["What this score rates, against {0}’s level when the session reached it", Name]);
        if (earned.HasFlag(HighlightFlags.OfficialBoardPlacement) && detail?.OfficialPlace is { } place) yield return new PlayMark(PlayMarkKind.Official, $"~#{place:N0}", L["Estimated place on the official board"]);
        if (play.Play.IsReclear) yield return new PlayMark(PlayMarkKind.Elsewhere, L["other mix"], L["Passed in other mixes"]);
        if (play.OverPhoenix is { } over)
            yield return new PlayMark(PlayMarkKind.OverPhoenix, L["+{0} over Phoenix", over.ToString("N0")], isYours ? L["The first Phoenix 2 score to beat your Phoenix 1 best"] : L["The first Phoenix 2 score to beat {0}’s Phoenix best", Name]);
    }

    private static string? Placed(int? rank) => rank is { } place ? $"#{place}" : null;

    private string WhatItBeat(SessionPlay play)
    {
        var was = play.Play.PreviousBest!.Value.ToString("N0");
        return (play.By > 0, play.FirstPassedOn, play.WasPassedEarlierInTheSession) switch
        {
            (true, { } day, _) => L["Was {0}, first passed on {1}", was, SessionDays.Short(day)],
            (true, _, true) => L["Was {0}, first passed earlier in this session", was],
            (true, _, _) => L["Was {0}", was],
            (_, { } day, _) => L["The same score with a better plate, first passed on {0}", SessionDays.Short(day)],
            (_, _, true) => L["The same score with a better plate, first passed earlier in this session"],
            _ => L["The same score with a better plate"]
        };
    }

    private static string Try(SessionPlay play, string itself, Func<string, string> since) => play.FirstTriedOn is { } day ? since(SessionDays.Short(day)) : itself;

    private string Counted(int which)
    {
        var written = which.ToString("N0");
        return PlaceText.OrdinalSuffix(which) switch
        {
            "st" => L["Sessions: {0}st", written],
            "nd" => L["Sessions: {0}nd", written],
            "rd" => L["Sessions: {0}rd", written],
            _ => L["Sessions: {0}th", written]
        };
    }

    private static StageEnd EndOf(SessionPlay play)
    {
        var row = play.Play;
        var cause = new StageBreakCause(row.IsNonLifebarBreak, PhoenixPlateHelperMethods.TryParse(row.PassPlate), PhoenixLetterGradeHelperMethods.TryParse(row.PassGrade), row.IsWalkOff);
        var judged = row.IsWalkOff && row.JudgedNotes is { } notes ? Math.Max(1, notes - StageBreakCauseSolver.WalkOffMissFloor) : row.JudgedNotes;
        return new StageEnd(StageBreakProgress.PercentIn(judged, play.Chart.NoteCount), cause) { MaybeTheOtherPad = play.Chart.Type.Category() == ChartTypeCategory.Single };
    }

    private PeerBoard BoardOf(PeerStandingSource source)
    {
        var (group, name) = source switch
        {
            { Kind: PeerSourceKind.Rivals } => (PeerGroup.Rivals, L["Rivals"]),
            { Kind: PeerSourceKind.CompetitiveLevel } => (PeerGroup.CompetitiveLevel, L["Competitive level ±0.5"]),
            { Kind: PeerSourceKind.Pumbility } => (PeerGroup.Pumbility, L["PUMBILITY peers"]),
            { IsWorld: true } => (PeerGroup.World, source.CommunityName ?? L["Community"]),
            { IsRegional: true } => (PeerGroup.Country, source.CommunityName ?? L["Community"]),
            _ => (PeerGroup.Community, source.CommunityName ?? L["Community"].Value)
        };
        return new PeerBoard(group, name, source.Members, source.Passed, source.Better) { FromOfficialBoards = source.FromOfficialBoard };
    }
}
