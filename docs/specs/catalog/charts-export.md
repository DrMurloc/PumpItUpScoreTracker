---
prefix: EXPORT
claims:
  api: [GET Charts/Export.csv]
---
# Export CSV - the chart list as a spreadsheet

## Purpose

The Export CSV button on `/Charts` opens the Export charts dialog, where a viewer ticks the columns they want and
downloads the charts matching the page's filters as a CSV file. The file's headers are fixed English names so a
spreadsheet or a community tool can read it, apart from the piucenter columns, whose names follow PIU Center's data.
A column the mix in view cannot carry is never offered or written, and the columns about a player's own scores are
left out for a visitor who is not signed in. Anyone may download the file, signed in or not. How `/Charts` searches
and filters (see CHARTS-002), a chart's own address, its skill chips, its PIU Center analysis, its PUMBILITY value and
how a CSV download is encoded have their own specs; this one says what the dialog offers and what the file holds.

## Requirements

### Requirement: EXPORT-001 The Export charts dialog
The Export CSV button on `/Charts` MUST open the Export charts dialog, which MUST say how many charts the page's
current filters match as "{n} charts · current filters", show its column groups (see EXPORT-002), and end with the file
name the download will carry and the number of columns it will hold as "{file name} · {n} columns". Download CSV MUST
download the file for the mix in view and the page's current filters, and MUST be off while no column is ticked;
Close MUST close the dialog.

#### Scenario: the dialog on a filtered page
- **GIVEN** a visitor's mix in view is Phoenix 2, `/Charts` is filtered to doubles from level 22 up and matches 212 charts, and the six default columns are ticked
- **WHEN** they press Export CSV
- **THEN** the dialog says "212 charts · current filters"
- **AND** it ends "charts_phoenix-2.csv · 6 columns"

### Requirement: EXPORT-002 Which columns the dialog offers
The dialog MUST offer its columns in the groups below, each group showing only the columns the mix in view carries
(see EXPORT-008 and EXPORT-009), and a group with nothing to offer MUST NOT be shown. My columns MUST be shown only to a
signed-in player. The piucenter columns group MUST be shown only while PIU Center analysis is held for some chart, each
family chip printing how many columns it adds as "×{n}" and shown only when it adds at least one, under the caption
"These come straight from piucenter. Header names can change when their data changes."

| Group | Its chips |
|---|---|
| Chart columns | the chart columns of EXPORT-008 |
| Community columns | the community columns of EXPORT-008 |
| My columns | the columns of EXPORT-009 the mix in view carries |
| piucenter columns | Chart analysis, Skill emphasis, Top-3 skills, Practice ranks, Chart ending, Rare patterns (see EXPORT-010) |

#### Scenario: a visitor sees no My columns
- **GIVEN** a visitor who is not signed in
- **WHEN** they open the Export charts dialog
- **THEN** it shows Chart columns and Community columns
- **AND** it shows no My columns group

#### Scenario: My columns follow the mix
- **GIVEN** PlayerOne is signed in and their mix in view is XX
- **WHEN** they open the Export charts dialog
- **THEN** My columns offers My legacy grade, My legacy score, My broken flag and My recorded date
- **AND** it offers no My Phoenix score

### Requirement: EXPORT-003 "All" ticks a whole group
Each group MUST carry an "All {n}" button, {n} being the number of chips it offers (for the piucenter columns, the
number of columns its families add). Pressing it MUST tick every chip in the group, and pressing it while every chip
in the group is already ticked MUST untick them all, leaving the other groups as they were.

#### Scenario: clearing one group
- **GIVEN** every chip in Chart columns is ticked, and Pass Difficulty is ticked in Community columns
- **WHEN** the viewer presses "All 23" on Chart columns
- **THEN** no chart column is ticked
- **AND** Pass Difficulty is still ticked

### Requirement: EXPORT-004 The ticked columns are remembered
Every change to the ticked columns MUST be remembered for the viewer as `Charts__Export__Columns` (see ACCOUNT-014),
and the dialog MUST open with the remembered columns ticked.
When none is remembered, or the remembered set is empty, the dialog MUST open with Song, Type, Level, NPS, Badges and
Pass Difficulty ticked.

#### Scenario: a pick survives the next visit
- **GIVEN** PlayerOne is signed in and ticks Artist in the Export charts dialog
- **WHEN** they open the dialog again on another day
- **THEN** Artist is ticked, with the columns that were ticked before

