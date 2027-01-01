---
prefix: CHARTS
claims:
  routes: [/Charts]
  api: [GET StepArtists, GET Chart, GET Record]
---
# Charts - search and filter a mix's charts, and your Favorites and To Do lists

## Purpose

`/Charts` is the whole catalog of the mix in view as a list anyone can search: cards, a Compact sheet of jackets or a
Table, narrowed by the Filters drawer, sorted from the Sort menu and written into the address so a search can be shared.
A result opens the chart's details in a dialog. A signed-in player also sees their own best on every chart, can record
a score from a card, and keeps two lists of charts, Favorites and To Do, which this spec owns for every page that reads
them. The chart list never shows another mix's charts; the mix in view, the chart details dialog, the Record Score form
and the Export CSV dialog have specs of their own.

## Requirements

### Requirement: CHARTS-001 The chart list is the mix in view's catalog
`/Charts` MUST list, for anyone, every chart the mix in view holds (see CATALOG-004) but its ghost charts (see
GHOST-002), whichever mix is in view (see
CURMIX-007), under the title "Charts" and the mix's name, with the count "{n} charts" for the charts that match the
search; the mix MUST NOT appear as a filter or a chip.
Results MUST come 24 to a page with a pager when there is more than one page, and an address naming a page past the
last MUST show the last page instead. A search that matches nothing MUST say "No charts match these filters" and offer
Clear all. What it shows until its live connection is up is in CHARTS-025, and its head in SEO-018.

#### Scenario: a first look
- **GIVEN** a visitor's mix in view is Phoenix 2, whose catalog holds 1,234 charts
- **WHEN** they open `/Charts`
- **THEN** the page reads "Charts", "Phoenix 2" and "1,234 charts"
- **AND** the first 24 charts are listed, with a pager

#### Scenario: an old shared link past the end
- **GIVEN** a search matches 30 charts, two pages of results
- **WHEN** a visitor opens it with `Page=9`
- **THEN** the second page is shown

### Requirement: CHARTS-002 The address carries the whole search
Every filter, the sort and the page MUST be read from the query string when `/Charts` loads and written back to the
address on every change, as a new step in the browser's history and without reloading the page, so the address opens
the same search for anyone; only values that differ from the default MUST be written. Going back or forward through
those steps MUST show the search the address then holds, in the list, the chips and the Filters drawer alike, without the
page loading again and without a new step. A list MUST be comma separated. A name from a fixed set - a chart type,
song type, channel, debut mix, slot, rung, plate, score state, list, grade or sort - MUST be read in any letter case,
and one that names nothing in its set MUST be dropped; artists, badges and versions are kept as written. A key about
the player's own scores or lists MUST be ignored for a visitor who is not signed in.

| Key | Holds |
|---|---|
| `Song` | the Song name contains text |
| `LevelMin`, `LevelMax` | the level range, whole levels |
| `Type` | chart types: `Single`, `Double`, `SinglePerformance`, `DoublePerformance`, `CoOp`, `HalfDouble` |
| `CoOp` | co-op player counts, 2 to 5 |
| `SongType` | `Arcade`, `ShortCut`, `FullSong`, `Remix` |
| `Channel` | `Original`, `KPop`, `WorldMusic`, `JMusic`, `Xross`, `RiseVol1` |
| `Artist`, `StepArtist` | song artists and step artists, by name |
| `BpmMin`, `BpmMax`, `NpsMin`, `NpsMax` | BPM and NPS ranges |
| `NoteMin`, `NoteMax` | the note count range |
| `DurMin`, `DurMax` | the duration range, in seconds |
| `Badges` | PIU Center badges, by key |
| `DebutMix` | debut mixes |
| `Version`, `Debut` | the versions picked, and `1` for Debuts only |
| `Slots` | Legacy Difficulty slots |
| `PassDiff`, `ScoreDiff`, `Vote` | Pass Difficulty, Score Difficulty and Community Vote rungs, `Overrated` to `Underrated` |
| `SlMin`, `SlMax` | the scoring level range |
| `PhxPlate`, `PhxMin`, `PhxMax`, `PhxGrade` | plates, the Phoenix score range, and a lowest Phoenix letter grade |
| `LegGrade` | a lowest legacy letter grade |
| `RecFrom`, `RecTo` | the recorded date range, written `yyyy-MM-dd` |
| `Saved` | `Favorites`, `ToDo` |
| `State` | `Unplayed`, `Played`, `Passed`, `Failed` |
| `Sort`, `Dir` | the sort, and `asc` or `desc` when it differs from the sort's own direction (see CHARTS-013) |
| `Page` | the page, 1 when missing or below 1 |

