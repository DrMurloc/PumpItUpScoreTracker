---
prefix: TIERS
claims:
  routes: [/TierLists, "/TierLists/{ChartTypeRoute}/{LevelRoute:int}"]
---
# Tier Lists - a folder's charts in sections by how hard they are

## Purpose

A tier list shows one folder of the mix in view - its charts at one level - in sections that say how easy or hard
each chart is for its level. Visitors read it without signing in; a signed-in player also sees their own scores on
the cards, marks charts To Do, and opens Folder Stats. Four views decide what the sections are - Community,
Personalized, My Scores and Speed - and Ranked by picks which list sections Community and Personalized. Each list
has a spec of its own: the community lists Pass Difficulty, Score Difficulty, PG and Chabala (see CTIER-001), the
PUMBILITY tier lists (see PMBTL-003), Personalized (see PERSTL-001), Speed (see SPEED-006), and the scoring levels
(see SCLVL-008). This spec owns the page around them: the tier scale and its names, the views, the selects, the
filters, densities and cards, a chart card's border, older addresses, and the stored difficulty votes that mixes with
legacy scoring are ranked by. Folder Stats (see FSTATS-001), the folder level above the charts (see FOLDER-007), Chart
Details (see DETAILS-001) and the Download image dialog (see DLIMG-001) have their own specs.

## Requirements

### Requirement: TIERS-001 One folder of the mix in view, open to everyone
`/TierLists` and `/TierLists/{folder}/{level}` MUST show one folder of the mix in view (see CURMIX-005) - one type of
chart at one level, as CATALOG-008 and CATALOG-009 say - to every visitor, signed in or not, after what TIERS-028 shows
first; a mix with legacy scoring shows what TIERS-021 says. On a mix with Phoenix scoring the folder type and the level
MUST each be the first that applies in the table, and a CoOp folder outside 2 to 5 players MUST open at 2. Once the page
has its folder, the address MUST be rewritten in place to `/TierLists/{Single|Double|CoOp}/{level}?TierListType={list}`,
the list as TIERS-005 writes it, without the page loading again, and every later change of folder or list the viewer
makes MUST write its new address the same way as a new step in the browser's history; the move PMBTL-013 makes replaces
it. Going back or forward through those steps MUST show the folder and the list the address then names, without the page
loading again and without a new step: on the view last picked, or on Community, that pick still remembered, where the
view does not offer the list (see TIERS-005). An address that names no folder MUST go back to the one the page opened on.
The tab MUST follow the folder on screen: it reads the document title SEO-017 gives that folder's address, or "PIU
Tier List" on a mix with legacy scoring and in a folder the mix does not hold.

| Source | Used when |
|---|---|
| the address | the folder reads `Single`, `Double` or `CoOp` in any letter case; the level is a whole number from 1 to 29 |
| the folder and level last shown to this viewer (see TIERS-025) | one is remembered |
| a signed-in player's competitive level (see RATING-008) | Singles at their singles level when it is above 1 and above their doubles level; otherwise Doubles at their doubles level when it is above 1; the level rounded to the nearest whole level, a half to the even one |
| none of these | Doubles 18 |

#### Scenario: a first visit, signed in
- **GIVEN** PlayerOne has never opened a tier list, and their singles level is 21.4 and their doubles level 19.8 on Phoenix 2
- **WHEN** they open `/TierLists` with Phoenix 2 in view
- **THEN** the page shows the Singles 21 folder
- **AND** the address reads `/TierLists/Single/21?TierListType=Pass`

#### Scenario: an address with a folder in it
- **GIVEN** a visitor last viewed Singles 18
- **WHEN** they open `/TierLists/double/22`
- **THEN** the page shows the Doubles 22 folder

#### Scenario: the tab after a change of folder
- **GIVEN** a visitor is on Doubles 22 with Phoenix 2 in view
- **WHEN** they pick Doubles 23
- **THEN** the tab reads "D23 Tier List — Phoenix 2 | PIU Scores"

#### Scenario: back to the folder the page was opened on
- **GIVEN** a visitor opened `/TierLists/Single/20` and pressed ► once
- **WHEN** they go back
- **THEN** the page shows the Singles 20 folder and the tab names it
- **AND** going forward shows Singles 21 again

#### Scenario: back to a list the view does not offer
- **GIVEN** PlayerOne was on the Community view of Doubles 24, ranked by Pass Difficulty, and picked Personalized, which ranks by PUMBILITY
- **WHEN** they go back
- **THEN** the page shows the Community view, ranked by Pass Difficulty
- **AND** going forward shows the Personalized view, ranked by PUMBILITY

#### Scenario: the tab in a folder the mix does not hold
- **GIVEN** Phoenix 2 holds no Singles 29 chart
- **WHEN** a visitor opens `/TierLists/Single/29` with Phoenix 2 in view
- **THEN** the tab reads "PIU Tier List"

