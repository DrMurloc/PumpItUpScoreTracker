---
prefix: DETAILS
---
# Chart Details - a chart's dialog on any list

## Purpose

Chart Details is the one dialog a chart opens in from the lists across the site: the tier lists, the chart list, the
home page, the PUMBILITY section, the Official Leaderboards, the challenge boards, the randomizer and more. It opens
over the page rather than leaving it, and on a phone it comes up from the bottom. It starts with the chart's video and
the whole song in one line, then the player's own score and what the next grade takes, and holds up to five tabs -
`Scores`, `Comments`, `Steps`, `Stats` and `History` - with the last tab picked remembered for next time. At its foot
a player records a score, marks the chart To Do or a Favorite, and goes on to the next chart of the list they came
from. From `Stats` they can step into a similar chart without leaving the dialog, and the song's name leads to the
chart's own page. This spec owns the dialog's frame: when it opens, what stands above the tabs, which tabs it offers
and opens on, and how they hand off to each other. What each tab shows - the chart's leaderboard, its stats and
similar charts, its step chart, its comments and notes, and the player's Score History - is stated by those features'
own specs, as are the chart's video (see VIDEO-004) and recording a score (see RECORD-014).

## Requirements

### Requirement: DETAILS-001 The pages that open the dialog
Choosing a chart on the pages in the table MUST open the chart details dialog over the page, leaving the page and its
address as they were. On a phone it MUST slide in from below the screen and out the same way, and on a wider screen come
up a little as it fades in, in under half a second; for a reader who asked for less motion it MUST stand there at once.
The dialog MUST close as LIB-007 says - from its `Close` button, the Escape key, the browser's Back or a press beside
it, and on a phone held upright by pulling it down - back onto the page as it was left, and MUST ask first when a score
or a comment would be lost.

| Page | |
|---|---|
| `/Charts` | the chart list's results |
| `/Songs` and `/Songs/{song}` | a chart on a song's card, in its drawing or in what happened to it (see SONGPAGE-004) |
| `/Artists/{artist}` and `/StepArtists/{artist}` | a chart on a song's card, or one of the most played |
| `/TierLists` and `/TierLists/{ChartTypeRoute}/{LevelRoute:int}` | the tier list's chart cards |
| `/TierLists/{ChartTypeRoute}/{LevelRoute:int}/Breakdown` | the Personalized Breakdown's charts |
| `/` and `/Home` | the home page's widgets (see HOME-007) |
| `/WeeklyCharts` | a chart on the page's boards |
| `/Mixes/{mix}` and `/Mixes/{mix}/{version}` | a chart that changed, or that the update brought (see MIXPAGE-007) |
| `/Pumbility`, `/Pumbility/Breakdown`, `/Pumbility/Pool` and `/Pumbility/Hardmode` | the PUMBILITY section's charts |
| `/Titles` | a title's chart card |
| `/Player/{UserIdParam:guid}` and `/Player/{UserIdParam:guid}/Sessions` | a player's charts and session rows |
| `/Rivals` | the rivals page's charts |
| `/OfficialLeaderboards`, `/OfficialLeaderboards/Players`, `/OfficialLeaderboards/Rankings`, `/PlayerRankings` and `/OfficialLeaderboards/Popularity` | the Official Leaderboards' charts |
| `/Leaderboards/Rankings`, `/Leaderboards/Challenges` and `/Leaderboards/Numbers/{Number}` | the charts a row opens to, and the chart a Most Tries row names |
| `/ChartRandomizer` and `/Randomizer/Live/{Slug:guid}` | a drawn chart |
| `/Tournament/{TournamentId:guid}` and `/Tournament/{TournamentId:guid}/Match/{Slug:guid}` | a chart of the match that is large (see TDRAW-021) |
| `/Tournament/{TournamentId:guid}/Qualifiers` | the qualifier board's charts |
| `/MarchOfMurlocs/Planner`, `/MarchOfMurlocs/Planner/{BoardId:guid}` and `/MarchOfMurlocs/Session/{SessionId:guid}` | the planner's and the session breakdown's charts |
| `/Admin/Comments` and `/Community/Members` | a reported comment's `Open` |
| the chart page | `Open thread` on the step chart's comment panel (see CPAGE-015) |

