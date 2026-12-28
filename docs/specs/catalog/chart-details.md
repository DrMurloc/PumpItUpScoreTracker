---
prefix: DETAILS
---
# Chart Details - a chart's dialog on any list

## Purpose

Chart Details is the one dialog a chart opens in from the lists across the site: the tier lists, the chart search,
the home page, the PUMBILITY section, the Official Leaderboards, the challenge boards, the randomizer and more. It
opens over the page rather than leaving it, and holds the chart's video, its identity line, the player's own score and
To Do bookmark where the page offers them, and up to five tabs - `Comments`, `Leaderboard`, `Chart Stats`, `Steps`
and `Score History` - with the last tab picked remembered for next time. From `Chart Stats` a player can step into a
similar chart without leaving the dialog, and `More info` leads to the chart's own page. This spec owns the dialog's
frame: when it opens, which tabs it offers and opens on, and how they hand off to each other. What each tab shows -
the chart's leaderboard, its stats and similar charts, its step chart, its comments and notes, and the player's Score
History - is stated by those features' own specs, as is the chart's video (see VIDEO-004).

## Requirements

### Requirement: DETAILS-001 The pages that open the dialog
Choosing a chart on the pages in the table MUST open the chart details dialog over the page, leaving the page and its
address as they were. The dialog MUST close from its `Close` button or the Escape key, back onto the page as it was
left.

| Page | |
|---|---|
| `/Charts` | the chart search's results |
| `/TierLists` and `/TierLists/{ChartTypeRoute}/{LevelRoute:int}` | the tier list's chart cards |
| `/TierLists/{ChartTypeRoute}/{LevelRoute:int}/Breakdown` | the Personalized Breakdown's charts |
| `/` and `/Home` | the home page's widgets (see HOME-007) |
| `/WeeklyCharts` | a chart on the page's boards |
| `/MixChanges` and `/MixChanges/{FromSlug}/{ToSlug}` | the Arrived and Left charts (see MIXDIFF-009) |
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

| Page | The mix the dialog shows |
|---|---|
| `/ChartRandomizer`, `/Randomizer/Live/{Slug:guid}`, `/Tournament/{TournamentId:guid}` and `/Tournament/{TournamentId:guid}/Match/{Slug:guid}` | the drawn chart's own mix |
| `/Tournament/{TournamentId:guid}/Qualifiers` | the tournament's mix |
| `/MarchOfMurlocs/Planner`, `/MarchOfMurlocs/Planner/{BoardId:guid}` and `/MarchOfMurlocs/Session/{SessionId:guid}` | the plan's or the session's mix |
| `/Player/{UserIdParam:guid}/Sessions` | the session's mix |
| `/` and `/Home` | the chart's own mix: the one its widget shows, which is the widget's pinned mix when it has one (see HOME-006) |
| `/MixChanges` | the mix MIXDIFF-009 names |

#### Scenario: a randomizer draw across mixes
- **GIVEN** PlayerOne's mix in view is Phoenix 2 and their randomizer draw holds a chart drawn from Phoenix
- **WHEN** they open that chart's details
- **THEN** the dialog shows the chart on Phoenix

#### Scenario: a half-double from a widget pinned to Rise
- **GIVEN** PlayerTwo's home page shows Phoenix 2, and its Suggested Charts widget is pinned to Rise and lists a half-double
- **WHEN** they open that half-double's details
- **THEN** the dialog shows it on Rise
- **AND** a score they save in its Score History is recorded on Rise (see RECORD-001)

### Requirement: DETAILS-003 The header reads the same on every tab
Above the tabs the dialog MUST show, in this order: the chart's video when it has one (see VIDEO-004 and VIDEO-006),
the chart's difficulty and song name, and the chart's identity line (DETAILS-004). The header MUST stay the same
whichever tab is open.

#### Scenario: switching tabs
- **GIVEN** a visitor has Uh-Heung S22 open in the dialog on its `Leaderboard` tab
- **WHEN** they switch to `Chart Stats`
- **THEN** the video, the title and the identity line above the tabs are unchanged

### Requirement: DETAILS-004 The identity line
Under the title the dialog MUST show one line of the chart's facts, the pieces in the table's order joined by " · ",
each piece shown only when its condition holds, in the page's language.

| Piece | Shown | Reads |
|---|---|---|
| Song type | always | "Arcade", "Short Cut", "Full Song" or "Remix" |
| Channel | when the song has a channel on the mix the dialog shows (see CHANNEL-002) | the channel's name, such as "World Music" |
| Song artist | always | "song by {artist}" |
| Step artist | when the catalog names one other than "Unknown" | "steps by {step artist}" |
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