### Requirement: TIERS-002 Older addresses answer with a permanent redirect
The addresses in the table MUST answer with a permanent redirect (301) to `/TierLists/{type}/{level}`, carrying a
non-blank `TierListType` along as it was given.

| Address | Redirected to |
|---|---|
| `/ChartSkills`, `/PersonalizedTierList`, `/TierLists/Old`, in any letter case | `/TierLists/{type}/{level}` |
| `/TierLists` with a `Difficulty` or `ChartType` parameter | the same |
| `ChartType` | any chart type's name in any letter case, written back as the type's name; missing or unreadable reads `Double` |
| `Difficulty` | a whole number from 1 to 29; missing or anything else reads `18` |

#### Scenario: an old bookmark
- **GIVEN** a visitor kept a bookmark from before the path addresses
- **WHEN** they open `/TierLists?Difficulty=20&ChartType=Double&TierListType=Score`
- **THEN** the site answers 301 to `/TierLists/Double/20?TierListType=Score`

#### Scenario: the retired page's name
- **GIVEN** any visitor
- **WHEN** they open `/ChartSkills`
- **THEN** the site answers 301 to `/TierLists/Double/18`

### Requirement: TIERS-003 One folder picker for type and level
The folder picker MUST choose the folder type and its level in one panel that stays open while the type is switched,
offering the mix's folders and levels as CATALOG-008 and CATALOG-009 say, with ◄ and ► stepping to the nearest level
of the same type that is not greyed out. Choosing a folder MUST keep the list picked under Ranked by when the new
folder offers it (see TIERS-005), and otherwise fall to Pass Difficulty. While Ranked by is PUMBILITY, the folders
that list cannot answer for MUST be greyed out and skipped as PMBTL-013 says; under every other list no folder is
greyed out.

#### Scenario: stepping keeps the list
- **GIVEN** a visitor views Doubles 20 on Phoenix 2 ranked by Score Difficulty
- **WHEN** they press ►
- **THEN** the page shows Doubles 21
- **AND** Ranked by still reads Score Difficulty

### Requirement: TIERS-004 Four views, and who is offered each
The page MUST offer the views in the table, as buttons in this order, or as one "View" select on a screen under 500
pixels wide, and a view not offered MUST NOT be shown.

| View | Offered | The sections are |
|---|---|---|
| Community | always | the tiers of the list picked under Ranked by, read over the community (see CTIER-001) |
| Personalized | where PERSTL-001 offers it | the tiers of the list picked under Ranked by, read over players like the viewer (see PERSTL-002) |
| My Scores | always | the sections picked under Grouped by (see TIERS-010) |
| Speed | where SPEED-006 offers it | the folder's Speed bands (see SPEED-007) |

#### Scenario: a signed-out visitor
- **GIVEN** a visitor is not signed in, on Phoenix 2
- **WHEN** they open the Doubles 20 tier list
- **THEN** the views offered are Community and My Scores, and Speed where the folder has bands
- **AND** Personalized is not offered

### Requirement: TIERS-005 Ranked by and Shown Difficulty pick the list
On the Community and Personalized views a "Ranked by" select MUST pick the list the sections are made of, and on
My Scores and Speed a "Shown Difficulty" select MUST pick the list each card is marked with instead (see TIERS-014),
each offering, in the table's order, the options its column marks. Ranked by MUST open on the list the address's
`TierListType` names, read in any letter case, else on the viewer's remembered list (see TIERS-025), else on Pass
Difficulty; an address value naming no list MUST be ignored, and a remembered value naming none MUST read as Pass
Difficulty. A list the folder or mix does not offer MUST fall to Pass Difficulty (see TIERS-003), and one the view does
not offer to the view's first option, the address then rewritten. On a mix with legacy scoring neither select MUST be
shown (see TIERS-021).

| Option | What it ranks a chart by | Community | Personalized | Shown Difficulty | `TierListType` |
|---|---|---|---|---|---|
| PUMBILITY | how many players keep the chart in their PUMBILITY top 50 (see PMBTL-003) | where PMBTL-001 offers it | yes (see PERSTL-002) | where PMBTL-001 offers it | `PUMBILITY` |
| Pass Difficulty | how many players pass it, weighed by who they are (see CTIER-014) | yes | no | yes | `Pass` |
| Score Difficulty | how well players score on it against their other charts (see CTIER-009) | yes | yes (see PERSTL-003) | yes | `Score` |
| Personalized PUMBILITY, Personalized Score | the two lists above read over players like the viewer | no | no | where PERSTL-007 offers them | `PUMBILITY`, `Score` |
| Chabala | a fixed list kept from the past (see CTIER-004) | where CTIER-003 offers it | no | where CTIER-003 offers it | `Chabala` |
| PG | how many players near the level take a Perfect Game on it (see CTIER-016) | yes | no | yes | `PG` |