#### Scenario: a search result
- **GIVEN** a visitor's search on `/Charts` lists District 1 D21
- **WHEN** they choose District 1 D21
- **THEN** the chart details dialog opens on District 1 D21
- **AND** the address is still `/Charts` with the search behind the dialog

### Requirement: DETAILS-002 The dialog shows the chart on the mix its page names
The dialog MUST show its chart on the mix the page that opened it shows (see CURMIX-007) - the mix in view on most
pages - except on the pages in the table, and a chart opened again under another mix MUST be shown afresh on that mix.
Where that mix isn't the mix in view the dialog MUST name it.

| Page | The mix the dialog shows |
|---|---|
| `/Randomizer/Live/{Slug:guid}`, `/Tournament/{TournamentId:guid}` and `/Tournament/{TournamentId:guid}/Match/{Slug:guid}` | the drawn chart's own mix |
| `/Tournament/{TournamentId:guid}/Qualifiers` | the tournament's mix |
| `/MarchOfMurlocs/Planner`, `/MarchOfMurlocs/Planner/{BoardId:guid}` and `/MarchOfMurlocs/Session/{SessionId:guid}` | the plan's or the session's mix |
| `/Player/{UserIdParam:guid}/Sessions` | the session's mix |
| `/` and `/Home` | the chart's own mix: the one its widget shows, which is the widget's pinned mix when it has one (see HOME-006) |
| `/Charts`, `/Songs`, `/Artists/{artist}`, `/StepArtists/{artist}` | the mix the chart is read on (see CHLIST-020) |
| `/Songs/{song}` | the mix in view, or else the newest that had the chart; in what happened to the song the mix of that line |
| `/Mixes/{mix}` and `/Mixes/{mix}/{version}` | the page's mix, or the one it's compared with for a chart that left (see MIXPAGE-007) |

#### Scenario: a draw on another mix
- **GIVEN** PlayerOne's mix in view is Phoenix 2, and they follow the spectate link of a draw that holds Phoenix charts
- **WHEN** they open the details of one of them
- **THEN** the dialog shows the chart on Phoenix

#### Scenario: a half-double from a widget pinned to Rise
- **GIVEN** PlayerTwo's home page shows Phoenix 2, and its Suggested Charts widget is pinned to Rise and lists a half-double
- **WHEN** they open that half-double's details
- **THEN** the dialog shows it on Rise
- **AND** a score they save in it is recorded on Rise (see RECORD-014)

### Requirement: DETAILS-003 What stands beside the tabs, whichever is open
Over the tabs, or to their left on a screen wide enough for both, the dialog MUST show what the table says, in its
order, and it MUST stay the same whichever tab is open. What the page that opened it knows already MUST show at once,
and the rest as it comes, each in its own place without moving what's there, and a piece that turns out not to be there
MUST leave no gap. While the player records a score, the form (see RECORD-014) and then what the save did (see
RECORD-015) MUST stand in the score's place until `Done`. The chart's sentence and the identity line MUST make way for
both of them and the song's line for the second; on a phone the video MUST make way for both too, and the tabs for the
form.

On a phone held on its side, and in any window as low, the dialog MUST fill the screen, with the video and the song's
line always in sight on the left and everything else beside them. There the form MUST have the whole width, with
`Cancel`, `Save score` and the question before a score is lost at the top of the screen, and what the save did MUST
stand to the left of the tabs. Turning the phone MUST NOT stop a video that plays.

| Piece | Shown |
|---|---|
| the chart's difficulty and its song's name, which leads to its page (DETAILS-018) | always |
| the chart's video, or its picture where it has none (see VIDEO-004 and VIDEO-006) | always |
| the song in one line (DETAILS-019), with where runs ended (DETAILS-020) | when the chart has a step chart on the mix the dialog shows (see STEPS-001) |
| the player's own score (DETAILS-015) and what the next grade takes (DETAILS-021, DETAILS-022) | always |
| the chart's Pass Difficulty sentence (see CSTATS-012), and on a chart whose bubble glows (see HMLIST-010) why it does | when there's something to say |
| the identity line (DETAILS-004) | always |

#### Scenario: switching tabs
- **GIVEN** a visitor has Uh-Heung S22 open in the dialog on its `Scores` tab
- **WHEN** they switch to `Stats`
- **THEN** the video, the song's line, their score and the identity line are unchanged

