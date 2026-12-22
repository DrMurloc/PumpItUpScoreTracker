using System.Globalization;
using MassTransit;
using MediatR;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.OfficialMirror.Application
{
    internal sealed class OfficialDigestFeedSaga : IConsumer<OfficialSnapshotSealedEvent>
    {
        private const string SiteBase = "https://piuscores.arroweclip.se";

        private const int MaxWorldFirsts = 6;

        private readonly IBotClient _bot;
        private readonly IChartRepository _charts;
        private readonly IDiscordFeedReader _feeds;
        private readonly ILocalizedTextAccessor _localizer;
        private readonly IMediator _mediator;

        public OfficialDigestFeedSaga(IBotClient bot, IChartRepository charts, IDiscordFeedReader feeds,
            IMediator mediator, ILocalizedTextAccessor localizer)
        {
            _bot = bot;
            _charts = charts;
            _feeds = feeds;
            _mediator = mediator;
            _localizer = localizer;
        }

        public async Task Consume(ConsumeContext<OfficialSnapshotSealedEvent> context)
        {
            var msg = context.Message;
            if (msg.IsBaseline) return;
            var ct = context.CancellationToken;

            var channels = await _feeds.GetSubscribedChannels(DiscordFeedKinds.OfficialLeaderboards, msg.Mix, ct);
            if (channels.Count == 0) return;

            var highlights = await _mediator.Send(new GetWeeklyHighlightsQuery(msg.Mix), ct);
            if (highlights == null) return;
            var charts = (await _charts.GetCharts(msg.Mix, cancellationToken: ct)).ToDictionary(c => c.Id);

            foreach (var group in channels.GroupBy(c => c.Culture))
            {
                var card = DigestCard(msg.Mix, highlights, charts, group.Key);
                if (card == null) return;
                await _bot.SendRichMessages(new[] { card }, group.Select(c => c.ChannelId).ToArray(), ct);
            }
        }

        private RichBotMessage? DigestCard(MixEnum mix, WeeklyHighlightsRecord highlights,
            IReadOnlyDictionary<Guid, Chart> charts, string? culture)
        {
            var blocks = new List<IRichBotBlock>();

            var highestFirst = HighestFirst(highlights);
            var marqueeChart = highestFirst?.ChartId != null &&
                               charts.TryGetValue(highestFirst.ChartId.Value, out var found)
                ? found
                : null;

            void AddSection(string lead, IEnumerable<string> lines)
            {
                if (blocks.Count > 0) blocks.Add(new RichBotDivider());
                blocks.Add(Section(lead, lines));
            }

            var pulse = highlights.Pulse;
            if (pulse != null)
                AddSection(
                    _localizer.Get(culture, "**{0}** board entries · **{1}** players active · **{2}** debuts",
                        Count(pulse.NewEntries + pulse.UpscoredEntries, culture),
                        Count(pulse.PlayersActive, culture), Count(pulse.DebutCount, culture)),
                    new[]
                    {
                        "-# " + _localizer.Get(culture, "{0} new · {1} upscored",
                            Count(pulse.NewEntries, culture), Count(pulse.UpscoredEntries, culture))
                    });

            if (highlights.Gainers?.FirstOrDefault() is { } gainer)
                AddSection($"📈 **{_localizer.Get(culture, "Biggest PUMBILITY gain")}**", new[]
                {
                    _localizer.Get(culture, "{0} **+{1}** to {2} · #{3} → **#{4}**",
                        PlayerLink(gainer.Player),
                        (gainer.NewPumbility - gainer.PreviousPumbility).ToString("N2", FormatCulture(culture)),
                        gainer.NewPumbility.ToString("N2", FormatCulture(culture)),
                        gainer.PreviousRank, gainer.NewRank)
                });

            if (highlights.BoardsClimbed.FirstOrDefault() is { } climber)
            {
                var line = _localizer.Get(culture, "{0} **+{1} places** across {2} chart boards",
                    PlayerLink(climber.Player), Count(climber.NetPlacesGained, culture),
                    Count(climber.BoardsClimbed, culture));
                if (climber.NewBoards is { } fresh)
                    line += " · " + _localizer.Get(culture, "{0} new", Count(fresh, culture));
                AddSection($"🧗 **{_localizer.Get(culture, "Biggest board climber")}**", new[] { line });
            }

            var floors = highlights.Floors ?? Array.Empty<OfficialFloorMarkRecord>();
            if (floors.Count > 0)
            {
                var scoring = ScoringConfiguration.PumbilityScoring(mix, false);

                int? LevelFor(decimal value) => CutlineCalculator.LevelFor(scoring, ChartType.Single,
                    PhoenixLetterGrade.AAA, value);

                AddSection(
                    $"🎟 **{_localizer.Get(culture, "What holds the rungs")}** — " +
                    _localizer.Get(culture, "50× AAA on singles"),
                    floors.Select(f =>
                    {
                        var now = LevelFor(f.Value);
                        var was = f.PreviousValue == null ? null : LevelFor(f.PreviousValue.Value);
                        var level = now == null ? "—"
                            : was != null && was != now ? $"Lv.{was} → **Lv.{now}**"
                            : $"**Lv.{now}**";
                        var climb = f.PreviousValue is { } previous && f.Value > previous
                            ? $" ▲{(f.Value - previous).ToString("N0", FormatCulture(culture))}"
                            : "";
                        return $"`{"#" + f.Rank,5}` {level} · {f.Value.ToString("N2", FormatCulture(culture))}{climb}";
                    }));
            }

            if (highlights.WorldFirsts.Count > 0)
            {
                var lines = FirstsByLevel(highlights).Take(MaxWorldFirsts).Select(f =>
                {
                    var chart = f.ChartId != null && charts.TryGetValue(f.ChartId.Value, out var c) ? c : null;
                    var bubble = chart == null ? "" : $"{EmojiTokens.Difficulty(chart)} ";
                    var song = chart == null
                        ? _localizer.Get(culture, "a chart")
                        : (string)chart.Song.Name;
                    var grade = f.GradeBand == "PG"
                        ? $"#PLATE|{PhoenixPlate.PerfectGame}#"
                        : $"#LETTERGRADE|{PhoenixLetterGradeHelperMethods.TryParse(f.GradeBand)}#";
                    var folder = f.IsFolderFirst && f.ChartType != null && f.Level != null
                        ? " · " + _localizer.Get(culture, "{0} folder first",
                            $"{(f.ChartType == ChartType.Double.ToString() ? "D" : "S")}{f.Level}")
                        : "";
                    return $"{bubble}**{song}** — {_localizer.Get(culture, "World First")} {grade} — " +
                           $"{PlayerLink(f.Player)}{folder}";
                });
                AddSection($"🌍 **{_localizer.Get(culture, "World firsts")}**", lines);
            }

            if (blocks.Count == 0) return null;

            var week = highlights.PreviousSnapshotAt != null
                ? _localizer.Get(culture, "vs {0}",
                    highlights.PreviousSnapshotAt.Value.ToString("m", FormatCulture(culture)))
                : _localizer.Get(culture, "first week");
            var mixTag = mix == MixEnum.Phoenix ? "" : $"[{mix.GetName()}] ";
            var hype = Hype(pulse, highestFirst, marqueeChart, culture);
            return new RichBotMessage(
                new RichBotSection(
                    $"### {_localizer.Get(culture, "This week on the official boards")}\n-# {mixTag}{week}{hype}",
                    marqueeChart?.Song.ImagePath),
                blocks,
                $"#MIX|{mix}# {mix.GetName()} · {_localizer.Get(culture, "PIU Scores official mirror")}",
                mix.GetAccentColor(),
                new[]
                {
                    new RichBotLink(_localizer.Get(culture, "This Week"),
                        new Uri($"{SiteBase}/OfficialLeaderboards")),
                    new RichBotLink(_localizer.Get(culture, "What It Takes"),
                        new Uri($"{SiteBase}/OfficialLeaderboards/WhatItTakes"))
                });
        }

        private static RichBotText Section(string heading, IEnumerable<string> lines) =>
            new($"{heading}\n{string.Join("\n", lines)}");

        private static string PlayerLink(OfficialPlayerRecord player) =>
            $"[{OfficialPlayerNames.Human(player.Username)}]({SiteBase}/OfficialLeaderboards/Players" +
            $"?player={Uri.EscapeDataString(player.Username)})";

        private static string Count(int value, string? culture) =>
            value.ToString("N0", FormatCulture(culture));

        private static IEnumerable<OfficialGradeFirstRecord> FirstsByLevel(WeeklyHighlightsRecord highlights) =>
            highlights.WorldFirsts
                .OrderByDescending(f => f.Level ?? 0)
                .ThenByDescending(f => f.Score);

        private static OfficialGradeFirstRecord? HighestFirst(WeeklyHighlightsRecord highlights) =>
            FirstsByLevel(highlights).FirstOrDefault();

        private string Hype(WeeklyPulseRecord? pulse, OfficialGradeFirstRecord? highest, Chart? chart,
            string? culture)
        {
            if (pulse == null) return "";
            var players = Count(pulse.PlayersActive, culture);
            return " · " + (chart == null || highest == null
                ? _localizer.Get(culture, "{0} players left their mark on the chart boards.", players)
                : _localizer.Get(culture, "{0} players left their mark — and {1} fell to its first {2}.",
                    players, $"{(string)chart.Song.Name} {chart.DifficultyString}", highest.GradeBand));
        }

        private static CultureInfo FormatCulture(string? culture) =>
            CultureInfo.GetCultureInfo(SupportedCultures.Normalize(culture));
    }
}
