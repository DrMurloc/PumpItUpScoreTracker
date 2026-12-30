using ScoreTracker.Catalog.Contracts;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Web.Components.ChartDetails;

public sealed record ShownVideo(ChartVideoInformation? Video, Chart? Partner);

public sealed record HowHard(PassVsScoreVerdict? Verdict, BubbleGlow Glow)
{
    public TierListCategory? ToPass { get; init; }

    public TierListCategory? ToScore { get; init; }
}

public sealed class OpenedChart(Chart chart, MixEnum mix, RecordedPhoenixScore? knownScore)
{
    public Chart Chart { get; } = chart;

    public MixEnum Mix { get; } = mix;

    public RecordedPhoenixScore? KnownScore { get; private set; } = mix.UsesLegacyScoring() ? null : knownScore;

    public PeerStanding? KnownStanding { get; set; }

    public bool MayHavePlays { get; init; } = knownScore != null;

    public string? Aim { get; set; }

    public int Saves { get; private set; }

    public Answer<ShownVideo> Video { get; } = new();

    public Answer<SongLineRecord> Line { get; } = new();

    public Answer<EndedRuns> Runs { get; } = new();

    public Answer<OwnBest> Best { get; } = new();

    public Answer<BestAmongOthers> AmongOthers { get; } = new();

    public Answer<HowHard> HowHard { get; } = new();

    public Answer<bool> HasPlayed { get; } = new();

    public StatsOfAChart Stats { get; } = new();

    public Answer<IReadOnlyList<ScoreJournalEntry>> Plays { get; } = new();

    public bool KeepsRoomForTheHalves { get; private set; }

    public bool KeepsRoomForTheLine { get; private set; }

    public bool KeepsRoomForTheRuns { get; private set; }

    public bool KeepsRoomForTheGoals { get; private set; }

    public bool ShowsYours => KnownScore != null || !Video.IsOnItsWay && !Line.IsOnItsWay;

    public bool ShowsTheRest => ShowsYours && (KnownScore != null || !Best.IsOnItsWay) && !HowHard.IsOnItsWay;

    public bool ShowsTheTabs => ShowsTheRest && !HasPlayed.IsOnItsWay;

    public bool MayHaveSteps { get; } = mix.HasOfficialSite() && chart.Type.Category() != ChartTypeCategory.CoOp;

    public bool HasSteps => Line.Value != null || Line.IsOnItsWay && MayHaveSteps;

    public bool HasPlays => HasPlayed.Value || HasPlayed.IsOnItsWay && MayHavePlays;

    public RecordedPhoenixScore? BestInPoints => Best.IsHere ? Best.Value?.InPoints : KnownScore;

    public void Keep(OwnBest? best, BestAmongOthers? among)
    {
        Saves++;
        if (best != null && best != Best.Value) HasPlayed.Put(true);
        (KnownScore, KnownStanding) = (best?.InPoints, null);
        if (best == null) Best.Fail();
        else Best.Put(best);
        if (among == null) AmongOthers.Fail();
        else AmongOthers.Put(among);
    }

    public void Draw()
    {
        KeepsRoomForTheHalves |= KnownScore != null && Video.IsOnItsWay;
        KeepsRoomForTheLine |= KnownScore != null && Line.IsOnItsWay;
        KeepsRoomForTheRuns |= Runs.IsOnItsWay;
        KeepsRoomForTheGoals |= AmongOthers.IsOnItsWay;
    }
}