#### Scenario: a phone on its side
- **GIVEN** a visitor holds their phone on its side, 844 by 340 pixels, with Uh-Heung S22 open in the dialog
- **WHEN** they scroll down its `Comments`
- **THEN** the video and the song's line stay where they are

### Requirement: DETAILS-004 The identity line
Under the player's score the dialog MUST show one line of the chart's facts, the pieces in the table's order joined by
" · ", each piece shown only when its condition holds, in the page's language.

| Piece | Shown | Reads |
|---|---|---|
| Song type | always | "Arcade", "Short Cut", "Full Song" or "Remix" |
| Channel | when the song has a channel on the mix the dialog shows (see CHANNEL-002) | the channel's name, such as "World Music" |
| Song artist | always | "song by {artist}", each person in it a link (see ARTIST-008) |
| Step artist | when the catalog names one other than "Unknown" | "steps by {step artist}", each person in it a link |
| BPM | when the catalog has the song's BPM | "{bpm} BPM": one number, or the lowest and highest joined by an en dash, each to at most two decimals |
| Notes | when the catalog has a note count above zero | "{count} notes", the count grouped by thousands |

#### Scenario: a chart the catalog knows in full
- **GIVEN** a Full Song chart by msgoon in World Music, stepped by SPHAM, at 173 BPM with 1,111 notes
- **WHEN** a visitor opens its details
- **THEN** the identity line reads "Full Song · World Music · song by msgoon · steps by SPHAM · 173 BPM · 1,111 notes"

#### Scenario: a chart the catalog knows less about
- **GIVEN** a Full Song chart by msgoon with no channel, step artist, BPM or note count
- **WHEN** a visitor opens its details
- **THEN** the identity line reads "Full Song · song by msgoon"

### Requirement: DETAILS-007 The tabs and their order
The dialog MUST offer the tabs in the table, in the table's order, each only when its condition holds; switching tabs
MUST keep every tab as it was left while the same chart is shown. Going on to another chart MUST keep only which tab is
open and which board was picked, until the dialog closes.

| Tab | Offered | Holds |
|---|---|---|
| `Scores` | always | the chart's leaderboard (see CHARTLB-020) |
| `Comments` | always | the chart's comments and the viewer's personal notes |
| `Steps` | when the chart has a step chart on the mix the dialog shows (see STEPS-001) | the chart's step chart |
| `Stats` | always | the chart's stats and the charts like it (see CSTATS-019, SIMILAR-015); opened from `/Charts`, also the chart's official popularity places where it has them (see CHLIST-012, POPULAR-017) |
| `History` | to a signed-in player who has played the chart, on any mix that shares it | the player's Score History on the chart (see HISTORY-016) |

#### Scenario: a signed-out visitor
- **GIVEN** a signed-out visitor opens a chart with no step chart on the mix in view
- **WHEN** the dialog opens
- **THEN** the tabs read `Scores`, `Comments` and `Stats`, with no `History`

### Requirement: DETAILS-008 Comments are for everyone
The dialog MUST offer the `Comments` tab to every viewer, signed in or not, and the `Steps` tab MUST carry the step
chart's comment panel.

#### Scenario: a signed-out visitor
- **GIVEN** a visitor who has not signed in
- **WHEN** they open a chart's details
- **THEN** the dialog offers `Comments`, and its Public thread can be read

### Requirement: DETAILS-010 The tab and board the dialog opens on
Each opening MUST start on the tab the opening page names in the table, otherwise on the tab the viewer last picked
(DETAILS-011), otherwise on `Scores`; a tab this chart does not offer MUST give way to `Scores`. The `Scores` tab MUST
open on the board the table names, World where it names none. The opening tab MUST be settled once per opening, and
the viewer's own tab changes MUST stand until the dialog closes; going on to another chart (DETAILS-017, DETAILS-023)
that doesn't offer the open tab MUST show `Scores`, and the tab again on the next chart that has it.

