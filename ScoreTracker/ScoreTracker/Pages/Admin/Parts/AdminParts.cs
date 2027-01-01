using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Components;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Messages;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.Seasons.Contracts.Messages;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public static class AdminParts
{
    public const string ReadsTheBoards = "start-phoenix2-leaderboard-import";
    public const string OpensTheSeason = "roll-season";
    public const string LoadsStepCharts = "load-step-chart-release";
    public const string WorksStepChartsOut = "Work out step charts";
    public const string TheDatabase = "/Admin/Site/database";

    private const string AtOnce = "At once";
    private const string Seconds = "Seconds";
    private const string Minutes = "Minutes";
    private const string Discord = "Discord";
    private const string No = "Can’t be undone";
    private const string Yes = "Can be undone";
    private const string Safe = "Safe to press again";
    private const string AsksForDiscord = "It posts to Discord, and it can’t be undone.";
    private const string AsksForMoney = "It costs money, under the ceiling.";
    private const string AsksForGood = "It can’t be undone.";

    public static readonly AdminButton WeeklyHighlights = new("official-highlights", "Work the weekly highlights out again", "Rebuild weekly highlights", "Works out every week’s highlights and records again", "When their rules change", new(Minutes, Undo: No))
    {
        Word = "Work out", Mixes = [MixEnum.Phoenix2, MixEnum.Phoenix], OnEachMix = ("Rebuild weekly highlights, {0}", "Work {0}’s weekly highlights out again"), Sends = mix => new RebuildWeeklyHighlightsCommand(mix), Asks = AsksForGood
    };

    public static readonly AdminPart Imports = new("Imports", "Imports", IconName.Upload, "Scores coming in, deep scans")
    {
        Jobs =
        [
            new("flush-overdue-score-batches", "Stuck scores", "Announces scores that were saved and never announced", "*/5 * * * *", r => r.PublishFlushOverdueScoreBatches())
            {
                Facts = new(Seconds, "what was missed", Again: Safe), Asks = "It posts what was missed, to Discord and to tools.", OldNames = ["Flush Stuck Score Batches"],
                WhenItCrashes = "Scores whose announcement got lost wait for the next run. They are saved, and every other import announces itself."
            },
            new("count-scores", "Score count", "Counts every score, and the plays of the last 30 days, for the front page", "10 */6 * * *", r => r.PublishCountScores()),
            new("reset-deep-scans", "Deep scans", "Gives everybody their monthly deep scans back", "0 0 1 * *", r => r.PublishResetDeepScans())
            {
                Facts = new(Undo: No), Asks = "It gives everybody this month’s deep scans again, which can’t be undone.",
                WhenItCrashes = "Players who used last month’s deep scans up have none until a run works. Imports go on."
            }
        ],
        OneLastPress =
        [
            new("backfill-max-combos", "Backfill max combos", "Backfill max combos", "Works out the max combos that are missing on old scores", "Once more", new("10 to 25 min", Again: Safe))
                { Word = "Press it", Sends = _ => new BackfillMaxCombosCommand() },
            new("backfill-stage-breaks", "Backfill stage break causes", "Backfill stage break causes", "Works out again what ended every stage break", "Once, if you never have", new(Minutes, Again: Safe))
                { Word = "Press it", Sends = _ => new BackfillStageBreakCausesCommand() }
        ],
        Buttons =
        [
            new("score-batches", "Scores waiting to be announced", "Open score batches", "Shows the scores waiting to be announced, as raw text", "When somebody says their scores never showed up", new())
                { Opens = "/api/admin/scoreBatches" }
        ]
    };

    public static readonly AdminPart Boards = new("Boards", "Official boards", IconName.OfficialPlace, "Sunday’s read, tags, missing charts")
    {
        Jobs =
        [
            new(ReadsTheBoards, "Official boards", "Reads every official Phoenix 2 board. Takes most of an hour", "30 16 * * 0", r => r.PublishStartPhoenix2LeaderboardImport())
            {
                Facts = new("Most of an hour", Discord, Undo: No), Asks = AsksForDiscord, OldNames = ["Run import now"],
                WhenItCrashes = "The official boards and their highlights stay as they were at the last read. No page breaks."
            },
            new("finish-supplemented-roll-up", "PIU Scores players on the official boards", "Finishes adding PIU Scores players when the import didn’t", "50 * * * *", r => r.PublishFinishSupplementedRollUp())
            {
                Facts = new("Up to 15 min", Again: Safe), OldNames = ["Roll up supplemented leaderboards"],
                WhenItCrashes = "The latest official week shows without PIU Scores players until a run works."
            }
        ],
        Buttons =
        [
            new("renames", "Settle who changed their tag", "Accept - merge history, Dismiss", "Says whether a tag that left the boards is the same player under a new name", "When some are waiting", new("A minute or two", Undo: No))
                { Opens = "/Admin/OfficialLeaderboards" },
            new("missing-charts", "Tick off charts the import couldn’t find", "Resolve", "Ticks off a chart the import couldn’t find, once you’ve added it", "After adding the chart", new(AtOnce, Undo: "Comes back if it’s still missing"))
                { Opens = "/Admin/OfficialLeaderboards" },
            new("official-finish", "Finish a week that failed at the end", "Finish run", "Completes a week that was read and then failed at its last step", "When a run says so", new(Minutes, Discord, Undo: No))
                { Opens = "/Admin/OfficialLeaderboards" },
            WeeklyHighlights
        ],
        Pages = [new("Official Leaderboards", "/Admin/OfficialLeaderboards", "The weekly import: its runs, charts it couldn’t find, players who changed their tag")]
    };

    public static readonly AdminPart Charts = new("Charts", "Charts", IconName.Charts, "New songs, videos, PIU Center")
    {
        Jobs =
        [
            new("crawl-piucenter", "PIU Center", "Reads new chart analysis from PIU Center", "0 6 * * 1", r => r.PublishCrawlPiuCenter())
                { Facts = new("Seconds, or 75 min for a new release", Again: Safe), OldNames = ["Run PIU Center Crawl"], WhenItCrashes = "Chart analysis, badges and skills stay as they were at the last read. No page breaks." },
            new(LoadsStepCharts, "Step chart releases", "Loads a new release of step charts from GitHub", "20 * * * *", r => r.PublishFindStepChartRelease())
            {
                Facts = new("Seconds, or some minutes for a new release", Again: Safe),
                WhenItCrashes = "Step charts, badges and skills stay as they were. If it broke off while it was loading, some charts have the new ones already, and the next run does them all."
            }
        ],
        NewPatch = new("new-patch", "Look for a new patch", "Look for a new patch", "Reads PIUGAME’s notices and says whether an update of Phoenix 2 is out. It adds nothing", "When an update may be out", new(AtOnce, Again: Safe))
            { Word = "Look for the next one", Sends = _ => new LookForPatchCommand() },
        BringIn = new("bring-in", "Bring in a new patch", "Bring in a new patch", "Adds an update’s songs, charts, videos, Korean names and jackets, and leaves what doesn’t agree for you", "When an update is out", new("Some minutes", CostsMoney: true, Undo: No, Again: Safe))
            { Word = "Bring in" },
        StepFiles = new("step-files", "Look for step files", "Look for step files", "Compares the public collection of step files with the site’s own repository, and says which songs are new. It changes nothing", "Two to three weeks after an update", new(AtOnce, Again: Safe))
            { Word = "Look for step files", Sends = _ => new LookForStepFilesCommand() },
        WorkOut = new("step-charts", "Work out step charts", WorksStepChartsOut, "Takes the new step files in, works every step chart out on GitHub and loads the result", "When new step files are there", new("About an hour", Again: Safe))
            { Word = "Work them out", Sends = _ => new WorkOutStepChartsCommand() },
        Buttons =
        [
            new("bulk-add", "Add songs from a file", "Bulk Add Charts", "Adds a patch’s new songs and charts from one file, after a preview", "When the button at the top can’t", new(Minutes, Undo: No)) { Opens = "/Admin/BulkAddCharts" },
            new("clear-cache", "Clear the chart cache", "Clear Cache", "Makes changes to charts, songs and videos show at once. By themselves they take a day, videos two weeks", "After a script that changes charts or songs", new(AtOnce, Again: Safe))
                { Word = "Clear", Sends = _ => new ClearChartCacheCommand() },
            new("chart-video", "Change a chart’s video", "Update Chart", "Sets one chart’s video and channel", "When a video is wrong or missing", new(AtOnce, Undo: "Save the old one again")) { Form = ButtonForm.ChartVideo },
            new("piucenter-upload", "Load step charts from a file", "Upload PIU Center Snapshot", "Loads a release from a zip file", "When the button at the top can’t", new(Minutes, Again: Safe)) { Opens = "/Admin/PiuCenter" },
            new("piucenter-bind", "Match PIU Center names to charts", "Bind Selected Chart", "Says which chart a PIU Center name belongs to", "When some are unmatched", new(AtOnce, Undo: No)) { Opens = "/Admin/PiuCenter" }
        ],
        Pages =
        [
            new("Bulk Add Charts", "/Admin/BulkAddCharts", "Adds a patch’s new songs and charts from one file"), new("PIU Center", "/Admin/PiuCenter", "Chart analysis from PIU Center: load it, match its names")
        ]
    };

    public static readonly AdminPart Ratings = new("Ratings", "Ratings", IconName.Pumbility, "PUMBILITY, seasons, leaderboards")
    {
        Jobs =
        [
            new("rollup-season-stats", "Season ratings", "Works out every player’s rating for the running season", "45 10 * * *", r => r.PublishRollupSeasonStats())
                { WhenItCrashes = "Season ratings stay as they were at the last run. Players see yesterday’s numbers, and no page breaks." },
            new(OpensTheSeason, "Season change", "Opens a new season and seals the one that ended", "15 11 * * *", r => r.PublishRollSeason())
            {
                Facts = new(Seconds, Undo: "Sealing can’t be undone"), Asks = "A season that is sealed stays sealed.", OldNames = ["Roll now"],
                WhenItCrashes = "On most days it changes nothing. At the end of a quarter, scores count for no season until a run works."
            },
            new("rebuild-leaderboards", "PIU Scores Leaderboards", "Works out every player’s numbers for the leaderboards", "20 5 * * *", r => r.PublishRebuildLeaderboards()),
            new("measure-calculator-scores", "Typical scores", "Measures what players usually score, for the score calculator", "10 3 * * *", r => r.PublishMeasureCalculatorScores())
        ],
        Buttons =
        [
            new("reprice", "Re-price ratings", "Re-price {0} ratings", "Works out every player’s PUMBILITY again", "After the formula changes", new("Minutes, 13 for Phoenix", Again: Safe))
            {
                Word = "Re-price", IsNamedAfterItsMix = true, Mixes = [MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade, MixEnum.Phoenix], Sends = mix => new RecalculateMixRatingsCommand(mix)
            },
            new("season-backfill", "Count what a new season missed", "Backfill seasons", "Opens every season since Summer 2026 and counts the plays each one missed", "When scores came in before a season was opened", new(Minutes, Undo: No))
                { Word = "Count", Sends = _ => new BackfillSeasonsCommand(), Asks = AsksForGood }
        ],
        Pages = [new("Seasons", "/Admin/Seasons", "Each season, running or sealed")]
    };

    public static readonly AdminPart TierLists = new("TierLists", "Tier lists", IconName.TierLists, "Every list, chart levels, Hardmode")
    {
        Jobs =
        [
            new("process-pass-tier-list", "Pass tier lists", "Rebuilds the Pass and PG tier lists on four mixes", "30 9 * * *", r => r.PublishProcessPassTierList()) { WhenItCrashes = "The Pass and PG tier lists stay as they were. No page breaks." },
            new("process-scores-tier-list", "Score tier lists", "Rebuilds the Score tier lists: Phoenix, Phoenix 2, Rise", "0 7 * * *", r => r.PublishProcessScoresTiersList()) { WhenItCrashes = "The Score tier lists stay as they were. No page breaks." },
            new("process-pumbility-tier-list", "PUMBILITY tier lists", "Rebuilds the PUMBILITY tier lists and the average top 50", "30 10 * * *", r => r.PublishProcessPumbilityTierList())
                { Facts = new("A few minutes", Again: "One press at a time"), OldNames = ["Rebuild {mix} PUMBILITY tier lists"] },
            new("calculate-scoring-difficulty", "Scoring levels", "Estimates how hard each chart is to score well on", "0 8 * * *", r => r.PublishCalculateScoringDifficulty()),
            new("calculate-chart-letter-difficulties", "Difficulty by grade", "Ranks charts by how hard each grade is to reach", "0 10 * * *", r => r.PublishCalculateChartLetterDifficulties()) { WhenItCrashes = "Difficulty by grade stays as it was. No page breaks." },
            new("rebuild-chart-pumbility-presence", "Top 50 presence", "Counts which charts sit in players’ top 50s", "30 12 * * *", r => r.PublishRebuildChartPresence()),
            new("recalculate-chart-similarity", "Charts like this", "Works out which charts are alike", "0 12 * * *", r => r.PublishRecalculateChartSimilarity()),
            new("rebuild-hardmode-charts", "Hardmode charts", "Picks the week’s Hardmode charts and prices everybody against them", "0 18 * * 0", r => r.PublishRebuildHardmodeCharts())
                { Facts = new("A few minutes", Again: Safe), OldNames = ["Rebuild Hardmode charts"] }
        ]
    };

    public static readonly AdminPart Events = new("Events", "Events", IconName.WeeklyCharts, "Weekly, Daily Step, the quarter’s MoM")
    {
        Jobs =
        [
            new("update-weekly-charts", "Weekly Charts", "Closes the week and draws new charts, on Mondays", "0 5 * * *", r => r.PublishUpdateWeeklyCharts())
                { Facts = new("A minute", Discord, Undo: No), Asks = AsksForDiscord, OldNames = ["Process Weekly Charts"], WhenItCrashes = "On a Monday the old week stays open until a run works. On any other day nothing changes." },
            new("rotate-daily-step", "Daily Step", "Closes the day and draws the next chart", "0 5 * * *", r => r.PublishRotateDailyStep())
                { Facts = new(Posts: Discord, Undo: No), Asks = AsksForDiscord, WhenItCrashes = "Yesterday’s chart stays up until a run works." },
            new("try-schedule-mom", "March of Murlocs", "Sets up the quarter’s March of Murlocs", "0 11 * * *", r => r.PublishTryScheduleMoM())
        ]
    };

    public static readonly AdminPart Tools = new("Tools", "Tools", IconName.CommunityTools, "Approvals, deliveries, the API")
    {
        Jobs =
        [
            new("retry-webhook-deliveries", "Retry deliveries", "Sends tools again what they didn’t take", "*/5 * * * *", r => r.PublishRetryDueWebhookDeliveries())
                { Facts = new(Posts: "tools’ servers"), Asks = "It sends to tools’ servers.", WhenItCrashes = "What a tool didn’t take waits for the next run. First tries go on." },
            new("prune-webhook-deliveries", "Old deliveries", "Throws away what tools were sent more than two weeks ago", "0 8 * * *", r => r.PublishPruneWebhookDeliveries()) { WhenItCrashes = "Old deliveries stay a day longer. Nobody notices." }
        ],
        Buttons =
        [
            new("tool-approve", "Approve or turn down a tool", "Approve, Reject", "Lets a tool into the public directory, or says why not", "When a maker asks", new(AtOnce, Undo: Yes)) { Opens = "/Admin/CommunityTools" },
            new("tool-ban", "Ban a maker", "Ban maker, Lift ban", "Stops all of a maker’s tools from reading players", "When a maker breaks the rules", new(AtOnce, Undo: Yes)) { Opens = "/Admin/CommunityTools" }
        ],
        Pages = [new("Community Tools", "/Admin/CommunityTools", "Tools waiting for approval, every tool, banned makers")]
    };

    public static readonly AdminPart DiscordPart = new("Discord", "Discord", IconName.Discord, "The bot, title roles, session cards")
    {
        Jobs =
        [
            new("sweep-discord-roles", "Discord roles", "Puts players’ title roles right in every linked server", "40 4 * * *", r => r.PublishSweepDiscordRoles()) { WhenItCrashes = "Title roles that went wrong stay wrong until a run works. A new title still gets its role." },
            new("check-discord-gateway", "Discord bot watch", "Restarts the bot when it’s been offline for 5 minutes", "*/2 * * * *", r => r.PublishCheckDiscordGateway()) { WhenItCrashes = "A bot that went offline stays so until a run works." }
        ]
    };

    public static readonly AdminPart Players = new("Players", "Players", IconName.Communities, "Locks, comments, translations")
    {
        Jobs =
        [
            new("process-account-purges", "Account deletions", "Deletes the accounts whose waiting time is over", "30 11 * * *", r => r.PublishProcessAccountPurges())
            {
                Facts = new(Undo: No), Asks = "It deletes the accounts whose waiting time is over, which can’t be undone.",
                WhenItCrashes = "Accounts whose waiting time is over aren’t deleted yet. They stay hidden, and the next run takes them."
            },
            new("submit-translation-batches", "Send translations", "Sends new comments to be translated. Costs money, under a ceiling", "0 9 * * *", r => r.PublishSubmitTranslationBatches())
                { Facts = new(Minutes, CostsMoney: true, Undo: No), Asks = AsksForMoney, OldNames = ["Drain now"], WhenItCrashes = "New comments stay untranslated until a run works." },
            new("collect-translation-batches", "Fetch translations", "Brings back finished translations", "30 * * * *", r => r.PublishCollectTranslationBatches())
                { Facts = new(Minutes, CostsMoney: true, Undo: No), Asks = AsksForMoney, OldNames = ["Drain now"], WhenItCrashes = "Finished translations wait until a run works." },
            new("purge-player-highlights", "Old highlights", "Deletes feed highlights older than 30 days", "0 9 * * 0", r => r.PublishPurgePlayerHighlights()) { WhenItCrashes = "Old highlights stay a week longer. Nobody notices." }
        ],
        Buttons =
        [
            new("comments", "Answer reported comments", "Remove, Dismiss", "Remove takes a reported comment down. Dismiss closes the report and leaves the comment", "When something was reported", new(AtOnce, Undo: No)) { Opens = "/Admin/Comments" },
            new("lock", "Lock or unlock a player", "Lock User, Unlock User", "Sets somebody’s name to their game tag, stops renames and comments, signs them out", "When a name or a comment is out of line", new(AtOnce, Undo: "Unlocking doesn’t bring the old name back")) { Form = ButtonForm.PlayerLock },
            new("translate-retry", "Try failed translations again", "Retry failed", "Tries failed translations again", "When some failed", new(Minutes, CostsMoney: true, Undo: No)) { Opens = "/Admin/Translations" },
            new("translate-all", "Translate everything again", "Re-translate everything", "Translates every comment again, and says how much it costs first", "After a new model or new instructions", new("Hours", CostsMoney: true, Undo: No)) { Opens = "/Admin/Translations" },
            new("cycle-keys", "Make every saved PIUGAME password useless", "Cycle all credential keys", "Makes every saved PIUGAME password useless. Everybody types theirs again at their next import", "If passwords may have leaked", new(AtOnce, Undo: No))
                { Word = "Wipe them", IsDangerous = true, Sends = _ => new CycleAllImportCredentialKeysCommand(), Asks = "Everybody types their password again at their next import. It can’t be undone." }
        ],
        Pages = [new("Reported comments", "/Admin/Comments", "What players reported"), new("Translations", "/Admin/Translations", "The queue, what failed, what it cost")]
    };

    public static readonly AdminPart Site = new("Site", "The site", IconName.Server, "Every job, the server, the database, toggles")
    {
        Buttons =
        [
            new("toggles", "Turn a feature on or off", "Dark, Semi-Dark, Live", "Decides who sees an unfinished feature: nobody, only you, or everybody", "When something is ready", new(AtOnce, Undo: Yes)) { Opens = "/Admin/Toggles" },
            new("hangfire", "Job dashboard", "The job dashboard", "Runs any scheduled job at once. Says only that a job was handed over, never that it worked", null, new()) { Opens = "/hangfire" }
        ],
        Pages = [new("Toggles", "/Admin/Toggles", "Who sees which unfinished feature"), new("Job dashboard", "/hangfire", "Every scheduled job. A page of its own look, from Hangfire")]
    };

    public static readonly IReadOnlyList<(string Name, AdminPart[] Parts)> Columns =
    [
        ("What comes in", [Imports, Boards, Charts]), ("What’s made of it", [Ratings, TierLists, Events]), ("Who gets it", [Tools, DiscordPart, Players])
    ];

    public static readonly IReadOnlyList<AdminPart> All = Columns.SelectMany(column => column.Parts).Append(Site).ToArray();

    public static readonly IReadOnlyList<GoneButton> Gone =
    [
        new("Rebuild Latest Sessions", "Gone. It announced every player’s last session again. New scores announce themselves", Imports.Id),
        new("Backfill Highlights", "Gone. It copied big wins from a table that’s empty now", Players.Id),
        new("Rebuild {mix} Speed tier list", "Gone. Every PIU Center run rebuilds it", TierLists.Id),
        new("Reprocess step files", "Gone. Loading a PIU Center release does the same", Charts.Id),
        new("Refresh popularity", "Gone. Sunday’s read does it, and this one deleted the old ranking first", Boards.Id)
    ];

    private static readonly IReadOnlyDictionary<string, RunsIn> Runs = All.SelectMany(part =>
            part.Jobs.Select(job => new RunsIn(job.Id, job.Name, part, $"{part.Href}/{job.Id}") { Job = job })
                .Concat(part.Presses.SelectMany(button => button.RunNames.Select(name => button.Mixes.Where(mix => button.NameOfItsRun(mix) == name).Select(mix => (MixEnum?)mix).FirstOrDefault() is { } mix
                    ? new RunsIn(name, button.NameOn(mix), part, part.HrefOf(button, mix)) { Button = button, Mix = mix }
                    : new RunsIn(name, button.Name, part, part.HrefOf(button)) { Button = button }))))
        .ToDictionary(run => run.RunName);

    public static AdminPart? Of(string? id) => All.FirstOrDefault(part => part.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public static AdminJob? JobOf(this AdminPart part, string? id) => part.Jobs.FirstOrDefault(job => job.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public static RunsIn? WhereItRuns(string runName) => Runs.GetValueOrDefault(runName);

    public static AdminPart? Behind(string path) => All.FirstOrDefault(part => part.Pages.Any(page => page.Href.Equals(path, StringComparison.OrdinalIgnoreCase)));

    public static bool IsAPage(string path)
    {
        if (path.Equals(TheDatabase, StringComparison.OrdinalIgnoreCase)) return true;
        return path.Trim('/').Split('/') switch
        {
            [_] => true,
            [_, var part] => Of(part) != null || Behind(path) != null,
            [_, var part, var job] => Of(part)?.JobOf(job) != null,
            _ => false
        };
    }
}

public sealed record RunsIn(string RunName, string Name, AdminPart Part, string Href)
{
    public AdminJob? Job { get; init; }

    public AdminButton? Button { get; init; }

    public MixEnum? Mix { get; init; }

    public string Id => Job?.Id ?? (Mix == null ? Button!.Id : $"{Button!.Id}-{Mix}");

    public WorkFacts? Facts => Job != null ? Job.Facts : Button!.Facts;

    public object? Message => Job != null ? Job.Press.Message : Button!.Mixes.Count == 0 || Mix != null ? Button.Sends?.Invoke(Mix ?? default) : null;

    public string WhereItIsPressed => Button?.Opens ?? Href;

    public string? Asks => Job != null ? Job.Asks : Button!.Asks;

    public string Question => Job != null ? $"Run {Name} now?" : $"{Name}?";

    public string Yes => Job != null ? "Run it now" : Button!.WordOn(Mix ?? default);

    public string Broke(RunOutcome? how) => how == RunOutcome.CutShort ? $"{Name} was cut off by a restart" : $"{Name} crashed";
}