#### Scenario: an address that names an unknown list
- **GIVEN** a visitor has no remembered list
- **WHEN** they open `/TierLists/Double/21?TierListType=Popularity` on Phoenix
- **THEN** the folder is ranked by Pass Difficulty
- **AND** the address reads `/TierLists/Double/21?TierListType=Pass`

#### Scenario: the address wins over the remembered list
- **GIVEN** PlayerTwo last left the page ranked by PG on Phoenix 2
- **WHEN** they open `/TierLists/Double/21?TierListType=score`
- **THEN** the folder is ranked by Score Difficulty

### Requirement: TIERS-006 The tier scale and its names
A list MUST place each chart in one of eight tiers, easiest first: "1+ Level Easier", "Very Easy", "Easy", "Medium",
"Hard", "Very Hard", "1+ Level Harder", and "Not Rated" for a chart the list gives no tier, with two exceptions: on
the Chabala list a chart with no tier MUST read "Subjective", the same word in every language, and the PUMBILITY lists
MUST name the seven tiers their own way, best first (see PMBTL-004). On the Community and Personalized views the
sections MUST be the tiers, easiest first and the chart with no tier last, each section wearing its tier's difficulty
color (see THEME-009), or under PUMBILITY its rarity color (see THEME-010). In every view a section MUST be shown only
while a chart in it passes the filters.

#### Scenario: an empty tier
- **GIVEN** the Doubles 20 folder's Pass Difficulty list holds Easy, Hard and 1+ Level Easier charts and no Medium one
- **WHEN** a visitor opens it on the Community view
- **THEN** the sections read "1+ Level Easier", "Easy", "Hard"
- **AND** there is no "Medium" section

### Requirement: TIERS-007 How a spread of values becomes tiers
Where a list is cut from one value per chart across a folder - higher meaning easier - a chart valued at zero MUST be
Not Rated, and every other chart MUST take its tier from where its value sits against the mean and the population
standard deviation of every chart's value handed in, zeros included, as the table says. The My Scores Score and Age
groupings (see TIERS-010), the Pass and PG lists (see CTIER-013) and Personalized Score Difficulty (see PERSTL-003) are
cut this way.

| The value is | Tier |
|---|---|
| zero | Not Rated |
| below the mean less 1.5 deviations | 1+ Level Harder |
| from there, below the mean less 1 deviation | Very Hard |
| from there, below the mean less half a deviation | Hard |
| from there, below the mean plus half a deviation | Medium |
| from there, below the mean plus 1 deviation | Easy |
| from there, below the mean plus 1.5 deviations | Very Easy |
| the mean plus 1.5 deviations or more, which is every chart when all the values are the same | 1+ Level Easier |

#### Scenario: a folder of four values
- **GIVEN** a folder's four charts are valued 10, 20, 30 and 40, a mean of 25 and a deviation of about 11.2
- **WHEN** the folder is cut into tiers
- **THEN** the chart valued 10 is Very Hard and the chart valued 40 is Very Easy
- **AND** the charts valued 20 and 30 are Medium

### Requirement: TIERS-008 Inside a section, the picked list orders the charts
In every view, the charts inside a section MUST be ordered by their tier on the list picked under Ranked by or Shown
Difficulty, easiest first and Not Rated last, then by scoring level (see SCLVL-008), lowest first, a chart with none
counting as 0, then in the list's own order; the Speed view's "Speed not measured" section alone keeps the list's own
order (see SPEED-007).

#### Scenario: My Scores ordered by Pass Difficulty
- **GIVEN** PlayerThree's "Good" section holds a chart that is Hard and one that is Easy on Pass Difficulty
- **WHEN** they view My Scores grouped by Score, with Shown Difficulty on Pass Difficulty
- **THEN** the Easy chart comes before the Hard chart in the "Good" section

### Requirement: TIERS-009 Sections fold, and stay folded by name
A section's header MUST fold and unfold it, by a click or with Enter or Space. After its name the header MUST show
the section's own note where it has one and, for a signed-in player, "{passed} / {shown} cleared", and a header with
neither MUST show the number of charts the section shows. A folded section MUST stay folded on every folder, view and
visit for the viewer until they unfold it, keyed by its English name, or a Speed band by its band, so every section of
that name folds with it.

#### Scenario: Very Easy stays folded
- **GIVEN** PlayerFour folded "Very Easy" on Doubles 20
- **WHEN** they open Doubles 22 the next day
- **THEN** its "Very Easy" section is folded

### Requirement: TIERS-010 My Scores groups the folder by the player's own record
My Scores MUST section the folder by a "Grouped by" select with the groupings below - a visitor who is not signed in
offered Scoring level alone - each section named, ordered and filled as the table says and wearing no color of its
own. While grouped by Score Ranking the page MUST say "Score Ranking: What percent of players of comparable (+/- .5
competitive level) your score is on a chart.".

