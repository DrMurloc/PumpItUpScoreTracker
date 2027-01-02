using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Primitives;
using MudBlazor;
using ScoreTracker.Domain.Models;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Account.Settings;
using ScoreTracker.Web.Components.Leaderboards;

namespace ScoreTracker.Web.Services.Navigation;

public static class Destinations
{
    public static readonly IReadOnlyList<Destination> All = new Destination[]
    {
        new("tier-lists", "/TierLists", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Topic,
            (l, _) => new(l["Tier Lists"], l["See which charts in a folder are easy or hard"],
                l["Search words: tier-lists"]))
            { MenuOrder = 1 },
        new("tier-lists-pass-difficulty", "/TierLists?TierListType=Pass", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Topic,
            (l, _) => new(l["Pass Difficulty"], l["Charts ranked by how hard they are to pass"],
                l["Search words: tier-lists-pass-difficulty"]))
            { Under = "tier-lists", IsOn = mix => !mix.UsesLegacyScoring() },
        new("tier-lists-score-difficulty", "/TierLists?TierListType=Score", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Topic,
            (l, _) => new(l["Score Difficulty"], l["Charts ranked by how hard they are to score on"],
                l["Search words: tier-lists-score-difficulty"]))
            { Under = "tier-lists", IsOn = mix => !mix.UsesLegacyScoring() },
        new("tier-lists-pumbility-tier-list", "/TierLists?TierListType=PUMBILITY", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Star,
            (l, _) => new(l["PUMBILITY tier list"], l["Charts ranked by how many players keep them in a top 50"],
                l["Search words: tier-lists-pumbility-tier-list"]))
            { Under = "tier-lists", IsOn = mix => mix.HasPumbility() },
        new("tier-lists-pg", "/TierLists?TierListType=PG", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Topic,
            (l, _) => new(l["PG"], l["Charts ranked by how many players perfect them"],
                l["Search words: tier-lists-pg"]))
            { Under = "tier-lists", IsOn = mix => !mix.UsesLegacyScoring() },
        new("tier-lists-chabala", "/TierLists?TierListType=Chabala", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Topic,
            (l, _) => new(l["Chabala"], l["The old Chabala tier list, kept as it was"],
                l["Search words: tier-lists-chabala"]))
            { Under = "tier-lists", IsOn = mix => mix.HasChabalaTierList() },
        new("tier-lists-personalized", "/TierLists", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Topic,
            (l, _) => new(l["Personalized"], l["A folder ranked against players like you"],
                l["Search words: tier-lists-personalized"]))
            { Under = "tier-lists", IsOn = mix => mix.HasPumbility(), NeedsAccount = true },
        new("tier-lists-speed", "/TierLists", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Topic,
            (l, _) => new(l["Speed"], l["A folder sorted by how fast its charts are"],
                l["Search words: tier-lists-speed"]))
            { Under = "tier-lists", IsOn = mix => mix.HasOfficialSite() },
        new("tier-lists-personalized-breakdown", "/TierLists/{type}/{level}/Breakdown", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Topic,
            (l, _) => new(l["Personalized Breakdown"], l["Why your list differs from the community's"],
                l["Search words: tier-lists-personalized-breakdown"]))
            { Under = "tier-lists", IsOn = mix => mix.HasPumbility(), NeedsAccount = true },
        new("tier-lists-folder-stats", "/TierLists", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Topic,
            (l, _) => new(l["Folder Stats"], l["Your grades, passes and skills in one folder"],
                l["Search words: tier-lists-folder-stats"]))
            { Under = "tier-lists", NeedsAccount = true },
        new("songs", "/Songs", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.MusicNote,
            (l, _) => new(l["Songs"], l["Every song the game ever had, with its charts"],
                l["Search words: songs"]))
            { MenuOrder = 3, Beside = "charts", Toggle = FeatureToggle.EveryMix },
        new("song-artists", "/Artists", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Mic,
            (l, _) => new(l["Song Artists"], l["Who made the songs, and which ones"],
                l["Search words: song-artists"]))
            { MenuOrder = 4, Beside = "charts", Toggle = FeatureToggle.EveryMix },
        new("step-artists", "/StepArtists", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Draw,
            (l, _) => new(l["Charts: Step Artists"], l["Who made the steps, and which charts"],
                l["Search words: step-artists"]))
            { MenuOrder = 5, Beside = "charts", Toggle = FeatureToggle.EveryMix },
        new("mixes", "/Mixes", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Layers,
            (l, _) => new(l["Mixes"], l["Every version of the game, and what changed in each"],
                l["Search words: mixes"]))
            { MenuOrder = 6, Beside = "charts", Toggle = FeatureToggle.EveryMix },
        new("charts", "/Charts", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.List,
            (l, _) => new(l["Charts"], l["Search every chart and filter by level, BPM or artist"],
                l["Search words: charts"]))
            { MenuOrder = 2 },
        new("charts-to-do", "/Charts?Saved=ToDo", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Bookmark,
            (l, _) => new(l["To Do"], l["The charts you marked to play"],
                l["Search words: charts-to-do"]))
            { Under = "charts", NeedsAccount = true },
        new("charts-favorites", "/Charts?Saved=Favorites", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Favorite,
            (l, _) => new(l["Favorites"], l["The charts you put a heart on"],
                l["Search words: charts-favorites"]))
            { Under = "charts", NeedsAccount = true },
        new("charts-export-csv", "/Charts", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Download,
            (l, _) => new(l["Export CSV"], l["Download the chart list as a spreadsheet"],
                l["Search words: charts-export-csv"]))
            { Under = "charts" },
        new("official-leaderboards-popularity", "/OfficialLeaderboards/Popularity", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.TrendingUp,
            (l, _) => new(l["Popularity"], l["The most played charts and songs this month"],
                l["Search words: official-leaderboards-popularity"]))
            {
                MenuOrder = 7, Section = DestinationSection.OfficialLeaderboards,
                IsOn = mix => mix.HasOfficialBoards()
            },
        new("chart-randomizer", "/ChartRandomizer", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Casino,
            (l, _) => new(l["Chart Randomizer"], l["Draw random charts for a set or a match"],
                l["Search words: chart-randomizer"]))
            { MenuOrder = 8 },
        new("chart-randomizer-saved-settings", "/ChartRandomizer", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Casino,
            (l, _) => new(l["Saved Settings"], l["Your named settings for a draw"],
                l["Search words: chart-randomizer-saved-settings"]))
            { Under = "chart-randomizer", NeedsAccount = true, GoneWith = FeatureToggle.Randomizer },
        new("chart-randomizer-presets", "/ChartRandomizer", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Casino,
            (l, _) => new(l["Presets"], l["Your named settings for a draw"],
                l["Search words: chart-randomizer-presets"]))
            { Under = "chart-randomizer", NeedsAccount = true, Toggle = FeatureToggle.Randomizer },
        new("chart-randomizer-run-as-tournament", "/ChartRandomizer", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Casino,
            (l, _) => new(l["Run as tournament"], l["Run a bracket's draws with your staff"],
                l["Search words: chart-randomizer-run-as-tournament"]))
            { Under = "chart-randomizer", NeedsAccount = true, GoneWith = FeatureToggle.Randomizer },
        new("chart-randomizer-tournaments", "/ChartRandomizer", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Casino,
            (l, _) => new(l["Tournaments"], l["Run a bracket's draws with your staff"],
                l["Search words: chart-randomizer-tournaments"]))
            { Under = "chart-randomizer", NeedsAccount = true, Toggle = FeatureToggle.Randomizer },
        new("mix-changes", "/MixChanges", DestinationGroup.SongsAndCharts,
            Icons.Material.Filled.Compare,
            (l, _) => new(l["Mix Changes"], l["See what moved, arrived or left between two mixes"],
                l["Search words: mix-changes"]))
            { MenuOrder = 9, GoneWith = FeatureToggle.EveryMix, AlsoAt = new[] { "/MixChanges/{from}/{to}" } },
        new("pumbility", "/Pumbility", DestinationGroup.MyProgress,
            Icons.Material.Filled.Star,
            (l, _) => new(l["PUMBILITY"], l["What to play next to raise your PUMBILITY"],
                l["Search words: pumbility"]))
            { MenuOrder = 13, IsOn = mix => mix.HasPumbility(), NeedsAccount = true },
        new("pumbility-pumbility-breakdown", "/Pumbility/Breakdown", DestinationGroup.MyProgress,
            Icons.Material.Filled.Star,
            (l, _) => new(l["PUMBILITY Breakdown"], l["Your top 50 and how far your next title is"],
                l["Search words: pumbility-pumbility-breakdown"]))
            {
                MenuOrder = 14, Under = "pumbility", IsOn = mix => mix.HasPumbility(), NeedsAccount = true,
                AlsoAt = new[] { "/Pumbility/Pool" }
            },
        new("pumbility-hardmode", "/Pumbility/Hardmode", DestinationGroup.MyProgress,
            Icons.Material.Filled.LocalFireDepartment,
            (l, _) => new(l["Hardmode"], l["Your number on the charts almost nobody holds"],
                l["Search words: pumbility-hardmode"]))
            { Under = "pumbility", IsOn = mix => mix.HasHardmode(), NeedsAccount = true },
        new("hardmode-which-charts-qualify", "/Pumbility/Hardmode#qualifying", DestinationGroup.MyProgress,
            Icons.Material.Filled.LocalFireDepartment,
            (l, _) => new(l["Which charts qualify"], l["This week's Hardmode charts, folder by folder"],
                l["Search words: hardmode-which-charts-qualify"]))
            { Under = "pumbility-hardmode", IsOn = mix => mix.HasHardmode(), NeedsAccount = true },
        new("pumbility-phoenix-1", "/Pumbility/Phoenix1", DestinationGroup.MyProgress,
            Icons.Material.Filled.Star,
            (l, _) => new(l["Phoenix 1"], l["What your Phoenix 1 scores would be worth now"],
                l["Search words: pumbility-phoenix-1"]))
            { Under = "pumbility", IsOn = mix => mix.HasPhoenix1Carryover(), NeedsAccount = true },
        new("import-scores", "/UploadPhoenixScores", DestinationGroup.MyProgress,
            Icons.Material.Filled.CloudUpload,
            (l, _) => new(l["Import Scores"], l["Bring your scores in from PIUGAME or a file"],
                l["Search words: import-scores"]))
            { MenuOrder = 15, IsOn = mix => !mix.UsesLegacyScoring(), NeedsAccount = true },
        new("upload-xx-scores", "/UploadXXScores", DestinationGroup.MyProgress,
            Icons.Material.Filled.CloudUpload,
            (l, _) => new(l["Upload XX Scores"], l["Bring letter grades in from a spreadsheet"],
                l["Search words: upload-xx-scores"]))
            { MenuOrder = 16, IsOn = mix => mix.UsesLegacyScoring(), NeedsAccount = true },
        new("import-scores-score-check", "/UploadPhoenixScores", DestinationGroup.MyProgress,
            Icons.Material.Filled.CloudUpload,
            (l, _) => new(l["Score check"], l["Find scores an import missed"],
                l["Search words: import-scores-score-check"]))
            { Under = "import-scores", IsOn = mix => mix.HasOfficialSite(), NeedsAccount = true },
        new("import-scores-recent-imports", "/UploadPhoenixScores", DestinationGroup.MyProgress,
            Icons.Material.Filled.CloudUpload,
            (l, _) => new(l["Recent imports"], l["When you last imported and what it saved"],
                l["Search words: import-scores-recent-imports"]))
            { Under = "import-scores", IsOn = mix => mix.HasOfficialSite(), NeedsAccount = true },
        new("import-scores-manual-import-console-script-csv", "/UploadPhoenixScores", DestinationGroup.MyProgress,
            Icons.Material.Filled.CloudUpload,
            (l, _) => new(l["Manual import — console script + CSV"], l["Import with a script or a file, no password needed"],
                l["Search words: import-scores-manual-import-console-script-csv"]))
            { Under = "import-scores", IsOn = mix => mix.HasOfficialSite(), NeedsAccount = true },
        new("import-scores-piu-scores-watcher", "/UploadPhoenixScores", DestinationGroup.MyProgress,
            Icons.Material.Filled.CloudUpload,
            (l, _) => new(l["PIU Scores Watcher"], l["The Windows app that sends your Rise plays here"],
                l["Search words: import-scores-piu-scores-watcher"]))
            { Under = "import-scores", IsOn = mix => mix.HasScoresWatcher(), NeedsAccount = true },
        new("my-sessions", "/Player/{me}/Sessions", DestinationGroup.MyProgress,
            Icons.Material.Filled.History,
            (l, _) => new(l["My Sessions"], l["Every session you played, newest first"],
                l["Search words: my-sessions"]))
            { MenuOrder = 17, NeedsAccount = true },
        new("titles", "/Titles", DestinationGroup.MyProgress,
            Icons.Material.Filled.MilitaryTech,
            (l, _) => new(l["Titles"], l["Every title, how to earn it and who holds it"],
                l["Search words: titles"]))
            { MenuOrder = 18, IsOn = mix => TitleLadders.HasLadder(mix) },
        new("my-recap", "/Player/{me}/PhoenixRecap", DestinationGroup.MyProgress,
            Icons.Material.Filled.Celebration,
            (l, _) => new(l["My Recap"], l["Your Phoenix story, slide by slide"],
                l["Search words: my-recap"]))
            {
                MenuOrder = 19, IsOn = mix => mix.HasRecap(), NeedsAccount = true, NeedsRecap = true,
                GoneWith = FeatureToggle.Recap2026
            },
        new("my-2026-recap", "/Player/{me}/Recap/2026", DestinationGroup.MyProgress,
            Icons.Material.Filled.Celebration,
            (l, _) => new(l["My Recap"], l["2026 Recap"],
                l["Search words: my-2026-recap"]))
            { MenuOrder = 19, NeedsAccount = true, Toggle = FeatureToggle.Recap2026 },
        new("your-page", "/Player/{me}", DestinationGroup.MyProgress,
            Icons.Material.Filled.Person,
            (l, _) => new(l["Your page"], l["Your numbers, folders and places on the boards"],
                l["Search words: your-page"]))
            { NeedsAccount = true },
        new("your-page-folder-completion", "/Player/{me}", DestinationGroup.MyProgress,
            Icons.Material.Filled.Person,
            (l, _) => new(l["Folder Completion"], l["How much of each folder you have passed"],
                l["Search words: your-page-folder-completion"]))
            { Under = "your-page", NeedsAccount = true },
        new("your-page-in-numbers", "/Player/{me}", DestinationGroup.MyProgress,
            Icons.Material.Filled.Person,
            (l, _) => new(l["In Numbers"], l["Your arrows, hours and tries"],
                l["Search words: your-page-in-numbers"]))
            {
                Under = "your-page", IsOn = mix => mix.HasPumbility(), NeedsAccount = true,
                Toggle = FeatureToggle.Leaderboards
            },
        new("home", "/", DestinationGroup.MyProgress,
            Icons.Material.Filled.Home,
            (l, _) => new(l["Home"], l["Your own pages of widgets"],
                l["Search words: home"]))
            { NeedsAccount = true, AlsoAt = new[] { "/Home" } },
        new("home-suggested-charts", "/", DestinationGroup.MyProgress,
            Icons.Material.Filled.Recommend,
            (l, _) => new(l["Suggested Charts"], l["Charts picked for you: titles, pushes and gaps"],
                l["Search words: home-suggested-charts"]))
            { Under = "home", IsOn = mix => !mix.UsesLegacyScoring(), NeedsAccount = true },
        new("home-quick-record", "/", DestinationGroup.MyProgress,
            Icons.Material.Filled.EditNote,
            (l, _) => new(l["Quick Record"], l["Type in one score by hand"],
                l["Search words: home-quick-record"]))
            { Under = "home", NeedsAccount = true },
        new("weekly-charts", "/WeeklyCharts", DestinationGroup.Compete,
            Icons.Material.Filled.ViewWeek,
            (l, _) => new(l["Weekly Charts"], l["This week's charts, and today's Daily Step"],
                l["Search words: weekly-charts"]))
            { MenuOrder = 20, IsOn = mix => mix.HasWeeklyBoard() },
        new("weekly-charts-daily-step", "/WeeklyCharts#daily", DestinationGroup.Compete,
            Icons.Material.Filled.Today,
            (l, _) => new(l["Daily Step"], l["Today's chart and its board"],
                l["Search words: weekly-charts-daily-step"]))
            { Under = "weekly-charts", IsOn = mix => mix.HasWeeklyBoard() },
        new("weekly-charts-monthly-leaderboard", "/WeeklyCharts#monthly", DestinationGroup.Compete,
            Icons.Material.Filled.ViewWeek,
            (l, _) => new(l["Monthly Leaderboard"], l["This month's standings from the weekly charts"],
                l["Search words: weekly-charts-monthly-leaderboard"]))
            { Under = "weekly-charts", IsOn = mix => mix.HasWeeklyBoard() },
        new("weekly-charts-your-daily-step-history", "/WeeklyCharts#history", DestinationGroup.Compete,
            Icons.Material.Filled.ViewWeek,
            (l, _) => new(l["Your Daily Step History"], l["Your last 14 days of Daily Step"],
                l["Search words: weekly-charts-your-daily-step-history"]))
            { Under = "weekly-charts", IsOn = mix => mix.HasWeeklyBoard(), NeedsAccount = true },
        new("weekly-charts-charts-not-yet-featured", "/WeeklyCharts?pool=1", DestinationGroup.Compete,
            Icons.Material.Filled.ViewWeek,
            (l, _) => new(l["Charts not yet featured"], l["Charts a coming week can still draw"],
                l["Search words: weekly-charts-charts-not-yet-featured"]))
            { Under = "weekly-charts", IsOn = mix => mix.HasWeeklyBoard() },
        new("communities", "/Communities", DestinationGroup.Compete,
            Icons.Material.Filled.Groups,
            (l, _) => new(l["Communities"], l["Join a group and see its rankings"],
                l["Search words: communities"]))
            { MenuOrder = 21 },
        new("communities-create-community", "/Communities", DestinationGroup.Compete,
            Icons.Material.Filled.Groups,
            (l, _) => new(l["Create Community"], l["Start a group of your own"],
                l["Search words: communities-create-community"]))
            { Under = "communities", NeedsAccount = true },
        new("communities-the-piu-scores-bot", "/Communities", DestinationGroup.Compete,
            Icons.Material.Filled.Groups,
            (l, _) => new(l["The PIU Scores bot"], l["Add the bot to your Discord server"],
                l["Search words: communities-the-piu-scores-bot"]))
            { Under = "communities" },
        new("rivals", "/Rivals", DestinationGroup.Compete,
            Icons.Material.Filled.Whatshot,
            (l, _) => new(l["Rivals"], l["Pick players to measure yourself against"],
                l["Search words: rivals"]))
            { MenuOrder = 24, NeedsAccount = true, InVisitorsMenu = true },
        new("march-of-murlocs", "/MarchOfMurlocs", DestinationGroup.Compete,
            Icons.Material.Filled.Timer,
            (l, _) => new(l["March of Murlocs"], l["The stamina ladder: 1 hour 45, as many points as you can"],
                l["Search words: march-of-murlocs"]))
            { MenuOrder = 23, IsOn = mix => mix.HasMarchOfMurlocs() },
        new("march-of-murlocs-planner", "/MarchOfMurlocs/Planner", DestinationGroup.Compete,
            Icons.Material.Filled.Timer,
            (l, _) => new(l["Planner"], l["Build a March of Murlocs set from your scores"],
                l["Search words: march-of-murlocs-planner"]))
            {
                Under = "march-of-murlocs", IsOn = mix => mix.HasMarchOfMurlocs(), NeedsAccount = true,
                AlsoAt = new[] { "/MarchOfMurlocs/Planner/{board}" }
            },
        new("march-of-murlocs-how-it-works", "/MarchOfMurlocs/Rules", DestinationGroup.Compete,
            Icons.Material.Filled.Timer,
            (l, _) => new(l["How it works"], l["March of Murlocs rules, scoring and questions"],
                l["Search words: march-of-murlocs-how-it-works"]))
            { Under = "march-of-murlocs", IsOn = mix => mix.HasMarchOfMurlocs() },
        new("march-of-murlocs-past-seasons", "/MarchOfMurlocs", DestinationGroup.Compete,
            Icons.Material.Filled.Timer,
            (l, _) => new(l["Past seasons"], l["Every season so far and who won it"],
                l["Search words: march-of-murlocs-past-seasons"]))
            { Under = "march-of-murlocs", IsOn = mix => mix.HasMarchOfMurlocs() },
        new("march-of-murlocs-record-a-session", "/MarchOfMurlocs", DestinationGroup.Compete,
            Icons.Material.Filled.Timer,
            (l, _) => new(l["Record a session"], l["Enter or import a March of Murlocs session"],
                l["Search words: march-of-murlocs-record-a-session"]))
            { Under = "march-of-murlocs", IsOn = mix => mix.HasMarchOfMurlocs(), NeedsAccount = true },
        new("piu-scores-leaderboards-overview", LeaderboardsFrame.Overview, DestinationGroup.Leaderboards,
            Icons.Material.Filled.EmojiEvents,
            (l, _) => new(l["Overview"], l["Who leads each board and where you stand"],
                l["Search words: piu-scores-leaderboards-overview"]))
            {
                MenuOrder = 26, Section = DestinationSection.PiuScoresLeaderboards, IsOn = mix => mix.HasPumbility(),
                Toggle = FeatureToggle.Leaderboards
            },
        new("piu-scores-leaderboards-rankings", LeaderboardsFrame.Rankings, DestinationGroup.Leaderboards,
            Icons.Material.Filled.Leaderboard,
            (l, _) => new(l["Leaderboards: Rankings"], l["Everyone on PIU Scores by PUMBILITY and more"],
                l["Search words: piu-scores-leaderboards-rankings"]))
            {
                MenuOrder = 27, Section = DestinationSection.PiuScoresLeaderboards,
                Toggle = FeatureToggle.Leaderboards
            },
        new("rankings-completion", RankingBoards.AddressOf(LeaderboardKind.Completion), DestinationGroup.Leaderboards,
            Icons.Material.Filled.Leaderboard,
            (l, _) => new(l["Leaderboards: Completion"], l["Ranked by every chart passed, added up"],
                l["Search words: rankings-completion"]))
            {
                Under = "piu-scores-leaderboards-rankings", IsOn = mix => mix.HasBoard(LeaderboardKind.Completion),
                Toggle = FeatureToggle.Leaderboards
            },
        new("rankings-co-op", RankingBoards.AddressOf(LeaderboardKind.CoOp), DestinationGroup.Leaderboards,
            Icons.Material.Filled.Leaderboard,
            (l, _) => new(l["Co-Op"], l["Ranked by co-op scores"],
                l["Search words: rankings-co-op"]))
            {
                Under = "piu-scores-leaderboards-rankings", IsOn = mix => mix.HasBoard(LeaderboardKind.CoOp),
                Toggle = FeatureToggle.Leaderboards
            },
        new("rankings-hardmode", RankingBoards.AddressOf(LeaderboardKind.Hardmode), DestinationGroup.Leaderboards,
            Icons.Material.Filled.LocalFireDepartment,
            (l, _) => new(l["Hardmode"], l["Ranked by Hardmode number"],
                l["Search words: rankings-hardmode"]))
            {
                Under = "piu-scores-leaderboards-rankings", IsOn = mix => mix.HasBoard(LeaderboardKind.Hardmode),
                Toggle = FeatureToggle.Leaderboards
            },
        new("rankings-chart-1s", RankingBoards.AddressOf(LeaderboardKind.ChartFirsts), DestinationGroup.Leaderboards,
            Icons.Material.Filled.Leaderboard,
            (l, _) => new(l["Chart #1s"], l["Who holds the most best scores"],
                l["Search words: rankings-chart-1s"]))
            {
                Under = "piu-scores-leaderboards-rankings", IsOn = mix => mix.HasBoard(LeaderboardKind.ChartFirsts),
                Toggle = FeatureToggle.Leaderboards
            },
        new("piu-scores-leaderboards-weekly-daily", LeaderboardsFrame.Challenges, DestinationGroup.Leaderboards,
            Icons.Material.Filled.CalendarMonth,
            (l, _) => new(l["Weekly & Daily"], l["All-time totals from Weekly Charts and Daily Step"],
                l["Search words: piu-scores-leaderboards-weekly-daily"]))
            {
                MenuOrder = 28, Section = DestinationSection.PiuScoresLeaderboards,
                IsOn = mix => mix.HasWeeklyBoard(), Toggle = FeatureToggle.Leaderboards
            },
        new("piu-scores-leaderboards-by-the-numbers", LeaderboardsFrame.Numbers, DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["By the Numbers"], l["Arrows pressed, hours played and more, ranked"],
                l["Search words: piu-scores-leaderboards-by-the-numbers"]))
            {
                MenuOrder = 29, Section = DestinationSection.PiuScoresLeaderboards, IsOn = mix => mix.HasPumbility(),
                Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-arrows-pressed", NumberBoards.AddressOf(LeaderboardKind.ArrowsPressed), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["Arrows Pressed"], l["Who has pressed the most arrows"],
                l["Search words: by-the-numbers-arrows-pressed"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers",
                IsOn = mix => mix.HasBoard(LeaderboardKind.ArrowsPressed), Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-time-played", NumberBoards.AddressOf(LeaderboardKind.TimePlayed), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["Time Played"], l["Who has played the most hours"],
                l["Search words: by-the-numbers-time-played"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers",
                IsOn = mix => mix.HasBoard(LeaderboardKind.TimePlayed), Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-plays", NumberBoards.AddressOf(LeaderboardKind.Plays), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["Leaderboards: Plays"], l["Who has played the most songs"],
                l["Search words: by-the-numbers-plays"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers", IsOn = mix => mix.HasBoard(LeaderboardKind.Plays),
                Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-days-played", NumberBoards.AddressOf(LeaderboardKind.DaysPlayed), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["Days Played"], l["Who has played on the most days"],
                l["Search words: by-the-numbers-days-played"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers",
                IsOn = mix => mix.HasBoard(LeaderboardKind.DaysPlayed), Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-perfects", NumberBoards.AddressOf(LeaderboardKind.Perfects), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["Perfects"], l["Who has hit the most Perfects"],
                l["Search words: by-the-numbers-perfects"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers",
                IsOn = mix => mix.HasBoard(LeaderboardKind.Perfects), Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-longest-sss-streak", NumberBoards.AddressOf(LeaderboardKind.LongestStreak), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, mix) => new(l["Longest {0} Streak", NumberBoards.TopGradeOn(mix)], l["The longest run of plays at the top grade"],
                l["Search words: by-the-numbers-longest-sss-streak"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers",
                IsOn = mix => mix.HasBoard(LeaderboardKind.LongestStreak), Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-perfect-games", NumberBoards.AddressOf(LeaderboardKind.PerfectGames), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["Perfect Games"], l["Who has the most perfect scores"],
                l["Search words: by-the-numbers-perfect-games"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers",
                IsOn = mix => mix.HasBoard(LeaderboardKind.PerfectGames), Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-charts-passed", NumberBoards.AddressOf(LeaderboardKind.ChartsPassed), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["Charts Passed"], l["Who has passed the most charts"],
                l["Search words: by-the-numbers-charts-passed"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers",
                IsOn = mix => mix.HasBoard(LeaderboardKind.ChartsPassed), Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-full-combos", NumberBoards.AddressOf(LeaderboardKind.FullCombos), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["Full Combos"], l["Who has the most Full Combos"],
                l["Search words: by-the-numbers-full-combos"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers",
                IsOn = mix => mix.HasBoard(LeaderboardKind.FullCombos), Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-bads", NumberBoards.AddressOf(LeaderboardKind.Bads), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["Bads"], l["Who has hit the most Bads"],
                l["Search words: by-the-numbers-bads"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers", IsOn = mix => mix.HasBoard(LeaderboardKind.Bads),
                Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-misses", NumberBoards.AddressOf(LeaderboardKind.Misses), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["Misses"], l["Who has missed the most"],
                l["Search words: by-the-numbers-misses"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers", IsOn = mix => mix.HasBoard(LeaderboardKind.Misses),
                Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-rough-games", NumberBoards.AddressOf(LeaderboardKind.RoughGames), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["Rough Games"], l["Passes with more than 20 Misses"],
                l["Search words: by-the-numbers-rough-games"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers",
                IsOn = mix => mix.HasBoard(LeaderboardKind.RoughGames), Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-stage-breaks", NumberBoards.AddressOf(LeaderboardKind.StageBreaks), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["Leaderboards: Stage Breaks"], l["Who has failed the most songs"],
                l["Search words: by-the-numbers-stage-breaks"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers",
                IsOn = mix => mix.HasBoard(LeaderboardKind.StageBreaks), Toggle = FeatureToggle.Leaderboards
            },
        new("by-the-numbers-most-tries", NumberBoards.AddressOf(LeaderboardKind.MostTries), DestinationGroup.Leaderboards,
            Icons.Material.Filled.BarChart,
            (l, _) => new(l["Most Tries"], l["The most tries it took to pass one chart"],
                l["Search words: by-the-numbers-most-tries"]))
            {
                Under = "piu-scores-leaderboards-by-the-numbers",
                IsOn = mix => mix.HasBoard(LeaderboardKind.MostTries), Toggle = FeatureToggle.Leaderboards
            },
        new("piu-scores-leaderboards-how-it-s-counted", LeaderboardsFrame.HowItsCounted, DestinationGroup.Leaderboards,
            Icons.Material.Filled.Leaderboard,
            (l, _) => new(l["How It's Counted"], l["What each number counts and what it misses"],
                l["Search words: piu-scores-leaderboards-how-it-s-counted"]))
            {
                Section = DestinationSection.PiuScoresLeaderboards, IsOn = mix => mix.HasPumbility(),
                Toggle = FeatureToggle.Leaderboards
            },
        new("official-leaderboards-this-week", "/OfficialLeaderboards", DestinationGroup.Leaderboards,
            Icons.Material.Filled.ShowChart,
            (l, _) => new(l["This Week"], l["Who climbed the official boards this week"],
                l["Search words: official-leaderboards-this-week"]))
            {
                MenuOrder = 31, Section = DestinationSection.OfficialLeaderboards,
                IsOn = mix => mix.HasOfficialBoards()
            },
        new("official-leaderboards-rankings", "/OfficialLeaderboards/Rankings", DestinationGroup.Leaderboards,
            Icons.Material.Filled.Leaderboard,
            (l, _) => new(l["Rankings"], l["The official PUMBILITY ranking, refreshed weekly"],
                l["Search words: official-leaderboards-rankings"]))
            {
                MenuOrder = 32, Section = DestinationSection.OfficialLeaderboards,
                IsOn = mix => mix.HasOfficialBoards(), AlsoAt = new[] { "/PlayerRankings" }
            },
        new("official-leaderboards-players", "/OfficialLeaderboards/Players", DestinationGroup.Leaderboards,
            Icons.Material.Filled.PersonSearch,
            (l, _) => new(l["Players"], l["Look up any player on the official boards"],
                l["Search words: official-leaderboards-players"]))
            {
                MenuOrder = 33, Section = DestinationSection.OfficialLeaderboards,
                IsOn = mix => mix.HasOfficialBoards()
            },
        new("official-leaderboards-what-it-takes", "/OfficialLeaderboards/WhatItTakes", DestinationGroup.Leaderboards,
            Icons.Material.Filled.Stairs,
            (l, _) => new(l["What It Takes"], l["The levels it takes to reach each official rank"],
                l["Search words: official-leaderboards-what-it-takes"]))
            {
                MenuOrder = 34, Section = DestinationSection.OfficialLeaderboards,
                IsOn = mix => mix.HasOfficialBoards()
            },
        new("communities-world", "/Community/Leaderboard?CommunityName=World", DestinationGroup.Leaderboards,
            Icons.Material.Filled.Groups,
            (l, _) => new(l["World"], l["Everyone public on PIU Scores, ranked"],
                l["Search words: communities-world"]))
            { MenuOrder = 30, Under = "communities", GoneWith = FeatureToggle.Leaderboards },
        new("phoenix-score-calculator", "/PhoenixCalculator", DestinationGroup.Calculators,
            Icons.Material.Filled.Calculate,
            (l, _) => new(l["Phoenix Score Calculator"], l["Turn judgments into a score and a grade"],
                l["Search words: phoenix-score-calculator"]))
            {
                MenuOrder = 10, IsOn = mix => mix.HasPhoenixCalculators(),
                AlsoAt = new[] { "/PhoenixCalculator/{mix}" }
            },
        new("pumbility-calculator", "/PumbilityCalculator", DestinationGroup.Calculators,
            Icons.Material.Filled.Calculate,
            (l, _) => new(l["PUMBILITY Calculator"], l["What any score on any level is worth"],
                l["Search words: pumbility-calculator"]))
            {
                MenuOrder = 11, IsOn = mix => mix.HasPhoenixCalculators(),
                AlsoAt = new[] { "/PumbilityCalculator/{mix}" }
            },
        new("lifebar-calculator", "/LifeCalculator", DestinationGroup.Calculators,
            Icons.Material.Filled.Battery4Bar,
            (l, _) => new(l["Lifebar Calculator"], l["How many misses you can take before you fail"],
                l["Search words: lifebar-calculator"]))
            { MenuOrder = 12 },
        new("community-tools", "/CommunityTools", DestinationGroup.Community,
            Icons.Material.Filled.Extension,
            (l, _) => new(l["Community Tools"], l["Connect apps other players built on your scores"],
                l["Search words: community-tools"]))
            { MenuOrder = 35, NeedsAccount = true, InVisitorsMenu = true },
        new("community-tools-who-can-read-your-scores", "/CommunityTools", DestinationGroup.Community,
            Icons.Material.Filled.Extension,
            (l, _) => new(l["Who can read your scores"], l["See which tools read your scores and stop one"],
                l["Search words: community-tools-who-can-read-your-scores"]))
            { Under = "community-tools", NeedsAccount = true },
        new("community-tools-developers", "/Developers", DestinationGroup.Community,
            Icons.Material.Filled.Code,
            (l, _) => new(l["Developers"], l["Register your own tool and get its key"],
                l["Search words: community-tools-developers"]))
            { Under = "community-tools", NeedsAccount = true },
        new("developers-api-docs", "/swagger", DestinationGroup.Community,
            Icons.Material.Filled.Code,
            (l, _) => new(l["API docs"], l["Every call a tool can make"],
                l["Search words: developers-api-docs"]))
            { Under = "community-tools-developers" },
        new("discord", "https://discord.gg/MEYvr3bFte", DestinationGroup.Community,
            Icons.Custom.Brands.Discord,
            (l, _) => new(l["Discord"], l["Ask, report a bug or talk to other players"],
                l["Search words: discord"]))
            { MenuOrder = 36 },
        new("about", "/About", DestinationGroup.About,
            Icons.Material.Filled.Info,
            (l, _) => new(l["About"], l["Who runs the site, its source code and contact"],
                l["Search words: about"]))
            { MenuOrder = 37 },
        new("about-privacy-policy", "/Privacy", DestinationGroup.About,
            Icons.Material.Filled.PrivacyTip,
            (l, _) => new(l["Privacy Policy"], l["What the site keeps about you"],
                l["Search words: about-privacy-policy"]))
            { Under = "about" },
        new("account", "/Account", DestinationGroup.Account,
            Icons.Material.Filled.AccountCircle,
            (l, _) => new(l["Account"], l["Your name, country, language and who sees you"],
                l["Search words: account"]))
            { NeedsAccount = true },
        new("account-language", "/Account", DestinationGroup.Account,
            Icons.Material.Filled.Translate,
            (l, _) => new(l["Language"], l["Read the site in another language"],
                l["Search words: account-language"]))
            { Under = "account", NeedsAccount = true, MovesTo = To(LanguageSetting.Setting) },
        new("account-site-theme", "/Account", DestinationGroup.Account,
            Icons.Material.Filled.LightMode,
            (l, _) => new(l["Site Theme"], l["Keep one mix's colors on every mix"],
                l["Search words: account-site-theme"]))
            { Under = "account", NeedsAccount = true, MovesTo = To(ThemeSetting.Setting) },
        new("account-public-profile", "/Account", DestinationGroup.Account,
            Icons.Material.Filled.Visibility,
            (l, _) => new(l["Public profile"], l["Choose who can see you and your scores"],
                l["Search words: account-public-profile"]))
            { Under = "account", NeedsAccount = true, MovesTo = To(VisibilitySetting.Setting) },
        new("account-choose-an-avatar", "/Account", DestinationGroup.Account,
            Icons.Material.Filled.AccountCircle,
            (l, _) => new(l["Choose an avatar"], l["Change the picture beside your name"],
                l["Search words: account-choose-an-avatar"]))
            { Under = "account", NeedsAccount = true, MovesTo = To(NameSetting.Setting, l => l["Change your name, picture and country"]) },
        new("account-download-scores", "/Account", DestinationGroup.Account,
            Icons.Material.Filled.Download,
            (l, _) => new(l["Download Scores"], l["Your scores on this mix as a spreadsheet"],
                l["Search words: account-download-scores"]))
            { Under = "account", NeedsAccount = true, MovesTo = To(DataSetting.Setting, l => l["Download, undo an import, delete"]) },
        new("account-rise-linked", "/Account", DestinationGroup.Account,
            Icons.Material.Filled.AccountCircle,
            (l, _) => new(l["RISE linked"], l["Include the songs a linked RISE account opens"],
                l["Search words: account-rise-linked"]))
            {
                Under = "account", IsOn = mix => mix.HasRiseLink(), NeedsAccount = true,
                MovesTo = To(RiseSetting.Setting)
            },
        new("account-sign-in-methods", "/Account?tab=signin", DestinationGroup.Account,
            Icons.Material.Filled.Login,
            (l, _) => new(l["Sign-In Methods"], l["Connect Discord, Google or PIUGAME"],
                l["Search words: account-sign-in-methods"]))
            { Under = "account", NeedsAccount = true, MovesTo = To(SignInSetting.Setting) },
        new("account-api", "/Account?tab=api", DestinationGroup.Account,
            Icons.Material.Filled.Key,
            (l, _) => new(l["API"], l["Your personal token for scripts"],
                l["Search words: account-api"]))
            { Under = "account", NeedsAccount = true, MovesTo = To(ApiSetting.Setting) },
        new("account-score-colors", "/Account", DestinationGroup.Account,
            Icons.Material.Filled.Palette,
            (l, _) => new(ColorsSetting.Setting.Title(l), l["Choose your score colors and what glows"],
                l["Search words: account-score-colors"]))
            { Under = "account", NeedsAccount = true, Toggle = FeatureToggle.AccountPage, MovesTo = To(ColorsSetting.Setting) },
        new("account-peers-score-colors", "/Account?tab=peers", DestinationGroup.Account,
            Icons.Material.Filled.Group,
            (l, _) => new(l["Peers & score colors"], l["Who your scores are compared with, and their colors"],
                l["Search words: account-peers-score-colors"]))
            { Under = "account", NeedsAccount = true, MovesTo = To(PeersSetting.Setting) },
        new("account-community-tools", "/Account", DestinationGroup.Account,
            Icons.Material.Filled.Extension,
            (l, _) => new(ToolsSetting.Setting.Title(l), l["See which tools read your scores and stop one"],
                l["Search words: account-community-tools"]))
            { Under = "account", NeedsAccount = true, Toggle = FeatureToggle.AccountPage, MovesTo = To(ToolsSetting.Setting) },
        new("account-hardmode", "/Account", DestinationGroup.Account,
            Icons.Material.Filled.LocalFireDepartment,
            (l, _) => new(HardmodeSetting.Setting.Title(l), l["Show Hardmode on your sessions, or hide it"],
                l["Search words: account-hardmode"]))
            { Under = "account", NeedsAccount = true, Toggle = FeatureToggle.AccountPage, MovesTo = To(HardmodeSetting.Setting) },
        new("account-merge-accounts", "/Account/Merge", DestinationGroup.Account,
            Icons.Material.Filled.MergeType,
            (l, _) => new(l["Merge Accounts"], l["Turn two accounts into one"],
                l["Search words: account-merge-accounts"]))
            { Under = "account", NeedsAccount = true, MovesTo = To(MergeSetting.Setting) },
        new("your-data-undo", "/Account/Data/Undo", DestinationGroup.Account,
            Icons.Material.Filled.Undo,
            (l, _) => new(l["Search: Undo"], l["Take back one import or play session"],
                l["Search words: your-data-undo"]))
            { Section = DestinationSection.YourData, NeedsAccount = true, MovesTo = To(UndoSetting.Setting) },
        new("your-data-delete", "/Account/Data/Delete", DestinationGroup.Account,
            Icons.Material.Filled.DeleteForever,
            (l, _) => new(l["Delete"], l["Delete chosen scores, or your whole account"],
                l["Search words: your-data-delete"]))
            { Section = DestinationSection.YourData, NeedsAccount = true, MovesTo = To(DeleteSetting.Setting) },
        new("logout", "/Logout", DestinationGroup.Account,
            Icons.Material.Filled.Logout,
            (l, _) => new(l["Logout"], l["Sign out on this device"],
                l["Search words: logout"]))
            { SignedInOnly = true },
        new("login", "/Login", DestinationGroup.Account,
            Icons.Material.Filled.Login,
            (l, _) => new(l["Login"], l["Sign in or make an account"],
                l["Search words: login"]))
            { VisitorsOnly = true }
    };

    private static DestinationMove To(AccountSetting setting, Func<IStringLocalizer<App>, string>? line = null)
    {
        return new DestinationMove(FeatureToggle.AccountPage, setting.Address, setting.Title) { Line = line };
    }

    public static IEnumerable<Destination> Offered(MixEnum mix, DestinationViewer viewer)
    {
        return All.Where(d => d.IsOn(mix) &&
                              (d.Toggle is not { } shows || viewer.Sees(shows)) &&
                              (d.GoneWith is not { } hides || !viewer.Sees(hides)) &&
                              (!d.VisitorsOnly || !viewer.IsSignedIn) &&
                              (!d.SignedInOnly || viewer.IsSignedIn) &&
                              (!d.NeedsRecap || viewer.HasRecap));
    }

    public static IEnumerable<Destination> Menu(MixEnum mix, DestinationViewer viewer)
    {
        return Offered(mix, viewer)
            .Where(d => d.MenuOrder != null && (viewer.IsSignedIn || !d.NeedsAccount || d.InVisitorsMenu))
            .OrderBy(d => d.MenuOrder);
    }

    public static Destination? At(string address, Guid? me)
    {
        var asked = Split(address);
        return All.SelectMany(d => d.AlsoAt.Prepend(d.Address).Where(a => !a.Contains('#')),
                (destination, own) => (Destination: destination, Own: Split(own)))
            .Where(d => IsPath(d.Own.Path, asked.Path, me) && d.Own.Query.All(q =>
                asked.Query.TryGetValue(q.Key, out var value) &&
                string.Equals(value.ToString(), q.Value.ToString(), StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(d => d.Own.Query.Count)
            .Select(d => d.Destination)
            .FirstOrDefault();
    }

    private static (string[] Path, Dictionary<string, StringValues> Query) Split(string address)
    {
        var parts = address.Split('?', 2);
        return (parts[0].Trim('/').Split('/'), QueryHelpers.ParseQuery(parts.ElementAtOrDefault(1)));
    }

    private static bool IsPath(string[] own, string[] asked, Guid? me)
    {
        return own.Length == asked.Length && own.Zip(asked).All(part =>
            part.First == Destination.Me
                ? me != null && Guid.TryParse(part.Second, out var player) && player == me
                : part.First.StartsWith('{') ||
                  string.Equals(part.First, part.Second, StringComparison.OrdinalIgnoreCase));
    }
}