### Requirement: EXPORT-005 Anyone may download the charts matching the filters
`GET Charts/Export.csv` MUST answer anyone, signed in or not, with the charts matching the filters below, one row per
chart, ordered by `Sort` the way that sort orders `/Charts` (see CHARTS-013) - `Level` when `Sort` is missing or names
no sort - ascending only when `Dir` is `asc` in any letter case and descending otherwise, whatever the sort's own first
direction. The filters MUST read the values `/Charts` writes in its address, read as the table says, and a value the
export cannot read MUST be no filter. The player filters MUST apply only to a signed-in player's own records and MUST
be ignored for a visitor who is not signed in. The parameters marked "not read" MUST NOT narrow the file.

| Parameter | In the export |
|---|---|
| `Song` (or `SongName`), `LevelMin`, `LevelMax` (or `Difficulty` for both), `Type` (or `ChartType`), `SongType`, `Artist` (or `SongArtist`), `StepArtist`, `NoteMin`, `NoteMax`, `Badges`, `DebutMix`, `Version`, `Channel`, `Slots` | read |
| `BpmMin`, `BpmMax`, `NpsMin`, `NpsMax`, `SlMin`, `SlMax` | read as numbers in the page's language's own form (see LANG-010), so `7.5` is seven and a half only where that language writes a decimal point |
| `PassDiff`, `ScoreDiff`, `Vote` | read |
| `State`, `PhxGrade`, `PhxPlate`, `PhxMin`, `PhxMax`, `LegGrade`, `RecFrom`, `RecTo` | read, as player filters; `RecTo` counting through the end of its day |
| `Sort`, `Dir` | read, for the order |
| `Debut`, `Saved`, `CoOp`, `DurMin`, `DurMax`, `Page`, and an older address's `ScoreState` | not read |

#### Scenario: a Favorites filter
- **GIVEN** PlayerOne's `/Charts` shows only their 12 Favorites among the 30 Phoenix S20 charts
- **WHEN** they download the CSV from the Export charts dialog
- **THEN** the file holds a row for each of the 30 S20 charts

#### Scenario: a visitor's player filter
- **GIVEN** a visitor who is not signed in requests `GET Charts/Export.csv?Mix=Phoenix&LevelMin=20&LevelMax=20&State=Unplayed`
- **WHEN** the file is written
- **THEN** it lists the same charts as the same request without `State`

#### Scenario: a name sort
- **GIVEN** a visitor's `/Charts` is sorted by Name, A to Z, an order the page writes as `Sort=Name` with no `Dir`
- **WHEN** they download the CSV from the Export charts dialog
- **THEN** the file lists the charts Z to A

### Requirement: EXPORT-006 The mix a file is for
The file MUST be for the mix `Mix` names, by its name in any letter case, as the Export charts dialog always sends the
mix in view. Without a `Mix`, the file MUST be for the mix saved on a signed-in player's account, and for Phoenix when
there is none or the caller is not signed in.

#### Scenario: a request without a mix
- **GIVEN** a visitor who is not signed in, whose browser last picked Phoenix 2
- **WHEN** they request `GET Charts/Export.csv?Columns=Song`
- **THEN** the file lists Phoenix charts

### Requirement: EXPORT-007 Which columns the file holds
The file MUST hold the columns `Columns` names, a comma-separated list of column keys (EXPORT-008, EXPORT-009) and
piucenter family keys (EXPORT-010) matched in any letter case, and the six default columns of EXPORT-004 when `Columns`
is missing or empty. A key MUST be dropped without an error when it names no column, when its column is not carried by
the file's mix, or when it is a My column and the caller is not signed in. When nothing is left, the answer MUST be
`400` with the sentence "No exportable columns requested." The header row MUST be the column keys exactly as written in
EXPORT-008 and EXPORT-009, in the order those tables list them whatever order `Columns` asked in, followed by the
piucenter columns (EXPORT-010).

#### Scenario: request order does not matter
- **GIVEN** PlayerOne is signed in
- **WHEN** they request `GET Charts/Export.csv?Mix=Phoenix&Columns=Mix,Level,MyPhoenixScore`
- **THEN** the header row is `Level,Mix,MyPhoenixScore`

#### Scenario: a visitor asks only for their own columns
- **GIVEN** a visitor who is not signed in
- **WHEN** they request `GET Charts/Export.csv?Mix=Phoenix&Columns=MyPhoenixScore,MyPhoenixGrade`
- **THEN** the answer is `400` with "No exportable columns requested."

### Requirement: EXPORT-008 The chart and community columns
Each chart and community column MUST be offered on every mix and MUST carry, for each chart row, what the table gives,
every number but the BPM written with a `.` for the decimal point, and blank where the value is unknown.