| Grouping | Sections, in order | How a chart is placed |
|---|---|---|
| Score | "Amazing", "Very Good", "Good", "Average", "Low", "Very Low", "Why Don't You Get Up and Dance, Man?", "Not Recorded" | the player's best scores in the folder, broken ones included, cut into tiers as TIERS-007 says, a higher score easier; no score is "Not Recorded" |
| Age | "Ancient", "Very Old", "Old", "Average", "New", "Very New", "Most Recent", "Not Recorded" | the days since each best was recorded, cut the same way, older first; when the folder's bests carry fewer than five different record times, every chart is "Not Recorded" |
| Score Ranking | "The Best", "90% -> 99.9%", "75% -> 90%", "50% -> 75%", "25% -> 50%", "10% -> 25%", "0 -> 10%", "Last Place", "No peer has passed it", "Broken", "Not Recorded" | where the player's best stands among their chosen peers (see PEERS-007): above 99% The Best, then each band up to its top end, 1% or below Last Place; a pass no peer has passed, a broken best and no score each in its own section |
| Scoring level | each scoring level to one decimal, lowest first, then "Not Enough Data" | the chart's scoring level (see SCLVL-008); "Not Enough Data" where the page holds none, which is every chart on a mix with legacy scoring |

#### Scenario: too few record times to age
- **GIVEN** PlayerFive's bests in Singles 19 carry four different record times between them
- **WHEN** they group My Scores by Age
- **THEN** every chart sits in one "Not Recorded" section

### Requirement: TIERS-011 The filters, and how each one matches
The "Filters" drawer, opened from the "Filters and Columns" button, MUST offer the filters below, a chart shown only
while it passes every filter set, and every filter set MUST show as a removable chip after "Applied filters:", the
button carrying their count. "Clear Filters" MUST clear them all, and when the page lists no chart, the page MUST say "No
charts match your filters" with a "Clear Filters" button. The song name filter MUST be forgotten with the page, the BPM and note count filters MUST be cleared every time a folder's list
loads, and the others MUST be remembered (see TIERS-025). A filter that is not offered MUST NOT filter, whatever was
remembered of it.

| Filter | Offered | A chart passes when |
|---|---|---|
| Song Name | always, suggesting the folder's song names | its song name contains the text, in any letter case |
| Song Type | always, several at once | its song is of a type picked |
| To Do | to a signed-in player; ticked, crossed or neither | ticked: it is on their To Do list; crossed: it is not |
| Stage Pass | to a signed-in player; ticked, crossed or neither | ticked: their best on it is a pass; crossed: it is not, unplayed included |
| R!SE Vol.1 | on a mix that offers the channel (see CHANNEL-003); ticked, crossed or neither | ticked: its song sits in R!SE Vol.1 on the mix; crossed: it does not |
| Min Letter Grade, Max Letter Grade | to a signed-in player, SSS+ first | their best on it has a score whose grade on the mix is at least the minimum and at most the maximum |
| Min BPM, Max BPM | when the folder's songs do not all share one BPM | its song has a BPM, the slowest no lower than the minimum and the fastest no higher than the maximum |
| Min Note Count, Max Note Count | when the folder's charts do not all share one note count | it has a note count within the range |
| Step Artist | always, several at once, an unnamed artist listed as "Unknown" | its step artist is one picked, in any letter case |
| Song Artist | always, several at once | its song artist is one picked, in any letter case |

#### Scenario: the unpassed To Do charts
- **GIVEN** PlayerSix has six charts on their To Do list in Doubles 22 and has passed two of them
- **WHEN** they tick To Do and cross Stage Pass
- **THEN** the four unpassed To Do charts are shown
- **AND** the chips read "To Do" and "Stage Pass" and the button's count is 2

### Requirement: TIERS-012 The Display switches
The drawer's "Display" switches MUST add to a card or a Table row what the table says, start as the table says, and
be remembered (see TIERS-025); in Compact every switch but Show Passed in Other Mixes MUST be off-limits, the drawer
saying "Not available in Compact view".

| Switch | Offered | Starts | Adds |
|---|---|---|---|
| Show Song Name | always; Comfortable only | on | the song name on the card |
| Show Step Artist | always | off | the step artist |
| Show Skills | always | on | the chart's skill chips (see SKILLS-001 and TIERS-018) |
| Show Skill Metric | while Show Skills is on | off | each chip's figure |
| Show Age | to a signed-in player | off | "{days} days ago" since their best was recorded |
| Show Passed in Other Mixes | to a signed-in player, in every density | on | the Passed in other mixes border and its legend item (see TIERS-015) |
| Show Projected Score | where PERSTL-013 offers it | off | the player's projected score on a Comfortable card, as PERSTL-013 says |

#### Scenario: turning off other mixes
- **GIVEN** PlayerSeven's Phoenix 2 cards show the Passed in other mixes border on charts passed on Phoenix
- **WHEN** they turn Show Passed in Other Mixes off
- **THEN** no card wears that border
- **AND** the legend lists "Passed" and "To Do" only