| Opened from | Tab | Board |
|---|---|---|
| a reported comment's `Open` on `/Admin/Comments` or `/Community/Members`, or `Open thread` on the chart page | `Comments`, standing in the comment's audience (see COMMENT-002) with the comment focused | |
| a standing's source on `/TierLists`, `/Pumbility`, `/Pumbility/Breakdown`, `/Pumbility/Pool` or `/Player/{UserIdParam:guid}/Sessions` | `Scores` | that source's board |
| any other choice on `/Player/{UserIdParam:guid}/Sessions` | | Competitive Peers, for the player the page belongs to |
| any other choice on `/Pumbility` | | PUMBILITY peers on a mix that plays by Phoenix 2's PUMBILITY rules, Competitive Peers on any other |
| `/OfficialLeaderboards`, `/OfficialLeaderboards/Players`, `/OfficialLeaderboards/Rankings` or `/PlayerRankings` | | Official board, with PIU Scores players folded in (see SUPPL-007) when the section's `PIU Scores Supplemented` switch is on |
| `/OfficialLeaderboards/Popularity` | | World |

#### Scenario: a remembered tab
- **GIVEN** PlayerOne last picked `Stats` in the dialog
- **WHEN** they open a chart's details from `/Titles`
- **THEN** the dialog opens on `Stats`

#### Scenario: a remembered tab the chart does not have
- **GIVEN** PlayerOne last picked `Steps`, on a chart with a step chart
- **WHEN** they open a chart with no step chart on the mix in view
- **THEN** the dialog opens on `Scores`

#### Scenario: from the Official Leaderboards
- **GIVEN** a visitor is on `/OfficialLeaderboards/Players` with nothing remembered
- **WHEN** they open a chart from a player's top 50
- **THEN** the dialog opens on `Scores` showing the Official board

### Requirement: DETAILS-011 The last tab picked is remembered
Every change of tab inside the dialog MUST be remembered as the viewer's last pick under `ChartDetails__Tab` (see
ACCOUNT-014) - one choice for the dialog wherever it opens - and the tab an opening page names, or `Scores` opened by a
standing's source (DETAILS-015), MUST NOT be remembered.

#### Scenario: a pick carries to another page
- **GIVEN** PlayerOne switched the dialog to `History` on `/Charts`
- **WHEN** they later open the details of a chart they have played from `/Rivals`
- **THEN** the dialog opens on `History`

### Requirement: DETAILS-013 Comments and Steps hand off to each other
When the dialog offers both the `Comments` and `Steps` tabs, choosing a comment's time chip (see STEPCMT-006) on
`Comments` MUST switch to `Steps` at that second of the step chart, and choosing `Open in Comments` on the `Steps`
tab's comment panel (see STEPCMT-015) MUST switch to `Comments` standing in that comment's audience (see COMMENT-002)
with the comment focused; on a chart with no step chart a time chip MUST be a label that does nothing. While `Steps`
is open, a time chosen on the song's line (DETAILS-019) MUST bring the step chart to the same second. A thread opened
this way MUST be for that opening only.

#### Scenario: a time chip
- **GIVEN** a comment on a chart with a step chart points 33 seconds into the chart
- **WHEN** a visitor chooses its time chip on `Comments`
- **THEN** the dialog switches to `Steps` at that second

#### Scenario: the next opening
- **GIVEN** PlayerOne opened a thread from the `Steps` tab's comment panel, then closed the dialog
- **WHEN** they open the same chart again and switch to `Comments`
- **THEN** no comment is focused

### Requirement: DETAILS-015 The player's own score, wherever the dialog opens
The dialog MUST show the viewer's own best on the chart, on the mix it shows, as the table says, wherever it was
opened from. A score MUST be colored and have its standing (see PEERS-011, PEERS-021), and choosing one of its
standing's sources MUST switch the dialog to the `Scores` tab on that source's board, for that opening only.

| The viewer | It shows |
|---|---|
| has passed it | the score, and where the chart pays PUMBILITY what it's worth, with "#{place} in your top 50" or "Not in your top 50" |
| has only a broken run | the run, marked broken, and "You haven’t passed it yet" |
| has a letter grade on an older mix | the grade, broken or not, and the score where one was given, with no standing |
| has no record on it | "Not played" |
| is not signed in | "Sign in to see your score here." |

#### Scenario: from a page that shows no scores
- **GIVEN** PlayerOne's best on a D23 is 988,643, worth 357 and #16 in their top 50
- **WHEN** they open it from `/OfficialLeaderboards/Popularity`
- **THEN** the dialog shows 988,643 with its standing, 357 PUMBILITY and "#16 in your top 50"