| Key | Chip | Carries |
|---|---|---|
| `ChartId` | Chart ID | the chart's id |
| `Song` | Song | the song's name |
| `ChartUrl` | Chart URL | the scheme and host the request came to, followed by the chart's address on the file's mix (see CPAGE-002), which redirects to its canonical address where that is another mix's (see CPAGE-004) |
| `Artist` | Artist | the song's artist |
| `StepArtist` | Step Artist | the chart's step artist |
| `Type` | Type | the chart type's shorthand: `S`, `D`, `SP`, `DP`, `CoOp` or `HD` |
| `PlayerCount` | Player count | how many players the chart is for, 1 for a chart that is not CO-OP |
| `Level` | Level | the chart's level on the file's mix, a whole number |
| `Mix` | Mix | the file's mix, by name (`Phoenix 2`) |
| `DebutMix` | Debut mix | the mix the chart debuted in, by name |
| `AddedInVersion` | Added in version | the version of the file's mix the chart arrived in (see VERSION-002) |
| `AddedOn` | Added on | that version's release date, `yyyy-MM-dd` |
| `DebutVersion` | Debut version | the version the chart first appeared in on any mix |
| `DebutedOn` | Debuted on | that version's release date, `yyyy-MM-dd` |
| `Debut` | Debut | `true` when the file's mix is the chart's debut mix, otherwise `false` |
| `LegacyDifficulty` | Legacy Difficulty | the chart's pre-Exceed slot name |
| `SongType` | Song Type | the song's type (`Arcade`, `Remix`, `FullSong`, `ShortCut`) |
| `Channel` | Channel | the song's channel on the file's mix (see CHANNEL-012) |
| `BPM` | BPM | the song's BPM to at most three decimals, its decimal mark the page's language's (see LANG-010); a song whose BPM changes is written as its lowest BPM, ` ~ `, its lowest BPM again |
| `DurationSeconds` | Duration (seconds) | the song's length in whole seconds, rounded down |
| `NoteCount` | Note Count | the chart's note count on the file's mix, its own and never a borrowed one (see CATALOG-011) |
| `NPS` | NPS | the chart's `nps` from its banked PIU Center analysis (see PIUC-010), to at most two decimals |
| `Badges` | Badges | the chart's top-3 PIU Center badges, each by its display name (see SKILLS-022) in English, in the order of their PIU Center names, separated by `; ` |
| `PassDifficulty` | Pass Difficulty | the chart's Pass Difficulty tier (see CTIER-001) by its one-word name: `Overrated`, `VeryEasy`, `Easy`, `Medium`, `Hard`, `VeryHard`, `Underrated` or `Unrecorded` |
| `ScoreDifficulty` | Score Difficulty | the chart's Score Difficulty tier (see CTIER-001), written the same way |
| `CommunityVote` | Community Vote | the chart's Community Vote tier (see CHARTS-010), written the same way |
| `ScoringLevel` | Scoring level | the chart's scoring level (see SCLVL-008), to at most two decimals |
| `CommunityVoteRating` | Community Vote rating | the chart's Community Vote rating, to at most two decimals |
| `ScoreCount` | Score count | how many scores are tracked on the chart (see CSTATS-001) |
| `PgCount` | PG count | how many of them are Perfect Games |

#### Scenario: a CO-OP chart's row
- **GIVEN** a 3-player CO-OP chart at level 3 on Phoenix 2 with no step artist in the catalog
- **WHEN** it is exported with `Type`, `PlayerCount`, `Level` and `StepArtist`
- **THEN** its row reads `CoOp,3,3,` with the step artist blank

### Requirement: EXPORT-009 The My columns
Each My column MUST be offered only on the mixes the table names, and MUST carry the signed-in player's record on the
chart on the file's mix as the table gives, blank where the player holds no record there or the record does not carry
the value. The judgment and max combo columns MUST carry the play that set the record, as kept with it.

| Key | Chip | Offered on | Carries |
|---|---|---|---|
| `Pumbility` | PUMBILITY | Phoenix, Phoenix 2, Rise, Rise Arcade | what the record is worth under the mix's PUMBILITY formula (see PMBCALC-001), to two decimals (see RATING-015), whether or not it is in the player's top 50: a broken record priced as broken, a record with no plate priced as Rough Game, CO-OP charts priced too, and `0.00` where the formula prices it at nothing |
| `MyPhoenixScore` | My Phoenix score | Phoenix, Phoenix 2, Rise, Rise Arcade | the score, a whole number |
| `MyPhoenixGrade` | My Phoenix grade | Phoenix, Phoenix 2, Rise, Rise Arcade | the score's letter grade on the file's mix |
| `MyPhoenixPlate` | My Phoenix plate | Phoenix, Phoenix 2, Rise, Rise Arcade | the plate's shorthand (`RG`, `FG`, `TG`, `MG`, `SG`, `EG`, `UG`, `PG`) |
| `MyLegacyGrade` | My legacy grade | XX and every older mix | the letter grade |
| `MyLegacyScore` | My legacy score | XX and every older mix | the score, a whole number |
| `MyPerfects`, `MyGreats`, `MyGoods`, `MyBads`, `MyMisses` | My Perfects, My Greats, My Goods, My Bads, My Misses | Phoenix, Phoenix 2, Rise, Rise Arcade | that judgment's count |
| `MyMaxCombo` | My max combo | Phoenix, Phoenix 2, Rise, Rise Arcade | the max combo |
| `MyPlayCount` | My play count | Phoenix 2 | how many of the player's plays on the chart PIU Scores has kept (see HISTORY-001), `0` for none, written even where the player holds no record |
| `MyBroken` | My broken flag | every mix | `true` when the record is broken, otherwise `false` |
| `MyRecordedOn` | My recorded date | every mix | the date of the record, `yyyy-MM-dd` |

