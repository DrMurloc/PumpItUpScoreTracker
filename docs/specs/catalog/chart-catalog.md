---
prefix: CATALOG
claims:
  api: [GET api/charts, GET api/v2/mixes, GET api/v2/songs, GET api/v2/charts, "GET api/v2/charts/{chartId}"]
---
# The chart catalog - songs, charts and mixes, and the catalog API

## Purpose

The catalog is what every other feature stands on: which mixes PIU Scores knows and how each one scores, which songs
and charts each mix holds and at what level, how a chart's difficulty is written, the folders a mix's charts are
browsed in, and each chart's note count on each mix. One chart keeps one id on every mix that holds it, so a player
can follow a chart from Fiesta to Phoenix 2, and a mix's page compares two mixes chart by chart (see MIXPAGE-005).
This spec also holds the maintainer's Clear Cache and the catalog reads tools make: v1's `GET api/charts` and v2's
mixes, songs and charts. A chart's versions, its song's channel, its video, its step chart, its skills and its scoring
level have their own specs, as do the conventions every API answer follows. Note counts are learned from official
imports and from plays tools post; the official PIU site's behavior is not described here.

## Requirements

### Requirement: CATALOG-001 The thirty-three mixes
PIU Scores MUST know the thirty-three mixes in the table, each by its `name`, which is how every API parameter names
it, and its display name, which is how pages write it, and MUST place them on one timeline by the `sortOrder` the
table gives, oldest lowest. XX, Phoenix, Phoenix 2, Rise and Rise Arcade MUST be the primary mixes and the other
twenty-eight MUST NOT; how the mix pill offers them is CURMIX-002's.

| `name` | Display name | `sortOrder` | `name` | Display name | `sortOrder` |
|---|---|---|---|---|---|
| `FirstDanceFloor` | The 1st Dance Floor | 10 | `Pro` | Pro | 185 |
| `SecondUltimateRemix` | 2nd Ultimate Remix | 20 | `Nx2` | NX2 / Next Xenesis | 190 |
| `ThirdObg` | 3rd O.B.G | 30 | `NxAbsolute` | NX Absolute | 200 |
| `ObgSeasonEvolution` | The O.B.G / Season Evolution | 40 | `Pro2` | Pro 2 | 205 |
| `Collection` | The Collection | 50 | `Fiesta` | Fiesta | 210 |
| `PerfectCollection` | The Perfect Collection | 60 | `FiestaEx` | Fiesta EX | 220 |
| `Extra` | Extra | 70 | `Fiesta2` | Fiesta 2 | 230 |
| `Premiere` | The Premiere | 80 | `Infinity` | Infinity | 235 |
| `Prex` | The Prex | 90 | `Prime` | Prime | 240 |
| `Rebirth` | The Rebirth | 100 | `Prime2` | Prime 2 | 250 |
| `Premiere2` | The Premiere 2 | 110 | `XX` | XX | 260 |
| `Prex2` | The Prex 2 | 120 | `Phoenix` | Phoenix | 270 |
| `Premiere3` | The Premiere 3 | 130 | `RiseArcade` | Rise Arcade | 274 |
| `Prex3` | The Prex 3 | 140 | `Rise` | Rise | 276 |
| `Exceed` | Exceed | 150 | `Phoenix2` | Phoenix 2 | 280 |
| `Exceed2` | Exceed 2 | 160 | | | |
| `Zero` | Zero | 170 | | | |
| `Nx` | NX / New Xenesis | 180 | | | |

#### Scenario: an older mix by name
- **GIVEN** a tool wants Fiesta EX's charts
- **WHEN** it reads the mix list
- **THEN** Fiesta EX is named `FiestaEx`, written "Fiesta EX", and sits between Fiesta and Fiesta 2

### Requirement: CATALOG-002 Each mix scores one way
Phoenix, Phoenix 2, Rise and Rise Arcade MUST use the `phoenix` scoring model and every other mix, XX included, the
`legacy` model. A mix's model MUST decide how its scores are kept: on a `phoenix` mix as a score out of 1,000,000, and
on a `legacy` mix as a letter grade, never as a Phoenix score. What a record holds on each kind of mix is the personal
bests spec's (see BEST-001), and the grades each mix hands out are the Phoenix Score Calculator spec's (see PSCALC-003).

