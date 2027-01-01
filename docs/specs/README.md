# Specs

One file per feature, in its bounded context's folder. How they're written and changed: [SPECS.md](../SPECS.md).

**To find one,** run `git grep "^# " docs/specs`, which prints every spec's title, or search for the page, endpoint or job
it claims. The files are the list, so none is kept here.

## Removed

IDs that never come back. A requirement taken out of a spec gets `- <ID> <former name> (removed <YYYY-MM-DD>): <reason>.`,
ending `Replaced by <ID>.` when another replaces it. A retired prefix gets `- <PREFIX> (retired <YYYY-MM-DD>): <reason>.`

- ACCOUNT-002 Four tabs, and the address that opens each (removed 2026-12-26): the page lists its settings. Replaced by ACCOUNT-020.
- ACCOUNT-011 The Danger Zone leads to Your Data: Delete (removed 2026-12-26): deleting is reached from Your data. Replaced by ACCOUNT-025.
- BATCH-014 Rebuild Latest Sessions announces every player's latest session again (removed 2027-01-01): the button is gone, and new scores announce themselves.
- BIGWIN-014 Backfill Highlights copies big wins the community feeds still hold (removed 2027-01-01): nothing was left to copy.
- BULKADD-012 Songs are created one at a time, and a failure stops only its own song (removed 2027-01-01): a song that fails leaves nothing behind. Replaced by BULKADD-017.
- BULKADD-014 Uploading the file again retries what failed (removed 2027-01-01): no song is ever left half in. Replaced by BULKADD-018.
- CHANNEL-014 The randomizer's Channels row (removed 2026-12-28): a filter asks for channels. Replaced by PQL-002.
- CMTY-001 The directory is open to everyone, in four blocks (removed 2026-12-26): the directory became a map. Replaced by CMAP-001.
- CMTY-002 What a community's card shows (removed 2026-12-26): the cards went with the four blocks, and the competitive ranges with them. Replaced by CMAP-008.
- CMTY-003 The World card (removed 2026-12-26): World is picked at the foot of the map. Replaced by CMAP-009.
- CMTY-004 What each viewer may do from the directory (removed 2026-12-26): joining and leaving moved to the cards of the map. Replaced by CMAP-008.
- COMMENT-005 The maintainer is told the tab is a preview (removed 2026-12-20): chart comments have no switch any more.
- CONSOLE-006 The setup wizard's screens (removed 2026-12-26): making a tool ends with its name, and the rest is done on the tool's own page. Replaced by CONSOLE-028.
- CONSOLE-009 The wizard's key is shown once, and is the way out (removed 2026-12-26): a first key is made where every key is. Replaced by CONSOLE-020.
- CONSOLE-010 The wizard's optional screens (removed 2026-12-26): each of them is a line on the tool's page. Replaced by CONSOLE-028.
- CONSOLE-015 The all-tools switch saves with the Tool section (removed 2026-12-26): the switch stands with the other ways players come in, and saves at once. Replaced by CONSOLE-026.
- CPAGE-016 Where chart comments are off, only the maintainer sees them (removed 2026-12-20): chart comments have no switch any more.
- DAILY-009 The Daily Step card on /WeeklyCharts (removed 2026-12-27): it is one of the page's boards. Replaced by WEEKPAGE-008.
- DAILY-012 Your Daily Step History (removed 2026-12-27): it stands under the Daily Step's board. Replaced by WEEKPAGE-008.
- DECK-005 `rebuild-recaps` works everybody out every day (removed 2026-12-26): each recap is worked out once and follows its player after that. Replaced by DECK-027.
- DECK-006 One run at a time, and never an older recap over a newer one (removed 2026-12-26): no run works everybody out any more. Replaced by DECK-028.
- DETAILS-005 The player's own score in the header (removed 2026-12-30): the player's score stands in the dialog wherever it opens. Replaced by DETAILS-015.
- DETAILS-006 The To Do bookmark (removed 2026-12-30): To Do and Favorite stand at its foot wherever it opens. Replaced by DETAILS-016.
- DETAILS-009 Comments for the maintainer alone when comments are switched off (removed 2026-12-20): chart comments have no switch any more.
- DETAILS-012 Stepping into a similar chart (removed 2026-12-30): a chart stepped into shows everything, with the way back at the foot. Replaced by DETAILS-017.
- DETAILS-014 More info leads to the chart page (removed 2026-12-30): the song's name is the link. Replaced by DETAILS-018.
- DRAWSET-002 The mix the settings panel draws from (removed 2026-12-28): the panel is gone, and the page draws on the mix in view. Replaced by RAND-018.
- DRAWSET-003 What travels with the settings (removed 2026-12-28): a preset holds a plan. Replaced by DRAWPLAN-001.
- DRAWSET-004 The defaults, and settings that would pick nothing (removed 2026-12-28): the page opens with a draw on it. Replaced by RAND-019.
- DRAWSET-005 Cards per draw (removed 2026-12-28): every bucket has a number of its own. Replaced by DRAWPLAN-001.
- DRAWSET-007 Song Types (removed 2026-12-28): a filter asks for them. Replaced by PQL-002.
- DRAWSET-008 Weighted Levels (removed 2026-12-28): a bucket has Odds. Replaced by DRAWPLAN-004.
- DRAWSET-011 Use Scoring Level and the co-op scoring level bounds (removed 2026-12-28): a filter asks for a scoring level. Replaced by PQL-002.
- DRAWSET-012 Filter By Personal Scores (removed 2026-12-28): a filter asks about the player. Replaced by PQL-009.
- DRAWSET-014 Minimum Counts come in four kinds, one kind at a time (removed 2026-12-28): a draw has buckets. Replaced by RAND-021.
- DRAWSET-017 Results Order (removed 2026-12-28): it is one of a plan's rules, and the API and the bot always shuffle. Replaced by DRAWPLAN-008.
- DRAWSET-018 The live "charts match" count (removed 2026-12-28): the number stands beside the filter. Replaced by RAND-020.
- DRAWSET-019 Advanced Filters (removed 2026-12-28): there is no panel to fold them away in.
- HARDMODE-005 The PIU Scores leaderboard lists the players the viewer may see (removed 2026-12-23): Hardmode is ranked with the other PIU Scores boards. Replaced by BOARDS-002.
- HARDMODE-007 The Official Boards tab lists board players (removed 2026-12-23): the list moved with the board. Replaced by BOARDS-013.
- HARDMODE-008 Find a player, ten rows a page (removed 2026-12-23): the board has the section's own search and pages. Replaced by BOARDS-008.
- HISTORY-013 Backfill max combos re-solves every judged play (removed 2026-12-24): it fills in what is missing and leaves the rest alone. Replaced by HISTORY-015.
- IMPHIST-004 The Last import line says how the latest run went (removed 2026-12-27): the import's bar says it. Replaced by SESSIMP-002.
- IMPHIST-005 The Last import line stands down for a run on the page (removed 2026-12-27): the import's bar shows the run itself. Replaced by SESSIMP-004.
- IMPORT-005 The import form (removed 2026-12-27): the login opens on the Sessions page. Replaced by SESSIMP-003.
- IMPORT-011 The page follows the import live (removed 2026-12-27): the scores switch on in the towers as they are saved. Replaced by SESSIMP-004.
- INSIGHT-002 A card appears only when the tool has what it measures (removed 2026-12-26): the cards are gone, and each line of the tool's picture says what ran on it. Replaced by INSIGHT-006.
- NAV-002 The menus and what each viewer is offered (removed 2026-12-24): the menus became one, with other groups. Replaced by NAV-023.
- NAV-003 Tier Lists moves into Play below 1280 pixels (removed 2026-12-24): the menu is the same at every desktop width.
- NAV-005 Import Scores in the menus goes to the mix's importer, in the avatar menu always to the Phoenix one (removed 2026-12-24): the avatar menu goes to the mix's importer too. Replaced by NAV-024.
- NAV-007 My Recap appears for a player who has a recap (removed 2026-12-26): every signed-in player gets it, on every mix. Replaced by NAV-022.
- NAV-008 A menu opens on a click, one at a time (removed 2026-12-24): Menu and the search open one panel. Replaced by NAV-025.
- NAV-011 The bottom nav's slots (removed 2026-12-24): Search and More became one Menu, and PUMBILITY or Charts took the spot. Replaced by NAV-028.
- NAV-013 The More sheet holds the menus' entries in groups (removed 2026-12-24): the phone has the same menu as the desktop. Replaced by NAV-023.
- NAV-014 The More sheet is a grid where there is room, sections where there is not (removed 2026-12-24): every page is one press away on every screen. Replaced by NAV-029.
- NAV-015 One sheet at a time, and the search sheet is ready to type (removed 2026-12-24): the menu and the search are one sheet. Replaced by NAV-029.
- NAV-018 The admin home links every admin page (removed 2027-01-01): the admin home is a map of the site's parts. Replaced by ADMIN-002.
- NAV-019 The admin home's one-off actions (removed 2027-01-01): each button stands in its part. Replaced by ADMIN-010.
- NAV-020 Cycling the credential keys asks first (removed 2027-01-01): it asks the way every button does. Replaced by ADMIN-014.
- NAV-021 Update Chart picks a chart of the mix in view (removed 2027-01-01): it stands with the charts. Replaced by ADMIN-015.
- PMBTL-008 The maintainer rebuilds one mix by hand (removed 2027-01-01): the job is run by hand for every mix. Replaced by ADMIN-017.
- POPULAR-004 The maintainer can read the ranking again (removed 2027-01-01): the Sunday import reads it, and the button deleted the old ranking first.
- PRESET-004 Choosing saved settings loads a copy (removed 2026-12-28): opening a preset deals its cards at once. Replaced by PRESET-012.
- RAND-002 A draw keeps the mix it was drawn on (removed 2026-12-28): the page has no mix of its own any more and draws on the mix in view. Replaced by RAND-018.
- RAND-003 Randomize draws a fresh set of numbered cards (removed 2026-12-28): Draw deals what was changed, or everything. Replaced by RAND-022.
- RAND-008 Clear vetoed removes the vetoed cards and renumbers the rest (removed 2026-12-28): they leave the field for a list and can come back. Replaced by RAND-031.
- RAND-009 Add Chart puts a chart at the end of the draw (removed 2026-12-28): it has a search of its own, by song, and the chart stays when the draw is drawn again. Replaced by RAND-025.
- RAND-010 The copy menu copies the results and the spectate link (removed 2026-12-28): both are in the page's menu, and a visitor's link holds their draw. Replaced by RAND-028.
- RAND-011 The Draw settings strip names what the settings ask for (removed 2026-12-28): the filter and the buckets' rows say it. Replaced by RAND-020.
- RAND-013 Run as tournament makes a tournament from the page (removed 2026-12-28): it has a window with somebody's tournaments. Replaced by TOURN-002.
- RAND-015 Most of the Chart Randomizer reads in English in every locale (removed 2026-12-20): its words are translated. Replaced by RAND-017.
- RECAP-022 Where a recap is linked from (removed 2026-12-26): those places lead to the 2026 recap. Replaced by DECK-023.
- RECAP-023 A signed-in player is pointed at their recap once (removed 2026-12-26): the 2026 recap has a dialog of its own. Replaced by DECK-024.
- SEARCH-001 One search box on every page, in the app bar or a sheet (removed 2026-12-24): the app bar has a search of its own. Replaced by SEARCH-013.
- SEARCH-002 Three sections in a fixed order, each capped and labelled (removed 2026-12-24): the search finds pages, folders and communities too, and leads with the answer. Replaced by SEARCH-015.
- SEARCH-003 A blank box lists charts only (removed 2026-12-24): it shows where the player was last. Replaced by SEARCH-014.
- SEARCH-008 A player row shows who it is and how they relate to you (removed 2026-12-24): the row says it in words. Replaced by SEARCH-022.
- SEARCH-009 A board player row shows the tag's name and its link (removed 2026-12-24): site players and board players share one section. Replaced by SEARCH-022.
- SEARCH-010 Picking a row opens its page (removed 2026-12-24): there are more kinds of row. Replaced by SEARCH-026.
- SEARCH-011 The search runs once typing pauses (removed 2026-12-24): only players wait for a pause. Replaced by SEARCH-022.
- SESSION-002 Every mix's sessions, newest first (removed 2026-12-27): the page shows one mix at a time. Replaced by SESSION-024.
- SESSION-003 The first read, and a player with no sessions (removed 2026-12-27): the first screen comes in the first response. Replaced by SESSION-025.
- SESSION-006 The session's header (removed 2026-12-27): the headline says how much was new. Replaced by SESSION-026.
- SESSION-007 The band: PUMBILITY and competitive level (removed 2026-12-27): each number has its own past, and a mix without it shows none. Replaced by SESSION-027.
- SESSION-010 Titles you're working on (removed 2026-12-27): a title in the making is a card with its own way up. Replaced by BUILTON-006.
- SESSION-011 Titles you earned (removed 2026-12-27): what a session moved stands as cards, the biggest first. Replaced by BUILTON-001.
- SESSION-012 Highlights, or the scores that mattered (removed 2026-12-27): highlights are a tab of the plays. Replaced by SESSION-017.
- SPECTATE-007 A tournament's matches are tabs (removed 2026-12-28): they are all on the tournament's own page. Replaced by TDRAW-019.
- SPECTATE-009 The page's words are in English in every language (removed 2026-12-20): they are translated. Replaced by SPECTATE-010.
- STEPS-007 Reprocess step files rebuilds every step chart from the newest archive (removed 2027-01-01): loading a release does the same.
- TDRAW-001 A tournament takes over the Chart Randomizer (removed 2026-12-28): a tournament has a page of its own. Replaced by TDRAW-017.
- TDRAW-003 A viewer who is not staff gets no staff tools (removed 2026-12-28): everybody sees the matches, signed in or not. Replaced by TDRAW-017.
- TDRAW-005 The match list, newest change first (removed 2026-12-28): the matches are cards, and a change moves none of them. Replaced by TDRAW-020.
- TDRAW-007 Manage tournament (removed 2026-12-28): it holds staff, invites and Discord alone, and only the Head TO opens it. Replaced by TOURN-012.
- TDRAW-009 Redrawing a match (removed 2026-12-28): a match has its own draw, where some of its cards can be new and the others stay. Replaced by TDRAW-024.
- TDRAW-013 Full screen (removed 2026-12-28): match mode shows the players nothing but what they need. Replaced by TDRAW-025.
- THEME-008 A community leaderboard colors each rating against its own members (removed 2026-12-26): the gem beside a rating says how high it is.
- TOOLDIR-008 The connect dialog for a tool that reads scores (removed 2026-12-26): an invite page says what the tool gets and connects at one press, and a row in the directory asks on the spot. Replaced by TOOLDIR-019.
- TOOLDIR-012 Review access lists who can read your scores (removed 2026-12-26): the page itself lists them, with nothing to open. Replaced by TOOLDIR-003.
- WEEKLY-005 A signed-in player records a score from the open board (removed 2026-12-27): the page records with the score form. Replaced by WEEKPAGE-022.
- WEEKLY-010 What a chart's card and leaderboard show (removed 2026-12-27): the page shows one whole board in place of cards. Replaced by WEEKPAGE-001.
- WEEKLY-011 Relevant players hides the entries outside a chart's band (removed 2026-12-27): every list shows everybody. Replaced by WEEKLY-027.
- WEEKLY-013 Calibrated players open on their suggested charts (removed 2026-12-27): every chart is on the page, and one that suits the reader opens first. Replaced by WEEKPAGE-004.
- WEEKLY-015 Where the monthly standings show (removed 2026-12-27): the month is one open board as well. Replaced by WEEKPAGE-020.
- WEEKLY-020 The week is in the page's first response (removed 2026-12-27): there is one view and it holds every row. Replaced by WEEKPAGE-003.
- WEEKLY-024 On a phone the page docks its jump links (removed 2026-12-27): the week's charts lie in the bar. Replaced by WEEKPAGE-002.