### Requirement: TIERS-013 Three densities, remembered
The page MUST offer the Comfortable, Compact and Table densities, Comfortable first, and remember the one picked for
this page alone (see TIERS-025), and a viewer who once turned on the retired Text View and picked no density since
MUST open in Table. In each of them a chart that needs a linked RISE account (see CHANNEL-015) MUST wear the RISE wordmark,
named "R!SE Vol.1", where the last table says, and no other chart MUST wear it.

| Density | Each chart shows |
|---|---|
| Comfortable | a card: the jacket with the difficulty bubble, the name, the player's score with its standing (see PEERS-011), the tier word when the view does not section by the list (see TIERS-014), what the Display switches add, and for a signed-in player a To Do bookmark |
| Compact | the jacket with the difficulty bubble and the player's grade, a dot in the tier's color when the view does not section by the list, and a tooltip naming the song, the difficulty, the border's word, the tier word, the standing and "R!SE Vol.1" where the wordmark shows |
| Table | a row: the jacket, "Song Name", "Chart", the picked list's tier when the view does not section by it, "Step Artist" and "Skills" when switched on, and for a signed-in player "Age" when switched on, "My Score", "Better Than" with the standing, and the To Do and Details buttons |

| Density | Where the RISE wordmark sits |
|---|---|
| Comfortable | the jacket's top right corner |
| Compact | the jacket's bottom left corner |
| Table | beside the song's name |

#### Scenario: Table on My Scores
- **GIVEN** PlayerEight picked Table, My Scores and Shown Difficulty on Score Difficulty
- **WHEN** they view a folder
- **THEN** each row carries a "Score Difficulty" column with the chart's tier word in its color

### Requirement: TIERS-014 Off the tier views, each chart carries the picked list's tier
On My Scores and Speed each card and row MUST carry the chart's tier on the list picked under Shown Difficulty - the
word in the tier's color on a Comfortable card and in the Table, a dot in that color on a Compact jacket - and on the
Community and Personalized views it MUST NOT, the section already saying it. On a card, a chart PUMBILITY holds no
tier for MUST carry no word or dot, where a Table row reads "Not in anyone's PUMBILITY".

#### Scenario: a card on the Score grouping
- **GIVEN** Conflict S20 is Very Hard on Pass Difficulty
- **WHEN** PlayerNine views My Scores grouped by Score, Shown Difficulty on Pass Difficulty
- **THEN** its card reads "Very Hard" in the Very Hard color

### Requirement: TIERS-015 A chart card's border
A chart card MUST wear at most one border, the first in the table that applies, a page that gives borders a meaning
of its own able to supply its own state or wear none, and the card's tooltip MUST name the border in words. On a tier
list the cards wear To Do, Passed and Passed in other mixes, and a "Passed", "To Do", "Passed in other mixes" legend
explains them on a screen 960 pixels wide or more and in Folder Stats (see FSTATS-007), the last item only while Show
Passed in Other Mixes is on. A Table row MUST instead mark its first cell, solid for a pass, dashed for To Do and for
passed in other mixes, a pass coming before To Do.

| Border | When | Tooltip |
|---|---|---|
| To Do, dashed | the chart is on the player's To Do list | "To Do" |
| the page's own state | the page supplies one | the page's word |
| Passed, solid | the player's best on the mix in view is a pass | "Passed" |
| Passed in other mixes, dashed | the chart is passed on another mix as the second table says, where the page shows it | "Passed in other mixes" |
| Played, not passed | the player's best is broken, where the page shows it | "Played, not passed" |
| none | otherwise | none |

| The mix in view | Passed in other mixes counts a pass on |
|---|---|
| Phoenix, Phoenix 2 or a mix with legacy scoring | Phoenix, Phoenix 2 or XX, the mix in view left out |
| Rise or Rise Arcade | the other of the two |

#### Scenario: a passed To Do chart
- **GIVEN** PlayerTen has passed Conflict S20 on Phoenix and has it on their To Do list
- **WHEN** they view Singles 20 on Phoenix in Comfortable
- **THEN** its card wears the To Do border and its tooltip reads "To Do"

#### Scenario: a keyboard pass
- **GIVEN** PlayerEleven passed a chart on Rise Arcade and never on Phoenix 2
- **WHEN** they view its folder on Phoenix 2
- **THEN** its card wears no Passed in other mixes border

### Requirement: TIERS-016 A signed-in player marks To Do from a card
A signed-in player MUST be able to add a chart to their To Do list, and take it off again, from its bookmark on a
Comfortable card or a Table row, the page saying "Added to ToDo List!" or "Removed from ToDo List!" and the border
following at once (see CHARTS-021); a Compact jacket MUST carry no bookmark, and a visitor who is not signed in MUST
see none.

#### Scenario: bookmarking a chart
- **GIVEN** PlayerTwelve is signed in and Altale D20 is not on their To Do list
- **WHEN** they press its card's bookmark
- **THEN** the page says "Added to ToDo List!"
- **AND** the card wears the To Do border