#### Scenario: a shared search
- **GIVEN** a visitor's mix in view is Phoenix
- **WHEN** they open `/Charts?LevelMin=20&LevelMax=20&Type=Double&Song=wire`
- **THEN** the list holds Phoenix's D20 charts whose song names contain "wire"
- **AND** the chip row reads "Song Name: “wire”", "Level 20" and "Double"

#### Scenario: back through the pages
- **GIVEN** a visitor opened `/Charts`, went to page 2 and then to page 3
- **WHEN** they go back
- **THEN** the second page is shown and the address reads `/Charts?Page=2`
- **AND** going back once more shows the first page with no filter

### Requirement: CHARTS-003 Older addresses still land on the chart list
`GET StepArtists`, in any letter case, `GET Chart` with no chart id, and `GET Record` MUST answer a permanent redirect
to `/Charts`, without their query string, and `/Charts` MUST read the old page's query keys as the table says when the
new key is absent; the page MUST write only the new keys back.

| Old key | Read as |
|---|---|
| `Difficulty` | both `LevelMin` and `LevelMax` |
| `ChartType` | `Type` |
| `SongName` | `Song`, a contains match |
| `SongArtist` | `Artist` |
| `ScoreState` | `State`: `passed` is Passed, `broken` and `notpassed` are Failed, `ungraded` is Unplayed |

#### Scenario: the retired step artists page
- **GIVEN** a bookmark of `/StepArtists`
- **WHEN** a visitor opens it
- **THEN** the answer is a permanent redirect to `/Charts`

#### Scenario: an old chart list link
- **GIVEN** a visitor's mix in view is Phoenix
- **WHEN** they open `/Charts?Difficulty=20&ChartType=Double`
- **THEN** the list holds Phoenix's D20 charts
- **AND** the address now reads `LevelMin=20&LevelMax=20&Type=Double` the next time the search changes

### Requirement: CHARTS-004 The applied filters read as chips
Every applied filter MUST show above the results as removable chips reading as the table says, and removing a chip
MUST drop what it reads and return to the first page; a sort other than Level, highest first, MUST show as a chip
reading "⇅ {sort} ↓" or "↑", whose removal returns to Level, highest first, except in Table density, where the sorted
column carries it (see CHARTS-018). From two chips on, the sort's included, Clear all MUST be offered, and it MUST drop
the sort and every filter but Version and Debuts only, which it leaves in place. The Filters button MUST carry the
number of chips other than the sort's. A lowest Phoenix letter grade (`PhxGrade`) MUST narrow the search with no chip,
no count and no control of its own; Clear all drops it.

