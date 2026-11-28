using ScoreTracker.SharedKernel.Models;
﻿using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models
{
    public sealed class TournamentSession
    {
        public Uri? VideoUrl { get; set; }

        public Guid UsersId { get; }
        public Guid TournamentId => _configuration.Id;
        private readonly TournamentConfiguration _configuration;
        public IList<Entry> Entries { get; }

        public int CurrentScore { get; }

        public MixEnum Mix { get; set; }

        public TournamentSession(Guid userId, TournamentConfiguration configuration, MixEnum mix = MixEnum.Phoenix)
        {
            _configuration = configuration;
            Entries = new List<Entry>();
            CurrentScore = 0;
            UsersId = userId;
            Mix = mix;
        }

        public TournamentSession(Guid userId, TournamentConfiguration configuration, IEnumerable<Entry> entries,
            MixEnum mix = MixEnum.Phoenix)
        {
            _configuration = configuration;
            Entries = entries.ToList();
            CurrentScore = Entries.Sum(e => e.SessionScore);
            UsersId = userId;
            Mix = mix;
        }

        public TimeSpan CurrentRestTime =>
            TotalPlayTime >= _configuration.MaxTime ? TimeSpan.Zero : _configuration.MaxTime - TotalPlayTime;

        public TimeSpan AverageTimeBetweenCharts =>
            Entries.Count <= 1 ? _configuration.MaxTime : CurrentRestTime / Entries.Count;

        public TimeSpan AverageTimeWithAddedChart(Chart chart)
        {
            var charts = Entries.Select(e => e.Chart).Append(chart).ToArray();
            var totalPlayTime = TimeSpan.FromTicks(charts.Sum(c => c.Song.Duration.Ticks));
            var restTime = totalPlayTime >= _configuration.MaxTime
                ? TimeSpan.Zero
                : _configuration.MaxTime - totalPlayTime;

            return charts.Length <= 1 ? _configuration.MaxTime : restTime / charts.Length;
        }

        public int TotalScore => Entries.Sum(c => c.SessionScore);

        public TimeSpan TotalPlayTime =>
            TimeSpan.FromTicks(Entries.Select(e => e.Chart).Sum(c => c.Song.Duration.Ticks));

        public bool CanAdd(Chart chart)
        {
            if (_configuration.Scoring.GetScorelessScore(chart) == 0) return false;
            if (Replays(chart)) return true;
            return TotalPlayTime < _configuration.MaxTime;
        }

        private Entry? Held(Chart chart)
        {
            return _configuration.AllowRepeats ? null : Entries.FirstOrDefault(e => IsSameChart(e.Chart, chart));
        }

        private bool Replays(Chart chart) => Held(chart) != null;

        private static bool IsSameChart(Chart a, Chart b)
        {
            return a.Level == b.Level && a.Type == b.Type && a.Song.Name == b.Song.Name;
        }

        public void Swap(Entry oldEntry, PhoenixScore score, PhoenixPlate plate, bool isBroken,
            DateTimeOffset? playedAt = null)
        {
            var index = Entries.IndexOf(oldEntry);
            if (index == -1) return;

            var basePoints = _configuration.Scoring.GetScore(oldEntry.Chart, score, plate, isBroken, false);
            var withBonus = _configuration.Scoring.GetScore(oldEntry.Chart, score, plate, isBroken);
            Entries[index] = oldEntry with
            {
                Score = score, Plate = plate, IsBroken = isBroken,
                SessionScore = (int)withBonus,
                BonusPoints = (int)(withBonus - basePoints),
                PlayedAt = playedAt ?? oldEntry.PlayedAt
            };
        }

        public void Remove(Entry entry)
        {
            Entries.Remove(entry);
        }

        public AddOutcome Add(Chart chart, PhoenixScore score, PhoenixPlate plate, bool isBroken,
            DateTimeOffset? playedAt = null)
        {
            if (!CanAdd(chart))
            {
                throw new ArgumentException($"{chart.Song.Name} {chart.DifficultyString} is invalid for this session");
            }

            var held = Held(chart);
            if (held != null)
            {
                if (score <= held.Score) return AddOutcome.KeptExisting;

                Swap(held, score, plate, isBroken, playedAt);
                return AddOutcome.Replaced;
            }

            var basePoints = _configuration.Scoring.GetScore(chart, score, plate, isBroken, false);
            var withBonus = _configuration.Scoring.GetScore(chart, score, plate, isBroken);
            Entries.Add(
                new Entry(chart, score, plate, isBroken,
                    (int)withBonus, (int)(withBonus - basePoints), playedAt));
            return AddOutcome.Added;
        }

        public enum AddOutcome
        {
            Added,

            Replaced,

            KeptExisting
        }

        public sealed record Entry(Chart Chart, PhoenixScore Score, PhoenixPlate Plate, bool IsBroken,
            int SessionScore, int BonusPoints, DateTimeOffset? PlayedAt = null)
        {
        }
    }
}