### Requirement: TIERS-017 A chart opens its details
Pressing a chart's jacket, the strip over it or a Compact jacket, or a Table row's jacket or Details button, MUST open
Chart Details on that chart, on the mix in view and on its World board (see DETAILS-001 and DETAILS-010), and a jacket
MUST be pressed with Enter or Space too; pressing the player's score MUST open its standing instead (see PEERS-012), and
a source's line there MUST open Chart Details on that source's board. A score recorded from the dialog MUST show on the
page as soon as it is saved.

#### Scenario: a score recorded from the dialog
- **GIVEN** PlayerThirteen has no score on Altale D20
- **WHEN** they record a pass of 965,000 from its Chart Details on the tier list
- **THEN** the card shows 965,000 and wears the Passed border

### Requirement: TIERS-018 Ranked by Chabala shows the Chabala list's own tags
While Ranked by or Shown Difficulty is Chabala, a chart's own skill chips MUST give way to the hand-made skill tags
kept with the Chabala list: a Table row's Skills column MUST show them, uncolored, a chart with none showing nothing,
and a card MUST show no chips. The page MUST link "Original Chabala Tier List" to the original list for the folder,
opening in a new tab. Every other list MUST show the chart's own skill chips (see SKILLS-001).

#### Scenario: a tagged chart
- **GIVEN** the Chabala list's tags for a Singles 22 chart are Twist and Bracket
- **WHEN** a visitor views Singles 22 on Phoenix ranked by Chabala, in Table with Show Skills on
- **THEN** its row's Skills column reads Twist and Bracket, uncolored, in place of its skill chips

### Requirement: TIERS-019 What a visitor who is not signed in sees
A visitor who is not signed in MUST see the lists and their sections in full, and in place of the player's own
material a card saying "Import your scores to light this folder up" with a "Login" button leading to `/Login` and an
"Import Scores" button leading to `/UploadPhoenixScores`; they MUST NOT see scores, borders, bookmarks, the folder level, Folder Stats, the cleared counts or the signed-in filters
and switches.

#### Scenario: a visitor on Doubles 18
- **GIVEN** a visitor is not signed in
- **WHEN** they open `/TierLists/Double/18`
- **THEN** the page shows the Pass Difficulty sections with each section's chart count
- **AND** it says "Import your scores to light this folder up"

### Requirement: TIERS-020 "Looking for title progress?" points at the PUMBILITY page
On Phoenix 2, Rise and Rise Arcade, a signed-in player MUST see "Looking for title progress?" with "See the PUMBILITY
page" linking to `/Pumbility/Breakdown` on a Singles or Doubles folder of level 10 or more when the PUMBILITY pool of
that type still has a title rung above it (see TITLE-004), and either the pool holds fewer than 50 charts or a chart
of the folder's level at SSS+ on a Perfect Game - a single priced one level up - would be worth more than the pool's
50th; anywhere else it MUST NOT. Its × MUST hide it on every folder and visit for that viewer, and it MUST NOT flash
before that is known.

#### Scenario: a folder beneath the pool
- **GIVEN** PlayerFourteen's Phoenix 2 doubles pool's 50th chart is worth more than a D14 at SSS+ on a Perfect Game
- **WHEN** they open Doubles 14 on Phoenix 2
- **THEN** the page does not say "Looking for title progress?"

### Requirement: TIERS-021 A mix with legacy scoring shows its Community Rating
With a mix with legacy scoring in view, the page MUST rank every folder by the Community Rating (see TIERS-022) with
no Ranked by or Shown Difficulty select and no Personalized view, and when no chart of the mix has a rating, or the mix
has no charts, it MUST say "Tier lists for XX and older coming soon" and show nothing else. The folder MUST be the one
last shown to this viewer, otherwise Doubles 18, and when the mix has no chart in that folder, the mix's Singles or
Doubles folder with the most charts; when the page opens, the address's folder, level and `TierListType` MUST NOT be
read, and the address MUST NOT be rewritten. A signed-in player's cards MUST show their best's letter grade and the
Passed and To Do borders, and the Table's tier column, where shown, MUST read "Community Rating".

#### Scenario: a remembered folder Prime does not have
- **GIVEN** Prime's charts carry stored ratings, and PlayerFifteen last viewed Doubles 28, which Prime does not have
- **WHEN** they open `/TierLists` with Prime in view
- **THEN** the page shows Prime's folder with the most charts, ranked by the Community Rating

### Requirement: TIERS-022 The Community Rating reads the stored difficulty votes
The Community Rating MUST place each chart by its stored votes' rating on the mix (see TIERS-023), less the chart's
level plus a half, as the table says, a chart with no stored rating Not Rated; inside a tier, a higher difference
MUST come first, then song name in any letter case.