#### Scenario: an older mix's scores
- **GIVEN** a tool reads the mix list
- **WHEN** it reads the row for Prime
- **THEN** its `scoringModel` is `legacy`

### Requirement: CATALOG-003 `GET api/v2/mixes` lists every mix
`GET api/v2/mixes` MUST answer every mix of CATALOG-001 on one page, oldest first, as a v2 list (see APICONV-006) whose
`limit` and `total` are both the number of mixes and whose `next` is `null`. It MUST take no `mix`, and each row MUST
carry the fields below.

| Field | Holds |
|---|---|
| `name` | the mix's name, the value every `mix` parameter takes |
| `displayName` | the mix's display name |
| `sortOrder` | its place on the timeline, oldest lowest |
| `isPrimary` | `true` for the five primary mixes |
| `scoringModel` | `phoenix` or `legacy` (see CATALOG-002) |

#### Scenario: the Phoenix 2 row
- **GIVEN** a tool holding a valid tool key
- **WHEN** it calls `GET api/v2/mixes`
- **THEN** the last row reads `name` `Phoenix2`, `displayName` "Phoenix 2", `sortOrder` 280, `isPrimary` `true` and `scoringModel` `phoenix`

### Requirement: CATALOG-004 A mix holds the charts the catalog lists on it
A mix MUST hold exactly the charts the catalog lists on it, each at that mix's level, and a song MUST be in a mix
exactly when at least one of its charts is. A mix the catalog lists no charts on MUST answer an empty list on
`GET api/v2/songs` and `GET api/v2/charts`, never a refusal.

#### Scenario: a chart one mix dropped
- **GIVEN** a chart the catalog lists on Phoenix but not on Phoenix 2
- **WHEN** a tool calls `GET api/v2/charts?mix=Phoenix2`
- **THEN** the chart is on no page of the answer

#### Scenario: a mix with no charts yet
- **GIVEN** the catalog lists no charts on Pro 2
- **WHEN** a tool calls `GET api/v2/songs?mix=Pro2`
- **THEN** the answer is 200 with an empty `data` and a `total` of 0

### Requirement: CATALOG-005 One chart id across every mix
A chart MUST keep one id on every mix that holds it. What the table calls shared MUST read the same on every mix, and
what it calls per mix MUST be read from the mix asked about.

| Shared by every mix | Per mix |
|---|---|
| the chart's id | whether the mix holds the chart |
| its song: the name, the cut (Arcade, Short Cut, Full Song or Remix), the jacket, the artist, the length and the BPM | its level |
| its chart type | its note count (see CATALOG-010) |
| its step artist | its pre-Exceed slot (see CATALOG-006) |
| the mix it first appeared in | the version of the mix it was added in (see VERSION-002) |
| its player count | its song's channel (see CHANNEL-002) |

#### Scenario: a re-rated chart
- **GIVEN** a chart that Phoenix lists at S17 and Phoenix 2 at S18
- **WHEN** a tool reads it from `GET api/v2/charts?mix=Phoenix` and from `GET api/v2/charts?mix=Phoenix2`
- **THEN** both rows carry the same `id`
- **AND** one reads `level` 17, the other `level` 18

### Requirement: CATALOG-006 How a chart's difficulty is written
A chart's level MUST be a whole number from 1 to 29, and its shorthand MUST be its type's letters followed by its
level with no space, as the table says. A chart's player count MUST be the one the catalog keeps for it: 1 for every
chart but a co-op, and for a co-op the number its level carries, so `CoOp3` is a co-op for three players, except an
older mix's co-op that carries a real level beside its own player count. A chart's difficulty MUST be its shorthand,
except that a chart with a pre-Exceed slot MUST be written as the slot's name, a space and its level, because the same
song can carry a Hard 6 and a Crazy 6. The slots are Easy, Normal, Hard, Crazy, Freestyle, Nightmare, Practice,
Another, Another Normal, Another Hard, Another Crazy, Another Freestyle and Another Nightmare.

| Chart type | Letters | Example |
|---|---|---|
| Single | `S` | `S20` |
| Double | `D` | `D22` |
| Single Performance | `SP` | `SP14` |
| Double Performance | `DP` | `DP16` |
| CoOp | `CoOp` | `CoOp3` |
| Half-Double | `HD` | `HD12` |