#### Scenario: a standing source opens its board
- **GIVEN** PlayerOne's best on a chart carries a Competitive Peers standing
- **WHEN** they choose the standing's Competitive Peers source in the dialog
- **THEN** the dialog shows the `Scores` tab on the Competitive Peers board

#### Scenario: the next opening
- **GIVEN** PlayerOne switched the board to Competitive Peers from the standing, then closed the dialog
- **WHEN** they open the same chart again from `/TierLists`
- **THEN** the board opens on World

### Requirement: DETAILS-016 To Do and Favorite
To a signed-in player the dialog MUST offer a To Do and a Favorite button at its foot, wherever it was opened from, each
showing whether the chart is on that list. A press MUST add the chart to the list or take it off (see CHARTS-021). A
viewer who is not signed in MUST find `Sign in` in their place. While a score is being typed only the form's own buttons
MUST stand there.

#### Scenario: a page without a To Do list
- **GIVEN** PlayerOne is signed in and Uh-Heung S22 is on neither list
- **WHEN** they open it from `/Titles` and press Favorite
- **THEN** Uh-Heung S22 is in their Favorites
- **AND** the button shows that it is

### Requirement: DETAILS-017 Stepping into a similar chart, and back
Choosing one of the charts like this one on the `Stats` tab (see SIMILAR-015) MUST show that chart whole in the same
dialog, on the same tab, with a "Back to {song}" over its name and at the foot that returns to the chart they first
stepped from, however many steps on. The chart stepped into MUST show no popularity places (see POPULAR-017). Closing
the dialog, or the page opening another chart, MUST end the step.

#### Scenario: stepping in
- **GIVEN** PlayerOne has Anchor's chart open on `Stats`, which lists TRICKL4SH 220 as a chart like it
- **WHEN** they choose TRICKL4SH 220
- **THEN** the dialog shows TRICKL4SH 220 on `Stats`, with their own score on it
- **AND** "Back to Anchor" shows over its name

#### Scenario: reopening
- **GIVEN** PlayerOne stepped from Anchor's chart into TRICKL4SH 220, then closed the dialog
- **WHEN** they open Anchor's chart again
- **THEN** the dialog shows Anchor's chart with no "Back to"

### Requirement: DETAILS-018 The song's name leads to the chart page
The song's name at the top of the dialog MUST be a link to the chart page of the chart the dialog shows (see
CPAGE-001), a chart stepped into included.

#### Scenario: from a chart stepped into
- **GIVEN** PlayerOne stepped from Anchor's chart into TRICKL4SH 220
- **WHEN** they choose the song's name
- **THEN** the chart page for TRICKL4SH 220 opens

### Requirement: DETAILS-019 The whole song in one line
Under the video the dialog MUST draw the chart's step chart as one line of at most 90 bars, each as high as its share
of the steps, its hard sections and its Difficulty Spike marked as the step chart's own map marks them (see
STEPS-013). Where the chart has a Difficulty Spike (see STEPS-012), "Hardest {time}" MUST name when it starts, with
the skill it's labelled with where there's room. A press on the line MUST play the video from there, and a press on a
named time three seconds before it, as VIDEO-013 says; where the video can't be played from a second, both MUST show
the same and answer no press. While the video plays the line MUST show where it is.

#### Scenario: the hardest part
- **GIVEN** a chart's Difficulty Spike starts at 0:58, and its song starts 12.40 seconds into its video
- **WHEN** a visitor presses "Hardest 0:58"
- **THEN** the video plays from second 67 of it, three seconds before the spike

#### Scenario: a video whose song start isn't known
- **GIVEN** the same chart on a video whose song start isn't known
- **WHEN** a visitor opens its details
- **THEN** "Hardest 0:58" shows, and can't be pressed

### Requirement: DETAILS-020 Where runs ended, on the song's line
On a chart whose step chart has markers (see STEPS-014) the line MUST carry a mark wherever a run ended (see STEPS-015),
the viewer's own apart from the others', and beside it MUST say what the table says of them. Where fewer than five runs
were placed, no stretch is crowded; else the hardest part is crowded when at least four of them, and 34 in 100, ended
inside it, and any other 12 seconds by the same numbers. A signed-in viewer's own latest run that ended MUST be named as
"You {time}", beside the others and not counted among those "ended early".