| Rating less (level + 0.5) | Tier |
|---|---|
| -0.75 or less | 1+ Level Easier |
| above -0.75, up to -0.375 | Very Easy |
| above -0.375, up to -0.125 | Easy |
| above -0.125, below 0.125 | Medium |
| from 0.125, below 0.375 | Hard |
| from 0.375, below 0.75 | Very Hard |
| 0.75 or more | 1+ Level Harder |

#### Scenario: a chart voted a level harder
- **GIVEN** an XX Doubles 18 chart's stored rating is 19.4
- **WHEN** a visitor views Doubles 18 with XX in view
- **THEN** the chart is in the "1+ Level Harder" section

### Requirement: TIERS-023 The stored difficulty votes are kept, and no one can add one
PIU Scores MUST keep the votes in the table, each player's own and what was stored from them, as read-only data, and
MUST NOT cast, change or work out again a vote, a stored rating or a stored placement from any page, API, command or
job.

| Kept | One per | Read by |
|---|---|---|
| Chart difficulty ratings | player, chart and mix, with the chart's stored rating, vote count and spread per mix | the Community Rating (see TIERS-022), and the chart list's Community Vote and a filter's `scoringLevel` on a mix with legacy scoring (see CHARTS-010, PQL-002) |
| Difficulty placements | chart and mix, the tier last written from a chart's stored rating, in the Community Rating's bands | `pass-difficulty` on a mix with legacy scoring (see CTIER-018), and the chart list's Community Vote (see CHARTS-010) |
| Co-op ratings | player, co-op chart and player part, with the chart's stored rating per part | the order of the co-op scores on a community's session card (see CARD-013) |
| Chart preference ratings | player, chart and mix, with the chart's stored rating per mix | nothing |

#### Scenario: new scores leave the rating as it was
- **GIVEN** an XX Doubles 18 chart's stored rating is 19.4
- **WHEN** players record new scores on it
- **THEN** its stored rating still reads 19.4

### Requirement: TIERS-024 Deleting a player's difficulty votes
The "Chart difficulty ratings", "Chart preference ratings" and "Co-op ratings" items of Your Data: Delete (see
DELDATA-006) MUST each delete every vote of that kind the player cast, on every mix, and nothing else; the charts'
stored ratings MUST NOT be worked out again, so the Community Rating, the Community Vote and the co-op order MUST read
the same afterwards. An account purge deletes all three (see PURGE-004).

#### Scenario: deleting difficulty ratings
- **GIVEN** PlayerSeventeen cast a difficulty vote on an XX Doubles 18 chart rated 19.4
- **WHEN** they delete their "Chart difficulty ratings"
- **THEN** their vote is gone
- **AND** the chart's stored rating still reads 19.4

### Requirement: TIERS-025 The page remembers a viewer's choices
The choices in the table MUST be remembered for the viewer as ACCOUNT-014 says and restored when the page next opens.
On a mix with Phoenix scoring a remembered view the page does not offer the viewer there MUST fall to Community; on a
mix with legacy scoring the remembered view MUST be restored as it was, a Speed view the folder cannot show aside (see
SPEED-006), and Ranked by MUST NOT be remembered.

| Choice | Remembered as |
|---|---|
| the folder type and level | `TierLists__ChartType`, `TierLists__Level` |
| the view, and the My Scores grouping | `TierLists__GroupBy` |
| Ranked by | `TierLists__ListType` |
| a personalized Shown Difficulty | `TierLists__ShownPersonalized` |
| the density | `Density__TierLists` |
| the folded sections | `TierLists__CollapsedTiers` |
| Show Age | `TierLists__ShowAge` |
| the other filters and Display switches | `ChartSkills__Settings` |
| the title progress pointer's × | `TierLists__TitlePointerDismissed` |

#### Scenario: a view no longer offered
- **GIVEN** PlayerEighteen last left the page on Personalized, on Doubles 20 of Phoenix 2
- **WHEN** they open `/TierLists/CoOp/2`
- **THEN** the page opens on Community

### Requirement: TIERS-026 Loading, and a list that changed since
While a folder's list loads, on every view, the page MUST show "Compiling your personalized tier list.", with the folder
picker, the View, Ranked by and Shown Difficulty selects and Download off. While the plain list of TIERS-028 shows, that
sentence, the picker, the selects and Download MUST NOT show at all. A chart a list names that the folder does not hold
MUST be left out without a word. On a mix with Phoenix scoring the list a folder shows MUST be read once and kept for up
to six hours, or until an hour passes without it being read, and for a minute only when it found nothing under PUMBILITY;
a change to a list therefore shows on the page within six hours.

#### Scenario: a rebuild after a visit
- **GIVEN** a visitor viewed Doubles 20 ranked by Pass Difficulty at 10:00 UTC, and the list was rebuilt at 10:30 UTC
- **WHEN** they open Doubles 20 again at 16:30 UTC
- **THEN** the sections show the rebuilt list