#### Scenario: a pre-Exceed chart
- **GIVEN** a chart of The Premiere 2 in the Crazy slot at level 6
- **WHEN** a tool reads its row from `GET api/v2/charts?mix=Premiere2`
- **THEN** its `difficulty` is "Crazy 6"

### Requirement: CATALOG-007 How a written shorthand is read
Where PIU Scores reads a written shorthand - a score spreadsheet's difficulty, or a randomizer bucket on the API's
random draws - it MUST read it as letters followed by digits, the spaces around it ignored and the letters in any
letter case, as the table says; anything else MUST NOT be read as a difficulty. The chart search reads a shorter form
at the end of a search term (see SEARCH-004).

| Written | Read as |
|---|---|
| `S`, `D`, `SP`, `DP`, `CoOp` or `HD` and a level from 1 to 29, in any letter case: `s20`, ` D22 `, `coop2` | that type at that level |
| `C` and a level: `C3` | a co-op |
| `HDB` and a level: `HDB12` | a Half-Double |
| a level below 1 or above 29: `S30` | not a difficulty |
| anything else: `S 20`, `20S`, `Single20` | not a difficulty |

#### Scenario: a lower-case shorthand
- **GIVEN** a randomizer bucket written `d23:2`
- **WHEN** PIU Scores reads it
- **THEN** it asks for two D23s

### Requirement: CATALOG-008 A mix's folders
A folder MUST be one group of chart types at one level: Singles MUST hold Single and Single Performance charts, Doubles
MUST hold Double, Double Performance and Half-Double charts, and CoOp MUST hold co-op charts, its levels being player
counts. A mix MUST offer the folders its chart types fill, as the table says, and a folder that holds exactly one of the
mix's types MUST be called by that type when the type is not the one the folder is named for. A ghost chart MUST NOT add a
type or a folder to a mix (see GHOST-002).

| Mix | Its chart types | Its folders, in order |
|---|---|---|
| Phoenix, Phoenix 2 | Single, Double, CoOp | Singles, Doubles, CoOp |
| Rise | Single, Half-Double | Singles, H. DOUBLE |
| Rise Arcade | Single, Double | Singles, Doubles |
| XX and every older mix | Single, Double, CoOp, Single Performance, Double Performance, Half-Double | Singles, Doubles, CoOp |

#### Scenario: Rise's second folder
- **GIVEN** a visitor's mix in view is Rise
- **WHEN** they open a folder picker
- **THEN** its folders read Singles and H. DOUBLE, with no CoOp

### Requirement: CATALOG-009 A folder's levels, and how a folder is written
A folder picker MUST offer Singles at levels 1 to 26, Doubles at 1 to 29 and CoOp at 2 to 5, and the pickers of You
vs, the official Popularity board and the Hardmode page's qualifying charts MUST offer no CoOp folder. A folder
written with its level MUST read as the folder's letters followed by the level - the letters of the one type it holds
on the mix, or `S` or `D` when it holds several - and a co-op folder as "CoOp ×" and the player count.

| Folder | Written |
|---|---|
| Singles at 20, on any mix | `S20` |
| Doubles at 22, on Phoenix 2 or on an older mix | `D22` |
| Doubles at 12, on Rise | `HD12` |
| CoOp for three players | "CoOp ×3" |

#### Scenario: a Rise folder in a folder picker
- **GIVEN** a visitor's mix in view is Rise
- **WHEN** they pick level 12 under H. DOUBLE in a tier list's folder picker
- **THEN** the picker's button reads `HD12`

### Requirement: CATALOG-010 A chart's note count is learned once and then kept
A chart MUST carry, on each mix that holds it, the number of notes that mix judges on it, or none until one is
learned. A chart newly added to the catalog MUST start with none. A count MUST be learned only where the mix holds none,
from an official import (see IMPMAP-012) or from plays a tool posts (see PLAYAPI-015), and it MUST show from the
next read of the mix's charts; once a mix holds a count for a chart, PIU Scores MUST NOT change it.

#### Scenario: a count already held
- **GIVEN** Phoenix 2 holds 1,100 notes for 4NT S22
- **WHEN** an official import brings a Phoenix 2 pass of 4NT S22 whose judgments add up to 1,098
- **THEN** Phoenix 2 still holds 1,100 notes for 4NT S22