### Requirement: DETAILS-005 The player's own score in the header
When the page that opened the dialog passes the viewer's best on the chart - the tier lists do - the dialog MUST show
that score under the identity line, colored and with its standing (see PEERS-011, PEERS-021). Choosing one of
its standing's sources MUST switch the dialog to the `Leaderboard` tab on that source's board, for that opening only:
the next opening MUST start on the board the page asks for (DETAILS-010).

#### Scenario: a standing source opens its board
- **GIVEN** PlayerOne opens a chart from `/TierLists` and their best there carries a Competitive Peers standing
- **WHEN** they choose the standing's Competitive Peers source
- **THEN** the dialog shows the `Leaderboard` tab on the Competitive Peers board

#### Scenario: the next opening
- **GIVEN** PlayerOne switched the board to Competitive Peers from the standing, then closed the dialog
- **WHEN** they open the same chart again from `/TierLists`
- **THEN** the board opens on World

### Requirement: DETAILS-006 The To Do bookmark
The dialog MUST show a To Do bookmark beside the title only to a signed-in player, and only when the page that opened
it keeps the player's To Do list in step: `/Charts`, `/TierLists` and its folder pages, `/`, `/Home`, `/Pumbility`,
`/Pumbility/Breakdown` and `/Pumbility/Pool`. Its hint MUST read "On ToDo List" when the chart is on the list and "Add
to ToDo List" when it is not, and choosing it MUST add the chart to the player's To Do list or take it off (see
CHARTS-021).

#### Scenario: a page that keeps the list
- **GIVEN** PlayerOne is signed in and Uh-Heung S22 is not on their To Do list
- **WHEN** they open its details from `/Charts`
- **THEN** the bookmark beside the title reads "Add to ToDo List"

#### Scenario: a page that does not
- **GIVEN** PlayerOne is signed in
- **WHEN** they open a chart's details from `/Titles`
- **THEN** no bookmark shows beside the title

### Requirement: DETAILS-007 The tabs and their order
The dialog MUST offer the tabs in the table, in the table's order, each only when its condition holds; switching tabs
MUST keep every tab as it was left - a board's scope, say - until the dialog closes.

| Tab | Offered | Holds |
|---|---|---|
| `Comments` | always | the chart's comments and the viewer's personal notes |
| `Leaderboard` | always | the chart's leaderboard |
| `Chart Stats` | always | the chart's stats and the charts like it (see CSTATS-019, SIMILAR-015); opened from `/Charts`, also the chart's official popularity places where it has them (see CHARTS-019, POPULAR-017) |
| `Steps` | when the chart has a step chart on the mix the dialog shows (see STEPS-001) | the chart's step chart |
| `Score History` | to a signed-in player | the player's Score History on the chart (see HISTORY-010) and the Record Score form (see RECORD-001); a score saved there from `/TierLists` refreshes the tier list's cards |

#### Scenario: a signed-out visitor
- **GIVEN** a signed-out visitor opens a chart with no step chart on the mix in view
- **WHEN** the dialog opens
- **THEN** the tabs read `Comments`, `Leaderboard` and `Chart Stats`, with no `Score History`

### Requirement: DETAILS-008 Comments are for everyone
The dialog MUST offer the `Comments` tab to every viewer, signed in or not, and the `Steps` tab MUST carry the step
chart's comment panel.

#### Scenario: a signed-out visitor
- **GIVEN** a visitor who has not signed in
- **WHEN** they open a chart's details
- **THEN** the dialog's first tab is `Comments`

### Requirement: DETAILS-010 The tab and board the dialog opens on
Each opening MUST start on the tab the opening page names in the table, otherwise on the tab the viewer last picked
(DETAILS-011), otherwise on `Leaderboard`; a tab the dialog does not offer that opening MUST give way to `Leaderboard`,
`Steps` being judged, for this, by the chart the dialog showed before: a remembered `Steps` gives way on the dialog's
first opening on a page and after a chart without a step chart, and after a chart with one it stays picked even when
this chart has none, leaving no panel to show. The `Leaderboard` tab MUST open on the board the table names, World
where it names none. The opening tab MUST be settled once per opening, and the viewer's own tab changes MUST stand
until the dialog closes.