#### Scenario: a visitor's first moments on a folder
- **GIVEN** a visitor who is not signed in has opened `/TierLists/Double/20`
- **WHEN** the live connection comes up and the folder's list is still loading
- **THEN** the page still shows the plain list of TIERS-028
- **AND** it shows no folder picker, no select and no Download

### Requirement: TIERS-027 What a player without a linked RISE account is not shown
For a signed-in player who does not count as linked (see CHANNEL-015), the page MUST leave out of its list each chart that
needs a linked RISE account and that they have no score on, unless the R!SE Vol.1 filter is ticked or crossed (see
TIERS-011), which then decides alone. While it leaves out any that the page's other filters would show, {n} of them, the
folder's completion MUST carry an asterisk, and a line under the folder bar MUST read "* {n} R!SE Vol.1 charts aren't
listed. They need a linked RISE account.", or "* 1 R!SE Vol.1 chart isn't listed. It needs a linked RISE account.", with a
"Show them" button, which MUST turn on the player's "RISE linked" switch (see ACCOUNT-018) and list them. The folder bar,
Folder Stats and every tier MUST be the same whether the charts are listed or not.

#### Scenario: a folder that hides two
- **GIVEN** PlayerNineteen does not count as linked, and Doubles 20 of Phoenix 2 holds Skybound and The Last Stand, two R!SE Vol.1 songs they have no score on
- **WHEN** they open `/TierLists/Double/20` with Phoenix 2 in view
- **THEN** neither is listed
- **AND** the completion carries an asterisk and the line reads "* 2 R!SE Vol.1 charts aren't listed. They need a linked RISE account."

#### Scenario: showing them
- **GIVEN** PlayerNineteen reads that line
- **WHEN** they press "Show them"
- **THEN** both are listed, each wearing the RISE wordmark
- **AND** their "RISE linked" switch reads on

### Requirement: TIERS-028 The first response carries the list for a visitor who is not signed in
The first response to a visitor who is not signed in MUST carry what the table says, as plain text and links, for the mix
in view. A folder's list MUST be the Community view's sections ranked by Pass Difficulty, in the order of TIERS-006 and
TIERS-008 by scoring levels up to an hour old, whatever list the address names or the viewer was last shown. It MUST NOT
carry any of it on a mix with legacy scoring, for a folder the mix in view does not hold (see CATALOG-008), or for a
signed-in player, who would see another list first. The page the other requirements describe - on `/TierLists`, the
folder TIERS-001 opens - MUST take the plain list's place once it has its own list to show, but a reader who has scrolled
into the plain list MUST keep it until they are back at its top. A reload MUST start at the top.

| Address | Carries |
|---|---|
| `/TierLists` | the heading "Tier Lists", the mix's name, and a link to every folder the mix holds, grouped as the folder picker groups them, lowest level first |
| `/TierLists/{folder}/{level}` | the heading "{folder} Tier List", the folder written as CATALOG-009 says, and the mix's name; each section under a heading of its tier's name, holding its charts as links to their pages (see CPAGE-001), each by its song's name; then links to `/TierLists` and to the same type's folders one level below and one above, where the mix holds them |

#### Scenario: a reader that runs no script
- **GIVEN** Phoenix 2's Singles 20 folder, ranked by Pass Difficulty, holds two Easy charts and one Hard chart
- **WHEN** a reader that runs no script requests `/TierLists/Single/20` with Phoenix 2 in view
- **THEN** the answer's heading reads "S20 Tier List", with "Easy" over two links to chart pages and "Hard" over one
- **AND** it links to `/TierLists/Single/19` and `/TierLists/Single/21`

#### Scenario: the way to every folder
- **GIVEN** Phoenix 2 holds Singles, Doubles and CoOp folders
- **WHEN** a reader that runs no script requests `/TierLists` with Phoenix 2 in view
- **THEN** the answer links to every one of them

#### Scenario: every folder first, then the last one
- **GIVEN** a visitor who is not signed in last viewed Singles 18
- **WHEN** they open `/TierLists`
- **THEN** it shows a link to every folder, and then the Singles 18 folder in their place

#### Scenario: a visitor who has started reading
- **GIVEN** a visitor who is not signed in has scrolled into the plain list of `/TierLists/Double/20`
- **WHEN** the live page has its list
- **THEN** the plain list stays, and the live page takes its place once they are back at its top

#### Scenario: scoring levels measured again
- **GIVEN** a visitor opened Doubles 20 at 05:00 UTC, and its charts' scoring levels were measured again at 05:10 UTC
- **WHEN** another visitor opens it at 05:30 UTC
- **THEN** the plain list orders each section by the levels from before 05:10 UTC, and the live page by the new ones

#### Scenario: a signed-in player
- **GIVEN** PlayerOne is signed in and last viewed the Personalized view
- **WHEN** they open `/TierLists/Single/20`
- **THEN** no Community list shows before their own
