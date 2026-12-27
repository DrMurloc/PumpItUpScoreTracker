using ScoreTracker.Domain.Records;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain;

internal sealed class ScoreBook(RecapEdition edition,
    IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> charts, Func<Guid, bool> isNew)
{
    private const int LowestRealPass = 100_000;

    private readonly Dictionary<Guid, Page> _pages = new();

    public void Add(ScoreJournalEntry play)
    {
        if (!Counts(play.UserId, play.OccurredAt, play.Source)) return;

        int? score = play.Score;
        if (!charts[play.Mix].TryGetValue(play.ChartId, out var chart)) return;
        if (IsATypingMistake(play.IsBroken, score))
        {
            PageOf(play.UserId).On(play.Mix).HasAPassTooLowToBeReal = true;
            return;
        }

        var page = PageOf(play.UserId);
        page.On(play.Mix).Plays.Add(new RecapPlay(chart, play.OccurredAt, play.HasADate, score, play.Plate,
            play.IsBroken, play.IsStageBroken, play.Cause.IsWalkOff, play.Cause.IsNonLifebarBreak, play.Judgements)
        {
            IsFromAnImport = play.Source == ScoreJournalEntry.OfficialImportSource,
            StoppedForGrade = play.Cause.PassGrade,
            StoppedForPlate = play.Cause.PassPlate
        });
        page.HasAScoreInTheTime |= play.HasADate || score != null;
        if (!play.IsBroken) page.On(play.Mix).Pass(new PassedChart(chart, score, play.Plate));
    }

    public void Add(KeptRecord record)
    {
        if (!charts.TryGetValue(record.Mix, out var onMix))
        {
            PageOf(record.UserId).OlderMixes.Add(record);
            return;
        }

        if (!onMix.TryGetValue(record.ChartId, out var chart)) return;
        if (IsATypingMistake(record.IsBroken, record.Score))
        {
            PageOf(record.UserId).On(record.Mix).HasAPassTooLowToBeReal = true;
            return;
        }

        var page = PageOf(record.UserId);
        page.HasAScoreInTheTime |= record.Score != null && record.RecordedAt >= edition.From
            && Counts(record.UserId, record.RecordedAt, record.Source);
        if (record.IsBroken) return;

        if (!IsFromAfterTheTime(record))
            page.On(record.Mix).Pass(new PassedChart(chart, record.Score, record.Plate));
        else if (record.Mix == MixEnum.Phoenix)
            page.BetteredOnPhoenixSince.Add(chart);
    }

    public void Add(EarlierPass pass)
    {
        if (charts[MixEnum.Phoenix].ContainsKey(pass.ChartId) && !IsATypingMistake(false, pass.BestScore))
            PageOf(pass.UserId).PassedOnPhoenixBefore[pass.ChartId] = pass.BestScore;
    }

    public IReadOnlyDictionary<Guid, PlayerScores> Read()
    {
        return _pages.ToDictionary(page => page.Key, page => page.Value.Read());
    }

    private bool Counts(Guid player, DateTimeOffset at, string? source)
    {
        return at < edition.Until || source == ScoreJournalEntry.SongListSource || isNew(player);
    }

    private bool IsFromAfterTheTime(KeptRecord record)
    {
        return !Counts(record.UserId, record.RecordedAt, record.Source)
               && (record.Mix != MixEnum.Phoenix || ScoreJournalEntry.IsOnTheOfficialSitesClock(record.RecordedAt));
    }

    private static bool IsATypingMistake(bool isBroken, int? score)
    {
        return !isBroken && score < LowestRealPass;
    }

    private Page PageOf(Guid userId)
    {
        if (!_pages.TryGetValue(userId, out var page)) _pages[userId] = page = new Page();
        return page;
    }

    private sealed class Page
    {
        private readonly Dictionary<MixEnum, MixPage> _mixes = new();

        public List<KeptRecord> OlderMixes { get; } = new();

        public Dictionary<Guid, int?> PassedOnPhoenixBefore { get; } = new();

        public List<Chart> BetteredOnPhoenixSince { get; } = new();

        public bool HasAScoreInTheTime { get; set; }

        public MixPage On(MixEnum mix)
        {
            if (!_mixes.TryGetValue(mix, out var page)) _mixes[mix] = page = new MixPage();
            return page;
        }

        public PlayerScores Read()
        {
            foreach (var chart in BetteredOnPhoenixSince.Where(chart => PassedOnPhoenixBefore.ContainsKey(chart.Id)))
                On(MixEnum.Phoenix).Pass(new PassedChart(chart, PassedOnPhoenixBefore[chart.Id], null));

            return new PlayerScores(
                _mixes.ToDictionary(m => m.Key, m => new PlayerOnMix(m.Key, m.Value.Plays, m.Value.PassedCharts)
                    { HasAPassTooLowToBeReal = m.Value.HasAPassTooLowToBeReal }),
                OlderMixes, PassedOnPhoenixBefore, HasAScoreInTheTime);
        }
    }

    private sealed class MixPage
    {
        public List<RecapPlay> Plays { get; } = new();

        public Dictionary<Guid, PassedChart> PassedCharts { get; } = new();

        public bool HasAPassTooLowToBeReal { get; set; }

        public void Pass(PassedChart pass)
        {
            if (!PassedCharts.TryGetValue(pass.Chart.Id, out var kept) || kept.BestScore == null
                || pass.BestScore > kept.BestScore)
                PassedCharts[pass.Chart.Id] = pass;
        }
    }
}