| Opened from | Tab | Board |
|---|---|---|
| a reported comment's `Open` on `/Admin/Comments` or `/Community/Members`, or `Open thread` on the chart page | `Comments`, standing in the comment's audience (see COMMENT-002) with the comment focused | |
| `/MixChanges` | `Chart Stats` (see MIXDIFF-009) | |
| a standing's source on `/TierLists`, `/Pumbility`, `/Pumbility/Breakdown`, `/Pumbility/Pool` or `/Player/{UserIdParam:guid}/Sessions` | `Leaderboard` | that source's board |
| any other choice on `/Player/{UserIdParam:guid}/Sessions` | | Competitive Peers, for the player the page belongs to |
| any other choice on `/Pumbility` | | PUMBILITY peers on a mix that plays by Phoenix 2's PUMBILITY rules, Competitive Peers on any other |
| `/OfficialLeaderboards`, `/OfficialLeaderboards/Players`, `/OfficialLeaderboards/Rankings` or `/PlayerRankings` | | Official board, with PIU Scores players folded in (see SUPPL-007) when the section's `PIU Scores Supplemented` switch is on |
| `/OfficialLeaderboards/Popularity` | | World, with the Official board folding PIU Scores players in (see SUPPL-007) when the section's `PIU Scores Supplemented` switch is on |

#### Scenario: a remembered tab
- **GIVEN** PlayerOne last picked `Chart Stats` in the dialog
- **WHEN** they open a chart's details from `/Titles`
- **THEN** the dialog opens on `Chart Stats`

#### Scenario: a remembered tab the chart does not have
- **GIVEN** PlayerOne last picked `Steps`
- **WHEN** the first details they open on `/Titles` are of a chart with no step chart on the mix in view
- **THEN** the dialog opens on `Leaderboard`

#### Scenario: from the Official Leaderboards
- **GIVEN** a visitor is on `/OfficialLeaderboards/Players` with nothing remembered
- **WHEN** they open a chart from a player's top 50
- **THEN** the dialog opens on `Leaderboard` showing the Official board

### Requirement: DETAILS-011 The last tab picked is remembered
Every change of tab inside the dialog MUST be remembered as the viewer's last pick under `ChartDetails__Tab` (see
ACCOUNT-014) - one choice for the dialog wherever it opens - and the tab an opening page names MUST NOT be remembered.

#### Scenario: a pick carries to another page
- **GIVEN** PlayerOne switched the dialog to `Score History` on `/Charts`
- **WHEN** they later open a chart's details from `/Rivals`
- **THEN** the dialog opens on `Score History`

### Requirement: DETAILS-012 Stepping into a similar chart
Choosing one of the charts like this one on the `Chart Stats` tab (see SIMILAR-015) MUST show that chart in the same
dialog, on the same tab, with a "Back to {song}" link above the video that returns to the chart the page opened. While
the dialog shows the stepped-into chart it MUST NOT show the To Do bookmark, the player's own score or the official
popularity places, and its `Comments` tab MUST open with no comment focused. Closing the dialog, or the page opening
another chart, MUST end the step.

#### Scenario: stepping in
- **GIVEN** PlayerOne has Anchor's chart open on `Chart Stats`, which lists TRICKL4SH 220 as a chart like it
- **WHEN** they choose TRICKL4SH 220
- **THEN** the dialog shows TRICKL4SH 220 on `Chart Stats`
- **AND** a "Back to Anchor" link shows above it

#### Scenario: reopening
- **GIVEN** PlayerOne stepped from Anchor's chart into TRICKL4SH 220, then closed the dialog
- **WHEN** they open Anchor's chart again
- **THEN** the dialog shows Anchor's chart with no "Back to" link

### Requirement: DETAILS-013 Comments and Steps hand off to each other
When the dialog offers both the `Comments` and `Steps` tabs, choosing a comment's time chip (see STEPCMT-006) on
`Comments` MUST switch to `Steps` at that second of the step chart, and choosing `Open in Comments` on the `Steps` tab's
comment panel (see STEPCMT-015) MUST switch to `Comments` standing in that comment's audience (see COMMENT-002) with the
comment focused; on a chart with no step chart a time chip
MUST be a label that does nothing. A thread opened this way MUST be for that opening only.

#### Scenario: a time chip
- **GIVEN** a comment on a chart with a step chart points 33 seconds into the chart
- **WHEN** a visitor chooses its time chip on `Comments`
- **THEN** the dialog switches to `Steps` at that second

#### Scenario: the next opening
- **GIVEN** PlayerOne opened a thread from the `Steps` tab's comment panel, then closed the dialog
- **WHEN** they open the same chart again and switch to `Comments`
- **THEN** no comment is focused

### Requirement: DETAILS-014 More info leads to the chart page
The dialog MUST show a `More info` link that leads to the chart page of the chart the dialog shows, at that chart's
address on the mix it was handed on (see CPAGE-001), the stepped-into chart included.

#### Scenario: from a stepped-into chart
- **GIVEN** PlayerOne stepped from Anchor's chart into TRICKL4SH 220
- **WHEN** they choose `More info`
- **THEN** the chart page for TRICKL4SH 220 opens