#### Scenario: a chart the player never played
- **GIVEN** PlayerOne is signed in and holds no Phoenix 2 record on a chart
- **WHEN** they export Phoenix 2 with `MyPhoenixScore`, `MyBroken` and `MyPlayCount`
- **THEN** that chart's row reads `,0,`: no score, a play count of 0 and no broken flag

#### Scenario: a broken record's PUMBILITY
- **GIVEN** PlayerTwo's Phoenix record on a D19 is a broken 950,000
- **WHEN** they export Phoenix with `Pumbility`
- **THEN** the D19's cell holds what the Phoenix formula pays a broken 950,000 on that chart, to two decimals

### Requirement: EXPORT-010 The piucenter columns
Each piucenter family MUST add one column for every metric name in it across the PIU Center analysis PIU Scores holds
for all charts, whatever the filters match, its header `pc:` followed by the metric name, the family's columns in
ordinal name order and the families in the table's order. A cell MUST carry the chart's value to at most four decimals,
and MUST be blank when the chart holds no value for that metric. A banked metric no family names - `data_version`,
`nps`, the crux, stance and pad shares, `chart_span` and the rest - MUST NOT be exported. The piucenter columns MUST be
written on every mix and for anyone, and analysis PIU Scores banks MUST reach them, and the dialog's piucenter chips and
counts, within six hours.

| Family key | Chip | Its metric names |
|---|---|---|
| `ChartAnalysis` | Chart analysis | `difficulty_prediction`, `sustain_time`, `time_under_tension`, `last_segment_is_peak` |
| `SkillEmphasis` | Skill emphasis | every name starting `badge_fraction:` |
| `TopSkills` | Top-3 skills | every name starting `top3:` |
| `PracticeRanks` | Practice ranks | every name starting `practice_rank:` |
| `ChartEnding` | Chart ending | every name starting `last_segment_badge:` |
| `RarePatterns` | Rare patterns | every name starting `rare:` |

#### Scenario: a chart missing one metric
- **GIVEN** a chart's analysis holds `difficulty_prediction` 18.42 and `sustain_time` 61, and other charts hold `time_under_tension` and `last_segment_is_peak`
- **WHEN** it is exported with `Level` and `ChartAnalysis`
- **THEN** the header row is `Level,pc:difficulty_prediction,pc:last_segment_is_peak,pc:sustain_time,pc:time_under_tension`
- **AND** the chart's row ends `18.42,,61,`

### Requirement: EXPORT-011 A value cannot be read as a formula
Every header and value that starts with `=`, `+`, `-` or `@` MUST be written with a `'` before it, and every header and
value holding a comma, a double quote or a line break MUST be written inside double quotes, each double quote in it
doubled.

#### Scenario: a song name with a comma
- **GIVEN** a chart of the song "Dizzy Dance, Street Light"
- **WHEN** it is exported with `Song`
- **THEN** its `Song` cell is written `"Dizzy Dance, Street Light"`
- **AND** a spreadsheet reads it as one field

#### Scenario: a value that looks like a formula
- **GIVEN** a chart of a song named `=SUM(A1)`
- **WHEN** it is exported with `Song`
- **THEN** its `Song` cell is written `'=SUM(A1)`

### Requirement: EXPORT-012 The file's name and encoding
The file MUST be named `charts_{mix}.csv`, {mix} being the file's mix written the way a chart's address writes it (see
CPAGE-002), and MUST be written the way SHEET-016 says every CSV download PIU Scores serves is written.

| Mix | File name |
|---|---|
| Phoenix | `charts_phoenix.csv` |
| Phoenix 2 | `charts_phoenix-2.csv` |
| XX | `charts_xx.csv` |
| NX / New Xenesis | `charts_nx-new-xenesis.csv` |
| Rise Arcade | `charts_rise-arcade.csv` |

#### Scenario: a Phoenix 2 download
- **GIVEN** a visitor's mix in view is Phoenix 2
- **WHEN** they press Download CSV
- **THEN** the browser saves `charts_phoenix-2.csv`