| The runs | It reads |
|---|---|
| the hardest part is crowded | "{n} of {all} stage breaks here", beside "Hardest", {n} being those inside it |
| another stretch is, and the hardest part isn't | "Runs often end {time}", when the most crowded one starts, a time to play from (DETAILS-019) |
| anything else | "{n} runs ended early", or "{n} run ended early" for one |
| none | nothing |

#### Scenario: they end where it's hardest
- **GIVEN** 26 runs were placed on a chart, and 14 of them ended inside its Difficulty Spike
- **WHEN** a visitor opens its details
- **THEN** it reads "14 of 26 stage breaks here" beside "Hardest"

#### Scenario: the run before
- **GIVEN** PlayerOne's run on a chart ended at 1:36 three months ago, and another at 1:14 two days ago
- **WHEN** they open its details
- **THEN** it reads "You 1:14"

#### Scenario: a chart hardly anybody breaks on
- **GIVEN** 1 run was placed on a chart
- **WHEN** a visitor opens its details
- **THEN** it reads "1 run ended early"

### Requirement: DETAILS-021 What the next grade takes, in Greats
To a player whose best on the chart is a pass below 1,000,000 on a Phoenix-scored mix, the dialog MUST offer the goals
of the table to pick from, up to four, the lowest grade picked, and for the picked one say how many Greats fewer it
takes: the fewest that could do it, counting that the game rounds a score down (see PSCALC-001). Beside it MUST stand
the points, the PUMBILITY and the place it would bring (see PEERS-011), and where the best has its judgments and its
Misses, or else its Goods, would make up the points by themselves, how many of them: "or your 2 Misses", "or 1 of your 2
Misses". Bads MUST NOT be named. Where the chart's number of notes isn't known, the points MUST stand in place of the
Greats.

| Goal | Offered |
|---|---|
| the next grades above the player's | the next three, or all of them when only one or two are left |
| a Perfect Game | when fewer than three grades are left |
| a rival or a member of one of the player's communities, their profile public, or a board-only rival | the closest one ahead, when they stand before the last goal |

#### Scenario: four Greats
- **GIVEN** a chart of 904 notes, so that a Great costs 440 points, and PlayerOne's best of 988,643 with 2 Misses
- **WHEN** they open its details
- **THEN** SSS is picked and it reads "4 Greats from SSS", with "1,357 points, or your 2 Misses"

#### Scenario: the last Greats
- **GIVEN** a chart of 955 notes, and PlayerOne's best of 994,582 with 942 Perfects and 13 Greats
- **WHEN** they pick the Perfect Game in its details
- **THEN** it reads "13 Greats from a Perfect Game"

#### Scenario: a chart without a note count
- **GIVEN** a chart whose number of notes isn't known, and PlayerOne's best of 949,820
- **WHEN** they open its details
- **THEN** it reads "180 to AAA"

### Requirement: DETAILS-022 What a grade leaves room for, on a chart not passed yet
To a viewer without a pass on the chart, on a Phoenix-scored mix, the dialog MUST offer the grade of the table, picked,
with the two above it and the one below, where there are any, and for the picked one say how many Greats a run may have
and still get it: the points between 1,000,000 and the grade over what one Great costs, rounded down. Where the chart's
number of notes isn't known, it MUST read "{score} gets you {grade}".

| The grade it starts from | When |
|---|---|
| the one half of the viewer's peers who passed the chart have or better, with "Half of {n} peers got {score} or better" | at least five of them passed it |
| the one the player usually gets in the chart's folder, with "You usually get {grade} on {folder}" | not that many, and the player has passed three charts of the folder |
| S | otherwise |

The half's score MUST be rounded down to a full thousand, so it gives no player's own away. A viewer who is not signed
in MUST have every public player counted in place of peers, and read "players" there.

#### Scenario: a chart many peers passed
- **GIVEN** 23 of PlayerOne's peers passed a D23, half of them with 952,300 or better, and PlayerOne didn't
- **WHEN** they open its details
- **THEN** AAA is picked, and it reads "Half of 23 peers got 952,000 or better"