### Requirement: CATALOG-011 Where a missing Phoenix 2 count borrows Phoenix's
Where a chart has no count on Phoenix 2, the uses in the table MUST read its Phoenix count in its place. A borrowed
count MUST NOT be stored, and a note count the API answers MUST be the mix's own, `null` where the mix holds none.

| Where the count is used | On a Phoenix 2 chart with no count of its own |
|---|---|
| the Core Skills and Features chips, and the folder baselines they are read against (see SKILLS-009) | Phoenix's count |
| the step chart's check against the judged total (see STEPS-002) | Phoenix's count |
| the Phoenix Score Calculator on Phoenix 2, its hold shares included (see PSCALC-018, PSCALC-019) | Phoenix's count |
| `noteCount` on `GET api/charts` and `api/v2/charts` | `null` |

#### Scenario: the API never borrows
- **GIVEN** Altale S21 holds 1,000 notes on Phoenix and none on Phoenix 2
- **WHEN** a tool reads Altale S21 from `GET api/v2/charts?mix=Phoenix2`
- **THEN** its `noteCount` is `null`

### Requirement: CATALOG-012 Every mix's charts are read from one copy, kept for a day
The charts of every mix - their levels, note counts and slots, their songs and the songs' details - and every mix's
updates (see VERSION-012) MUST be read from one copy PIU Scores keeps in memory. It MUST be made again once it's a day
old, once the maintainer uses Clear Cache (see CATALOG-013), and after the site restarts. However many ask for it
meanwhile it MUST be made once. A copy that is only a day old MUST answer until the new one is whole; otherwise
whoever asks waits for the new one. A row that can't be read MUST be left out and written to the site's log, and every
other chart MUST stay. Of two rows that place a chart on one mix the one with the lower id MUST count. A change to the
catalog MUST show as the table says.

| Change | Shows |
|---|---|
| a note count learned (see CATALOG-010) | from the next read of that mix's charts, without a new copy |
| a song's channel | as CHANNEL-005 says |
| a Bulk Add Charts batch, or songs an update brings in (see PATCH-009) | as BULKADD-015 says |
| any other change to the catalog: a level, a chart added to or taken off a mix, a song's details, an update's name or date | when the copy is next made: up to a day later, or at once when the maintainer uses Clear Cache (see CATALOG-013) |

#### Scenario: a level corrected on Rise
- **GIVEN** the copy was made this morning, and a Rise chart's level has been corrected in the catalog since
- **WHEN** a visitor whose mix in view is Rise opens the chart list this afternoon
- **THEN** the chart still shows its old level

#### Scenario: fifty at once after a restart
- **GIVEN** the site has just restarted and has no copy yet
- **WHEN** fifty visitors open the chart list on five different mixes at the same moment
- **THEN** the catalog is read once, and each of them gets their mix's charts

### Requirement: CATALOG-013 Clear Cache makes the catalog's copy again
Clear the chart cache, on the admin home (see ADMIN-010) and called Clear Cache here, MUST make the copies the table
marks refreshed again from their next read, at once, and MUST refresh nothing else; saving a chart's video on
`/Admin/Charts`, a Bulk Add Charts batch and songs an update brings in make the same refresh (see VIDEO-011,
BULKADD-015, PATCH-009). For the charts and the updates it MUST NOT be lost on a copy that is just being made: nobody
who asks after it MUST get that one. A copy of the videos that is being read at that moment still stays. Who may open
the admin home is NAV-017's.

| Copy | Clear Cache |
|---|---|
| the charts of every mix (see CATALOG-012), and every mix's updates (see VERSION-012) | refreshed |
| every chart's video | refreshed |
| a season's view of a mix (see SEASON-010) | a chart newly added to the charts above shows in it at once; an existing chart's changed details wait up to an hour |
| everything else PIU Scores keeps, such as tier lists and ratings | not refreshed |

#### Scenario: a Phoenix 2 correction
- **GIVEN** a Phoenix 2 chart's level is corrected in the catalog
- **WHEN** the maintainer chooses Clear the chart cache on `/Admin/Charts`
- **THEN** the next read of Phoenix 2's charts shows the corrected level

#### Scenario: a Rise correction
- **GIVEN** a Rise chart's level is corrected in the catalog
- **WHEN** the maintainer chooses Clear the chart cache on `/Admin/Charts`
- **THEN** the next read of Rise's charts shows the corrected level