| Filter | Its chips |
|---|---|
| Song name contains | "Song Name: “{text}”" |
| Level | "Level {n}" for one level, otherwise "Level {low}–{high}", an open end written 1 or 29 |
| Chart Type, co-op players | one per pick: "Single", "Double", "Single Performance", "Double Performance", "Co-Op" or "Half-Double"; "Co-Op ×{n}" |
| Song Type, Channel, Legacy Difficulty, Score State | one per pick, its name (a channel's as CHANNEL-010 says) |
| Song Artist, Step Artist | one per pick: the name; "Step Artist: {name}" |
| BPM, NPS, Note Count, Duration, Scoring level, Phoenix score, Recorded | one chip: "BPM", "NPS", "Notes", "Duration", "Scoring level", "Score" or "Recorded", then "{low}–{high}", "≥ {low}" or "≤ {high}" |
| Skills | one per pick: the badge's English name (see SKILLS-022), or its key until the drawer has first been opened |
| Debut mix, Debuts only, Version | "Debut: {mix}" per pick; "Debuts only"; the versions as VERSION-010 says |
| Pass Difficulty, Score Difficulty, Community Vote | one per rung the range covers: "Pass: {rung}", "Score: {rung}", "Community Vote: {rung}" |
| Phoenix plate | one per pick, the award's shorthand on the mix in view (see PSCALC-004, PSCALC-005) |
| Legacy grade | "Legacy grade ≥ {letter}" |
| Favorites / To Do | "Favorites", "To Do" |

#### Scenario: two filters and a sort
- **GIVEN** PlayerOne has narrowed `/Charts` to Double and to level 20, sorted by BPM
- **WHEN** they look at the chip row
- **THEN** it reads "⇅ BPM ↓", "Level 20", "Double" and Clear all
- **AND** the Filters button counts 2

### Requirement: CHARTS-005 The Filters drawer opens on the everyday filters
The Filters drawer MUST always hold Song name contains, the Level range and the Chart Type chips, and for a signed-in
player the Score State chips; picking Co-Op MUST add a row of player-count chips, ×2 to ×5. The drawer MUST close from
its header's ✕ and from the Close button at its foot.

#### Scenario: co-op player counts
- **GIVEN** a visitor has opened the Filters drawer on Phoenix
- **WHEN** they pick the Co-Op chip
- **THEN** a row of player-count chips appears under the chart types

### Requirement: CHARTS-006 More filters keeps the ones you pick
The drawer's More filters list MUST offer the filters below that the mix in view and the viewer can use, and the drawer
MUST show the filters picked there, under the headings Content, Mix scope, Community intelligence and My data. The picks
MUST be remembered for the viewer as the `Charts__ShownFilters` choice (see ACCOUNT-014). Unpicking a filter that is
narrowing the search MUST clear it, and a filter the address carries MUST show whether or not it was picked.

| Filter | Offered |
|---|---|
| Song Type, Song Artist, Step Artist, Skills, Debut mix, Pass Difficulty, Score Difficulty | always |
| Channel | once some song of the mix has a channel on it (see CHANNEL-010) |
| BPM, NPS, Note Count, Duration | once some chart of the mix has the value; the slider shows once the values differ |
| Version | once the mix has more than one version and some chart carries one (see VERSION-009) |
| Legacy Difficulty | once a chart in the search has a slot, or a slot is picked |
| Community Vote | on a mix with legacy scoring |
| Scoring level | on a mix with Phoenix scoring |
| Favorites / To Do, Recorded | to a signed-in player |
| Phoenix plate | to a signed-in player, on a mix with Phoenix scoring, one chip for each award the mix hands out (see PSCALC-003) |
| Phoenix score | to a signed-in player, on a mix with Phoenix scoring |
| Legacy grade | to a signed-in player, on a mix with legacy scoring |

#### Scenario: unpicking a filter in use
- **GIVEN** PlayerTwo's drawer shows BPM, and the search is narrowed to BPM 150–180
- **WHEN** they unpick BPM from More filters
- **THEN** the BPM chip is gone and the search no longer narrows by BPM
- **AND** the next time they open `/Charts` the drawer does not show BPM

#### Scenario: a link that carries a long-tail filter
- **GIVEN** PlayerTwo has never picked Step Artist
- **WHEN** they open `/Charts?StepArtist=FEFEMZ`
- **THEN** the drawer shows the Step Artist filter with FEFEMZ picked

### Requirement: CHARTS-007 A chip facet counts what each choice would give
Every chip facet - Chart Type, co-op players, Song Type, Channel, Score State, Skills, Debut mix, Version and Legacy
Difficulty - MUST count beside each chip, as "(n)", the charts it would match with every other filter applied and its
own facet lifted, and every one but Skills MUST hide a chip that would match none unless it is picked (the Skills cloud
keeps every badge, see CHARTS-009). Picking several chips of one facet MUST match a chart that fits any of them.

#### Scenario: counts with a type picked
- **GIVEN** Phoenix's level 22 holds 30 singles and 25 doubles, and the search is narrowed to level 22 and Single
- **WHEN** a visitor looks at the Chart Type chips
- **THEN** they read "Single (30)" and "Double (25)"

### Requirement: CHARTS-008 How the content filters match
Each content filter MUST keep a chart as the table says, and a chart without the value a filter reads MUST be left out
while that filter is set.

| Filter | Keeps a chart when |
|---|---|
| Song name contains | its song's name contains the text, in any letter case, spaces at either end ignored |
| Level | its level on the mix in view is in the range, ends included |
| Chart Type | its type is one picked |
| Co-op players | it is a co-op chart for a picked number of players |
| Song Type | its song's type is one picked |
| Channel | its song's channel on the mix in view is one picked (see CHANNEL-010) |
| Song Artist, Step Artist | its song artist, or its step artist, is one picked, in any letter case |
| BPM | its song's BPM, or any part of a changing BPM, falls in the range |
| NPS | its PIU Center NPS is in the range |
| Note Count | its note count is in the range |
| Duration | its song's length is in the range |
| Skills | one of PIU Center's own picks for it (`top3:`, see PIUC-010) is one picked |
| Debut mix | the mix it first appeared in is one picked |
| Version | the version of the mix in view it arrived in is one picked (see VERSION-008) |
| Debuts only | it first appeared on the mix in view |
| Legacy Difficulty | its slot is one picked |

#### Scenario: a song with a changing BPM
- **GIVEN** a song's BPM runs from 120 to 200
- **WHEN** a visitor narrows the search to BPM 180–220
- **THEN** that song's charts are kept

#### Scenario: no NPS on file
- **GIVEN** PIU Center has no NPS for a chart
- **WHEN** a visitor narrows the search to NPS 5–8
- **THEN** that chart is left out

### Requirement: CHARTS-009 The pickers for artists, skills and debut mixes
The Song Artist and Step Artist boxes MUST offer the mix's names in alphabetical order, each with its chart count as
"Name (n)", narrowed as the viewer types, and each pick MUST become a chip of its own; one name in two letter cases is
one artist. The Skills cloud MUST list every badge PIU Center has picked for any chart, the mix in view's or not,
grouped by family and by name within it, a badge with no family last (see SKILLS-023), each with its count where a
chart in the search wears it, under the note "highlighted only". The Debut mix chips MUST be grouped as the table
says; no group holds Rise Arcade, where no chart debuted.

| Group | Mixes |
|---|---|
| Modern | Phoenix 2, Rise, Phoenix, XX |
| Prime | Prime 2, Prime |
| Pro & Infinity | Infinity, Pro 2, Pro |
| Fiesta | Fiesta 2, Fiesta EX, Fiesta |
| Exceed & NX | NX Absolute, NX2, NX, Zero, Exceed 2, Exceed |
| Classic | The Prex 3 down to The 1st Dance Floor |

#### Scenario: an artist in two spellings
- **GIVEN** Phoenix holds three charts by "BanYa" and two by "Banya"
- **WHEN** a visitor types "ban" into the Song Artist box
- **THEN** one entry is offered, counting 5 charts

#### Scenario: charts that debuted on Rise
- **GIVEN** a visitor views `/Charts` on Rise with the Filters drawer open
- **WHEN** they pick Rise under Debut mix
- **THEN** only charts that debuted on Rise are listed

### Requirement: CHARTS-010 How the community filters match
On a mix with Phoenix scoring the community filters MUST read each chart's Pass Difficulty, Score Difficulty and scoring
level on the mix in view, and on a mix with legacy scoring its Community Vote rung (see TIERS-023); each MUST keep a
chart whose value is in the chosen range, and leave out a chart with no value while it is set. Pass Difficulty and Score
Difficulty are offered on every mix, but no chart on a mix with legacy scoring carries either, so on such a mix either
one, once set, MUST keep no chart. A tier range MUST run over the seven rungs Overrated, Very Easy, Easy, Medium, Hard,
Very Hard and Underrated, and spanning all seven MUST be no filter. Each chart's tier and scoring level are its
community tier lists' and its scoring level's own (see CTIER-001, SCLVL-008).

#### Scenario: an unranked chart
- **GIVEN** a Phoenix chart has no Pass Difficulty yet
- **WHEN** a visitor narrows Pass Difficulty to Hard – Underrated
- **THEN** that chart is left out

#### Scenario: Pass Difficulty on an older mix
- **GIVEN** a visitor's mix in view is XX
- **WHEN** they narrow Pass Difficulty to Hard – Underrated
- **THEN** the page says "No charts match these filters"

### Requirement: CHARTS-011 Your own scores filter on the mix's own scoring
The My data filters MUST be offered only to a signed-in player and MUST judge each chart by the player's best on it on
the mix in view; on a mix with Phoenix scoring only the Phoenix filters apply and on a mix with legacy scoring only the
legacy grade does, so a filter of the other kind left in the address keeps no chart when it is the only kind set, and is
ignored beside one of the mix's own.

| Filter | Keeps a chart when the player's best on it |
|---|---|
| Score State: Unplayed | does not exist |
| Score State: Played | exists |
| Score State: Passed | exists and is a pass |
| Score State: Failed | exists and is broken |
| Phoenix plate | carries a plate picked |
| Phoenix score | is in the range, 0 to 1,000,000 |
| Phoenix letter grade (`PhxGrade`) | earns that grade or better on the mix in view |
| Legacy grade | is that letter or better, F up to SSS |
| Recorded | was recorded on a day in the range, whole UTC days, ends included |

#### Scenario: everything not yet beaten
- **GIVEN** PlayerThree is signed in on Phoenix and has passed 40 of level 21's 60 charts and failed 5
- **WHEN** they pick level 21 and the Score State chips Unplayed and Failed
- **THEN** the list holds the 20 charts they have not passed

#### Scenario: a plate filter on a legacy mix
- **GIVEN** PlayerThree's mix in view is XX
- **WHEN** they open `/Charts?PhxPlate=PerfectGame`
- **THEN** the page says "No charts match these filters"

### Requirement: CHARTS-012 A range runs over the mix's own values, and an end filters nothing
Each range filter MUST run over the track the table gives and MUST apply when a thumb is released; a thumb left at its
own end of the track MUST set no bound, so a range at both ends is no filter and shows no chip.

| Range | Track | Step |
|---|---|---|
| Level | 1 to 29 | 1 |
| BPM | the mix's slowest to fastest BPM, whole numbers | 1 |
| NPS | the mix's lowest to highest NPS, whole numbers | 1 |
| Note Count | the mix's fewest to most notes | 10 |
| Duration | the mix's shortest to longest song, read as m:ss | 5 seconds |
| Scoring level | the mix's lowest to highest scoring level, whole numbers; 1 to 29 when it has none | 1 |
| Phoenix score | 0 to 1,000,000, each end named by the grade it earns on the mix in view | 5,000 |
| Pass Difficulty, Score Difficulty, Community Vote | Overrated to Underrated | one rung |

#### Scenario: dragging back to the end
- **GIVEN** the search is narrowed to BPM 150 and up, on a mix whose fastest song is 300 BPM
- **WHEN** the visitor drags the lower thumb back to the slowest BPM and releases it
- **THEN** the BPM chip is gone and every chart is matched again by BPM

### Requirement: CHARTS-013 The sorts and the way each one runs
The Sort menu MUST offer the sorts below, a visitor who is not signed in never seeing My grade or My recent, and picking
a sort MUST order the list in its own direction first, while picking the sort in use MUST reverse it. Charts that tie
MUST follow in song-name order, any letter case, and a chart without the value a sort reads MUST come last in either
direction where the table says so. The page MUST open on Level, highest first.

| Sort | Orders by | First direction |
|---|---|---|
| Level | level, then within a level its scoring level on a mix with Phoenix scoring or its Community Vote rating on a mix with legacy scoring, a chart with neither counting as the middle of its level | highest first |
| Scoring level | scoring level (see SCLVL-008), or on a mix with legacy scoring the Community Vote rating; none last | highest first |
| Popularity | how many players have a score on the chart on the mix in view (see CSTATS-001) | most first |
| Pass Difficulty | the Pass Difficulty rung, none last, so on a mix with legacy scoring song name alone (see CHARTS-010) | Underrated first |
| Newest content | the mix the chart first appeared in, then its first version there; an unknown version last within its mix | oldest first |
| Name | song name | A to Z |
| BPM | the fastest BPM; none last | fastest first |
| NPS | NPS; none last | highest first |
| Duration | song length | shortest first |
| My grade | the score of the player's best - on a mix with legacy scoring the score kept beside the letter, the letter itself not read; a best with no score, and a chart with no best, last | highest first |
| My recent | when the player's best was recorded; none last | newest first |

#### Scenario: Newest content
- **GIVEN** a visitor's mix in view is Phoenix 2, holding charts that debuted on XX, Phoenix and Phoenix 2
- **WHEN** they pick Newest content from the Sort menu
- **THEN** the charts that debuted on XX come first
- **AND** picking Newest content again puts Phoenix 2's newest version first

### Requirement: CHARTS-014 The sort in use is printed on every result
Each card, and each Compact jacket's tooltip, MUST print the value the sort in use reads, as the table says; any other
sort prints nothing extra, its value being on the card already.

| Sort in use | Printed |
|---|---|
| Scoring level, mix with Phoenix scoring | "Scoring level 21.4", when the chart has one |
| Scoring level, mix with legacy scoring | "Community Vote 19.5", when the chart has one |
| Newest content, a chart that first appeared on the mix in view | its version and that version's release date, "v1.01.0 · Mar 3, 2026", or the version alone when no date is known |
| Newest content, a chart from an earlier mix | that mix and its first version there, "XX · v1.00.0" |
| Newest content, no first version known | "Debut: {mix}" |
| My recent | the date the player's best was recorded, `yyyy-MM-dd` |

#### Scenario: a scoring level sort
- **GIVEN** a Phoenix chart's scoring level is 21.43
- **WHEN** a visitor sorts by Scoring level
- **THEN** its card prints "Scoring level 21.4"

### Requirement: CHARTS-015 Three densities, remembered
The page MUST offer the Comfortable cards, the default, the Compact sheet of jackets and the Table, and the density
chosen MUST be remembered for the viewer as the `Density__Charts` choice (see ACCOUNT-014).

#### Scenario: coming back to the Table
- **GIVEN** PlayerOne switched `/Charts` to Table yesterday
- **WHEN** they open `/Charts` today
- **THEN** the results show as the Table

### Requirement: CHARTS-016 What a Comfortable card shows
A Comfortable card MUST show the parts the table lists; the My state and the actions MUST be shown only to a signed-in
player.

| Part | Shows |
|---|---|
| Jacket, bubble and name | the song's jacket, the chart's difficulty bubble and the song name, with "Full Song", "Remix" or "Short Cut" for those song types |
| Artists | the song artist, then " · " and the step artist when the chart has one |
| Chips | PIU Center's own picks for the chart, by name in their family's color (see SKILLS-022, SKILLS-023), then "Community Vote · {rung}" when it has one, otherwise "Pass · {rung}" when it has one |
| Facts | the printed sort value (see CHARTS-014), "NPS 7.3", "BPM 180" - a changing BPM printed as its slowest and its fastest, "BPM 120 ~ 200" - the length as m:ss, and "{n} scores" when anyone has a score on it (see CSTATS-001) |
| My state | "Unplayed" with no best on the mix in view; otherwise the best's letter grade, plate shorthand and score |
| Actions | Quick Record, Favorites and To Do |

#### Scenario: a signed-in player's unplayed chart
- **GIVEN** PlayerFour is signed in with no score on Phoenix's Conflict S20
- **WHEN** they open `/Charts` on Phoenix
- **THEN** Conflict S20's card reads "Unplayed"

#### Scenario: a song whose BPM changes
- **GIVEN** a song's BPM runs from 100 to 440
- **WHEN** a visitor sees one of its charts on a Comfortable card
- **THEN** the card reads "BPM 100 ~ 440"

### Requirement: CHARTS-017 What a Compact jacket shows
Each Compact result MUST show the song's jacket with the chart's difficulty bubble, a dot in the color of its Community
Vote rung, otherwise its Pass Difficulty rung, and the player's letter grade on it when they have a best, with a tooltip
reading the song and difficulty, then "Passed" or "To Do" (see CHARTS-023), the rung, and the printed sort value, joined
by " — ".

#### Scenario: a To Do chart's tooltip
- **GIVEN** PlayerOne has Conflict S20 on their To Do list, unpassed, and its Pass Difficulty is Hard
- **WHEN** they hover its jacket in Compact
- **THEN** the tooltip reads "Conflict S20 — To Do — Hard"

### Requirement: CHARTS-018 What the Table shows, and how its headers sort
The Table MUST show one row per chart with the columns below, a signed-in player also seeing My Score, Letter Grade and
Plate; the song name MUST link to the chart's address on the mix in view (see CPAGE-001). Clicking a sortable header
MUST sort by it as the Sort menu would (see CHARTS-013), the sorted header MUST be marked with ↓ or ↑, and the sort
chip MUST NOT show in this density.

| Column | Shows | Sorts by |
|---|---|---|
| Level | the difficulty bubble | Level |
| Chart | the song name | Name |
| Song Artist | the song artist | - |
| Skills | PIU Center's own picks for the chart, by name, comma separated | - |
| Tier | the Community Vote rung, otherwise the Pass Difficulty rung, in its color | Pass Difficulty |
| Scoring level | the scoring level, or on a mix with legacy scoring the Community Vote rating, one decimal | Scoring level |
| NPS | one decimal | NPS |
| BPM | the song's BPM, written as on the card | BPM |
| Scores | how many players have a score on it, 0 included | Popularity |
| My Score | the score of the player's best, the score kept beside the letter on a mix with legacy scoring | My grade |
| Letter Grade, Plate | the best's letter grade and plate shorthand | - |

#### Scenario: sorting from a header
- **GIVEN** a visitor views `/Charts` as the Table
- **WHEN** they click the NPS header
- **THEN** the rows run highest NPS first and the header reads "NPS ↓"
- **AND** no ⇅ chip is shown

### Requirement: CHARTS-019 A result opens the chart's details
Clicking a card or a Compact jacket MUST open the chart's details in a dialog (see DETAILS-001) and keep the search on
screen, while the card stays a link to the chart's address on the mix in view for opening in a new tab. For a chart on a
mix with Phoenix scoring the page MUST hand the dialog the chart's place on the official play ranking of its mix, when
it has one, and its place among the ranked charts of its own type and level (see POPULAR-017); a chart on a mix with
legacy scoring gets neither.

#### Scenario: opening a result
- **GIVEN** a visitor has searched Phoenix for "wire"
- **WHEN** they click Wire Shock D20's card
- **THEN** its details open in a dialog
- **AND** the address still carries `Song=wire`

### Requirement: CHARTS-020 A signed-in player records from a card
A signed-in player's Comfortable card MUST offer Quick Record, the Record Score form for that chart on the mix in view
(see RECORD-001), and once a score is saved the card MUST show it as RECORD-008 says, its border following the saved
score at once: passed when it is a pass, otherwise as CHARTS-023 says.

#### Scenario: a quick pass on a To Do chart
- **GIVEN** PlayerTwo is signed in, has Conflict S20 on their To Do list and has no score on it on Phoenix
- **WHEN** they record 965,000 with a plate through Quick Record
- **THEN** the card wears the passed border in place of the To Do one

### Requirement: CHARTS-021 A player keeps two lists of charts, Favorites and To Do
Each signed-in player MUST have a Favorites list and a To Do list, each holding a chart at most once, readable and
changeable only by that player; a chart is kept by its identity, so it MUST stay on a list on every mix that holds it
(see CATALOG-005). The surfaces in the table MUST add a chart to a list and take it off again, and every other page MUST
only read them. An add or a removal MUST say so - "Added to Favorites!", "Removed from Favorites!", "Added to ToDo
List!" or "Removed from ToDo List!" - on every page but the home page, and MUST say nothing in the chart details dialog,
whose buttons show it. A merge MUST NOT move a merged-away account's lists to the account kept (see MERGE-010), and an
account's lists MUST be deleted when it is purged (see PURGE-004); Your Data offers no way to delete them alone.

| Surface | Toggles |
|---|---|
| a `/Charts` card's heart and bookmark | Favorites and To Do |
| the buttons at the foot of the chart details dialog (see DETAILS-016) | Favorites and To Do |
| each row of "Charts like this" in the chart details dialog (see SIMILAR-015) | To Do |
| a tier list's chart cards (see TIERS-016) | To Do |
| the chart lists of `/Pumbility`, `/Pumbility/Breakdown` and `/Pumbility/Pool` (see PMBPLAY-023, PMBBRK-018) | To Do |

#### Scenario: marking a chart To Do
- **GIVEN** PlayerOne is signed in and Conflict S20 is not on their To Do list
- **WHEN** they press its card's bookmark on `/Charts`
- **THEN** the page says "Added to ToDo List!"
- **AND** the card wears the To Do border

#### Scenario: the same chart on another mix
- **GIVEN** PlayerOne has Conflict S20 on their To Do list from Phoenix, and Phoenix 2 holds the chart too
- **WHEN** they open `/Charts` with Phoenix 2 in view
- **THEN** Conflict S20's card shows it on their To Do list

### Requirement: CHARTS-022 Narrowing to your lists
A signed-in player's Favorites / To Do filter MUST narrow the search to the charts on the lists picked, both together
meaning a chart on either; with a list picked that holds no chart, the filter MUST NOT narrow the search at all. The
lists MUST combine with every other filter, so To Do with the Score State chips Unplayed and Failed lists the To Do
charts the player has not passed on the mix in view.

#### Scenario: the To Do charts still to pass
- **GIVEN** PlayerThree has eight Phoenix charts on their To Do list and has passed three of them
- **WHEN** they open `/Charts?Saved=ToDo&State=Unplayed,Failed` with Phoenix in view
- **THEN** the list holds the five To Do charts they have not passed

#### Scenario: an empty list
- **GIVEN** PlayerFour's To Do list is empty
- **WHEN** they pick the To Do filter
- **THEN** every chart of the mix is still listed

### Requirement: CHARTS-023 A card's border says passed or To Do
A Comfortable card and a Compact jacket MUST wear the passed border, solid, when the player's best on the mix in view is
a pass, otherwise the To Do border, dashed, when the chart is on their To Do list, otherwise none, and a card's tooltip
MUST read "Passed" or "To Do" to match.

#### Scenario: a passed To Do chart
- **GIVEN** PlayerOne has Conflict S20 on their To Do list and has passed it on Phoenix
- **WHEN** they open `/Charts` on Phoenix
- **THEN** its card wears the passed border, not the To Do one

### Requirement: CHARTS-024 The community's ratings change once a day, and its scores are counted as they're shown
The tiers, scoring levels and Community Vote ratings the page reads for a mix MUST be read once and kept until the
first 13:00 UTC after, so a change to any of them MUST show on `/Charts` from the next 13:00 UTC. How many scores a
chart has (see CSTATS-001) MUST be counted when the chart is shown, for the charts on the page alone, so that nobody
waits for a whole mix to be counted. Only a list sorted by Popularity, and an export that holds the counts (see
EXPORT-008), MUST go by every chart's count, which is read once and kept the same way. The player's own best scores
and lists MUST NOT wait for 13:00 UTC.

#### Scenario: a new scoring level before the refresh
- **GIVEN** the page last read Phoenix's scoring levels at 14:00 UTC on 2026-11-23, when Conflict S22's was 22.4
- **AND** it has been 22.5 since 09:00 UTC on 2026-11-24
- **WHEN** a visitor sorts `/Charts` by Scoring level at 10:00 UTC on 2026-11-24
- **THEN** Conflict S22's card still prints "Scoring level 22.4"

#### Scenario: a new score
- **GIVEN** Conflict S22 had 40 scores on Phoenix yesterday, and a new player recorded one at 09:00 UTC today
- **WHEN** a visitor opens the page of `/Charts` it's on at 10:00 UTC
- **THEN** its card reads "41 scores"

#### Scenario: the most popular first
- **GIVEN** Phoenix's counts were read at 14:00 UTC yesterday, when Conflict S22 had 40 scores, and it has 90 now
- **WHEN** a visitor sorts `/Charts` by Popularity at 10:00 UTC
- **THEN** it stands among the charts that had 40

### Requirement: CHARTS-025 The first response carries the first page
The first response of `/Charts` MUST carry the heading "Charts", the mix's name and, when the address has no query, the
count "{n} charts" and the first page of results as the page opens (see CHARTS-001, CHARTS-013): each chart by its
song's name and its difficulty as a link to its page (see CPAGE-001), its artist, and its BPM where the song has one. An
address with a query MUST carry no result until the live connection is up. The live list MUST take the plain one's place
once it has its own results to show, but a reader who has scrolled into the plain list MUST keep it until they are back
at its top or its end is on screen. At its end, the chart at the top of their screen MUST still be on screen in the live
list. A reload MUST start at the top, and the tab MUST keep the title of SEO-018 once the live connection is up.

#### Scenario: a reader that runs no script
- **GIVEN** Phoenix 2's catalog holds 1,234 charts and is the mix in view
- **WHEN** a reader that runs no script requests `/Charts`
- **THEN** the answer reads "1,234 charts" and holds 24 links to chart pages

#### Scenario: a filtered address
- **GIVEN** a reader that runs no script
- **WHEN** they request `/Charts?LevelMin=20`
- **THEN** the answer carries the heading and no result

#### Scenario: the end of the plain list, before the live one is up
- **GIVEN** a visitor on a phone has scrolled to the 24th chart of the plain list, and the mix in view holds 1,234
- **WHEN** the live list has its first results
- **THEN** it takes the plain one's place, with the chart they were reading still on screen and the pager under the 24th