#### Scenario: hardly anybody passed it
- **GIVEN** three players passed a D23, and PlayerOne has passed eleven D23s, mostly with an S
- **WHEN** they open its details
- **THEN** S is picked, and it reads "You usually get S on D23"

### Requirement: DETAILS-023 Previous and Next follow the list the chart came from
Opened from a list, the dialog MUST say the chart's place in it over the song's name - "7 of 24 in S21" where every
chart of the list is of one folder, else "7 of 24" - and MUST have a Previous and a Next at its foot, each with the
picture of the chart it leads to, in the order the page showed the list when the dialog opened, charts the player had
filtered out or folded away left out. The keys J and K MUST do the same, except while something is typed, in a menu,
with Ctrl, Alt or Cmd held, or under a question. Either MUST show its chart whole, on the tab that's open (DETAILS-010)
and the board that was picked, and MUST ask first when a comment would be lost. At the ends of the list the one that
leads nowhere MUST be off. The table names the lists. Opened from anywhere else, from a list of one chart, or on a chart
stepped into (DETAILS-017), the dialog MUST have none of this, and while a score is being typed no Previous and no Next.

| Page | The list |
|---|---|
| `/TierLists` and its folder pages | the charts in view, tier by tier |
| the Personalized Breakdown | the spread, the movers or the gaps, whichever the chart stands in |
| `/Charts` | the page of results in view |
| `/Songs/{song}` | the song's charts, in the drawing's order |
| `/Songs` and `/Artists/{artist}` | the charts on the song's card |
| `/StepArtists/{artist}` | the most played |
| `/Pumbility`, `/Pumbility/Breakdown`, `/Pumbility/Pool` and `/Pumbility/Hardmode` | the list or the grid the chart stands in |
| `/Titles` | the charts of the title's ladder |
| `/WeeklyCharts` | the week's charts, in their order |
| `/Player/{UserIdParam:guid}` and `/Player/{UserIdParam:guid}/Sessions` | the list or the session the chart stands in |
| `/Mixes/{mix}` and `/Mixes/{mix}/{version}` | the charts of the kind that's shown, or the update's |
| `/OfficialLeaderboards/Popularity`, and a player's Top 50 and placements on `/OfficialLeaderboards/Players` | the list the chart stands in |
| `/MarchOfMurlocs/Session/{SessionId:guid}` | the session's charts |
| `/Tournament/{TournamentId:guid}/Qualifiers` | the board's charts |

#### Scenario: through a folder
- **GIVEN** PlayerOne opened the seventh of 24 S21s in view on a tier list
- **WHEN** they choose Next
- **THEN** the eighth shows, and it reads "8 of 24 in S21"

#### Scenario: a chart by itself
- **GIVEN** a visitor opens a drawn chart on `/ChartRandomizer`
- **WHEN** the dialog opens
- **THEN** it has no place in a list, no Previous and no Next

### Requirement: DETAILS-024 The page behind shows what changed
A score saved in the dialog, and a chart put on or taken off To Do or Favorites there, MUST show on the page behind as
soon as it's done, wherever that page shows the player's score on that chart or that list, for every chart gone to with
Previous and Next, and MUST NOT move or close anything the player left open there. A list the score puts in another
order, and the board on `/WeeklyCharts`, MUST follow once the dialog is closed.

#### Scenario: a score on the PUMBILITY page
- **GIVEN** PlayerOne has a chart at 976,358 in their pool on `/Pumbility`
- **WHEN** they record 991,204 on it in its details and close them
- **THEN** its card shows 991,204

### Requirement: DETAILS-025 The dialog leads on to the song, its artists and the mix
The dialog MUST lead to the page of its chart's song, saying how many charts it has had, "All {n} charts of {song}",
or "The one chart of {song}" (see SONGPAGE-002), and to each of its artists who has one, "{n} songs by {artist}" (see
ARTIST-003), and to the page of the mix it shows the chart on (see MIXPAGE-002), wherever it was opened from but on
the page in question itself. A link that's followed MUST close the dialog first, so that Back leads to the page it was
opened on.

#### Scenario: the rest of a song
- **GIVEN** a visitor has Good Night S20 open on `/TierLists`, a song with 11 charts over the years
- **WHEN** they press "All 11 charts of Good Night"
- **THEN** `/Songs/good-night` opens
- **AND** Back leads to the tier list, with no dialog over it