#### Scenario: while a copy is being made
- **GIVEN** a copy is being made and has read a chart's level already when that level is corrected
- **WHEN** the maintainer chooses Clear Cache before the copy is whole
- **THEN** the next read of that mix's charts shows the corrected level

### Requirement: CATALOG-014 What `GET api/charts` accepts
`GET api/charts` MUST answer a player's personal token (see APIAUTH-001) with one mix's charts, a page at a time,
filtered by the parameters below. It MUST check them in the table's order and answer the first that fails with a 400
whose body is the table's sentence; a value that is not a number where a number belongs is ignored (see APICONV-010).

| Parameter | When left out | Accepts | Refused with |
|---|---|---|---|
| `Mix` | Phoenix | see APICONV-001 | see APICONV-001 |
| `ChartType` | every type | as the second table says | "Invalid Chart Type. Options are: Single,Double,SinglePerformance,DoublePerformance,CoOp,HalfDouble" |
| `Page` | 1 | 1 and up | "Invalid page, minimum is 1" |
| `Count` | 50 | 1 and up, with no upper limit | "Invalid count, minimum is 1" |
| `Level` | every level | 1 to 29 | "Difficulty Level must be between 1 and 29" |

| `ChartType` | Read as |
|---|---|
| a type's name in exactly this letter case: `Single`, `Double`, `SinglePerformance`, `DoublePerformance`, `CoOp`, `HalfDouble` | that type |
| a name in any other letter case (`single`), or a name no type has | refused |
| a number | the type at that place, counting from `0` for `Single` to `5` for `HalfDouble`; any other number matches no chart |
| names joined by a comma | one type, not a list: `Single,Double` reads as `Double` |

#### Scenario: a type in lower case
- **GIVEN** a script holding PlayerOne's personal token
- **WHEN** it calls `GET api/charts?Mix=Phoenix&ChartType=single`
- **THEN** the answer is 400 with the body "Invalid Chart Type. Options are: Single,Double,SinglePerformance,DoublePerformance,CoOp,HalfDouble"

### Requirement: CATALOG-015 What `GET api/charts` answers
`GET api/charts` MUST answer `page`, the page asked for; `count`, the rows on this page; `totalResults`, every chart
that matches; and `results`, holding the page's rows, each with the fields below. A page past the last MUST answer an
empty `results` with the true `totalResults`. Rows MUST NOT be sorted: they come in whatever order the copy holds them
(see CATALOG-012), which can change when the copy is made again.

| Field | Holds |
|---|---|
| `id` | the chart's id |
| `type` | the chart type's name: `Single`, `Double`, `SinglePerformance`, `DoublePerformance`, `CoOp` or `HalfDouble` |
| `shorthand` | the chart's shorthand (see CATALOG-006), never its slot |
| `level` | the chart's level on the mix |
| `noteCount` | the chart's note count on the mix, `null` where the mix holds none |
| `song.name`, `song.type`, `song.imagePath` | the song's name, its cut (`Arcade`, `ShortCut`, `FullSong` or `Remix`) and its jacket's address |

#### Scenario: the last page and one past it
- **GIVEN** the Phoenix catalog holds 120 single charts at level 20
- **WHEN** a script calls `GET api/charts?ChartType=Single&Level=20&Page=4&Count=40`
- **THEN** the answer reads `page` 4, `count` 0, `totalResults` 120 and an empty `results`

### Requirement: CATALOG-016 `GET api/v2/songs` lists a mix's songs by name
`GET api/v2/songs` MUST answer one row per song in the mix (see CATALOG-004), names that differ only in letter case
being one song, ordered by name with letter case ignored, as a v2 list a page at a time (see APICONV-006). Where a song
of ghost charts (see GHOST-005) shares its name with another song, the row MUST be the other song's. It MUST take
`mix` (see APICONV-003), `channel` (see CHANNEL-008), `cursor` and `limit` (see APICONV-007, APICONV-008), checked in
that order, and each row MUST carry the fields below.

| Field | Holds |
|---|---|
| `name` | the song's name, by which songs are keyed: the catalog has no song id |
| `type` | the song's cut: `Arcade`, `ShortCut`, `FullSong` or `Remix` |
| `channel` | the song's channel on the mix (see CHANNEL-007) |
| `artist` | the credited artist, "Unknown" where the catalog has none |
| `durationSeconds` | the song's length in whole seconds, any fraction dropped |
| `imageUrl` | the song's jacket |
| `bpm` | `min` and `max`, both the one tempo where the catalog knows only one; `null` where it knows none |

#### Scenario: a song with no BPM
- **GIVEN** the catalog holds no BPM for a Phoenix song
- **WHEN** a tool reads it from `GET api/v2/songs?mix=Phoenix`
- **THEN** its `bpm` is `null`, not zero

### Requirement: CATALOG-017 What `GET api/v2/charts` accepts
`GET api/v2/charts` MUST answer the mix's charts, ghost charts among them (see GHOST-005), ordered by chart id, as a v2
list a page at a time (see APICONV-006), keeping only the charts every filter sent keeps. It MUST check its parameters in the table's order and answer the
first that fails.

| Parameter | Keeps | Refused with |
|---|---|---|
| `mix`, required | the mix's charts | see APICONV-003 |
| `type` | the charts of the types named | see APICONV-009 |
| `level` | the charts at that level | 400 `invalid-level`, "The level parameter is out of range.", detail "Valid range: 1–29" |
| `addedInVersion`, `addedByVersion`, `addedAfterVersion`, `addedAfter`, `debutedInVersion`, `debut` | see VERSION-005 | see VERSION-006 |
| `channel` | see CHANNEL-008 | see CHANNEL-009 |
| `songType` | the charts whose song is one of the cuts named | see APICONV-009 |
| `cursor`, `limit` | see APICONV-007, APICONV-008 | see APICONV-008 |

#### Scenario: a level out of range
- **GIVEN** a tool holding a valid tool key
- **WHEN** it calls `GET api/v2/charts?mix=Phoenix2&level=30`
- **THEN** the answer is 400 with a problem document of type `invalid-level` and the detail "Valid range: 1–29"

### Requirement: CATALOG-018 What a v2 chart row carries
Every chart row of `GET api/v2/charts`, `GET api/v2/charts/{chartId}` and `GET api/v2/charts/random` MUST carry the
fields below, each as the mix the request names holds it.

| Field | Holds |
|---|---|
| `id` | the chart's id, the same on every mix (see CATALOG-005) |
| `mix` | the mix the request names |
| `originalMix` | the mix the chart first appeared in |
| `addedInVersion`, `addedOn`, `debutVersion`, `debutedOn`, `debut` | see VERSION-003 |
| `channel` | see CHANNEL-007 |
| `songName`, `songType`, `imageUrl` | the song's name, its cut and its jacket |
| `type` | the chart type: `Single`, `Double`, `HalfDouble`, `CoOp`, `SinglePerformance` or `DoublePerformance` |
| `level` | the chart's level on the mix |
| `difficulty` | the chart's difficulty, slot and all (see CATALOG-006) |
| `noteCount` | the mix's own note count, `null` where it holds none (see CATALOG-011) |
| `playerCount` | how many players the chart is for |
| `stepArtist` | the credited step artist, `null` where the catalog has none |
| `legacySlot` | the chart's pre-Exceed slot written as one word (`Crazy`, `AnotherCrazy`), `null` on a chart without one |
| `scoringLevel` | the chart's scoring level on the mix, which every chart carries (see SCLVL-008) |
| `isGhost` | whether the chart is a ghost on the mix (see GHOST-005) |

#### Scenario: a modern chart
- **GIVEN** Conflict S20 on Phoenix, stepped by ANDAMIRO, with 731 notes
- **WHEN** a tool reads it from `GET api/v2/charts?mix=Phoenix`
- **THEN** its row reads `type` `Single`, `level` 20, `difficulty` "S20", `noteCount` 731, `playerCount` 1 and `legacySlot` `null`

### Requirement: CATALOG-019 `GET api/v2/charts/{chartId}` answers one chart on one mix
`GET api/v2/charts/{chartId}` MUST answer the chart's row (see CATALOG-018) on the mix `mix` names. It MUST check `mix`
first (see APICONV-003), and MUST answer a chart the mix does not hold with a 404 of type `not-found` and the detail
"No chart with that id exists in this mix." (see APICONV-004).

#### Scenario: a chart on the mix asked about
- **GIVEN** a chart Phoenix 2 lists at D21
- **WHEN** a tool calls `GET api/v2/charts/{chartId}?mix=Phoenix2` with its id
- **THEN** the answer is that chart's row with `level` 21
