---
prefix: BULKADD
claims:
  routes: [/Admin/BulkAddCharts]
---
# Bulk Add Charts - adding a patch's new songs and charts

## Purpose

When a Phoenix 2 patch brings new songs, the maintainer adds them on `/Admin/BulkAddCharts` in one pass: they upload
one JSON file describing the songs and their charts, read a preview that checks every song against the file's own
rules and against the catalog, pick the Phoenix 2 version the batch belongs to, and confirm. Confirm creates each new
song with its Korean name, its channel and its jacket, and each of its charts with its level, step artist, video and
version. The page is the maintainer's alone (see NAV-017), creates Phoenix 2 content only and has no mix picker. What
a version filter means, what a song's channel does on the site, how a shared video's sides are decided, and how the
weekly import and the PIU Center crawl settle the charts they could not find have their own specs. A chart's video is
the YouTube video its id names; YouTube itself is not described here, and neither is how the file is gathered, by
hand or by the maintainer's own tooling.

## Requirements

### Requirement: BULKADD-001 One JSON file per batch, read as it is chosen
The page MUST take its batch as one file chosen with Upload JSON, the picker offering `.json` files, and MUST read it
as soon as it is chosen: the file's name shows beside the button, and the preview and any earlier results give way to
the new file's. A file over 5 MB MUST be refused with "File is too large — 5 MB max." and no preview. Upload JSON MUST
be off while a batch is being created.

#### Scenario: a file that is too large
- **GIVEN** the maintainer is on `/Admin/BulkAddCharts`
- **WHEN** they choose a 6 MB file `patch.json`
- **THEN** `patch.json` shows beside Upload JSON, with "File is too large — 5 MB max."
- **AND** no song is previewed

### Requirement: BULKADD-002 The file's songs
The file MUST be a JSON object holding a `songs` array, and each song MUST be read as the table says, with an error
on the song for each rule it breaks. Property names MUST be matched ignoring letter case, a property the table does
not name MUST be ignored, a number MUST be read whether or not it is quoted, text MUST be read without the spaces
around it, a blank one counting as missing, and trailing commas and comments (`//` and `/* */`) MUST be accepted.

| Song field | Required | Accepted | Becomes |
|---|---|---|---|
| `name` | yes | any text | the song's name |
| `koreanName` | yes | any text | the song's Korean name |
| `artist` | yes | any text | the song's artist |
| `type` | yes | `Arcade`, `ShortCut`, `FullSong` or `Remix`, ignoring case | the song's type |
| `minBpm`, `maxBpm` | yes, both | numbers above 0, `maxBpm` not below `minBpm`; fractions allowed, the catalog keeping two decimal places | the song's BPM |
| `durationSeconds` | yes | a whole number from 1 to 3600 | the song's length |
| `imageUrl` | yes | an absolute `http` or `https` address | the song's jacket (see BULKADD-011) |
| `channel` | no | a channel token, read as CHANNEL-004 says: `Original`, `KPop`, `WorldMusic`, `JMusic`, `Xross` or `RiseVol1` | the song's channel on Phoenix 2; missing, or text that names no channel, is a warning and the song gets no channel, while a bare JSON number fails the song's read (see BULKADD-005) |
| `charts` | yes | at least one chart (see BULKADD-003) | the song's charts |

#### Scenario: a song with its BPM range upside down
- **GIVEN** a file whose one song gives `minBpm` 180 and `maxBpm` 150
- **WHEN** the maintainer uploads it
- **THEN** the song's card shows a BPM error and the Has errors chip

#### Scenario: a song with no channel
- **GIVEN** a file whose one song is new and valid except that it names no `channel`
- **WHEN** the maintainer uploads it
- **THEN** the song's card carries a warning that it imports with no channel, listing the five accepted values
- **AND** the song is Ready

### Requirement: BULKADD-003 Each song's charts
Each entry of a song's `charts` MUST be read as the table says, an error on a chart naming it by its place in the
list ("Chart 2: ...") and counting against its song.

| Chart field | Required | Accepted | Becomes |
|---|---|---|---|
| `type` | yes | `Single`, `Double` or `CoOp`, ignoring case; no other chart type | the chart's type |
| `level` | yes | a whole number from 1 to 29; on a `CoOp` chart, the player count | the chart's level on Phoenix 2 |
| `stepArtist` | yes | any text | the chart's step artist |
| `youtubeHash` | yes | a YouTube video id alone - letters, digits, `-` and `_` - never an address | the chart's video, the YouTube video that id names |
| `channelName` | no | any text; missing or blank is `PUMP IT UP Official` | the video's channel name, shown only under Update Chart (see VIDEO-011) |

#### Scenario: a video given as an address
- **GIVEN** a file whose song's first chart gives a full YouTube address as its `youtubeHash`
- **WHEN** the maintainer uploads it
- **THEN** the song's card shows "Chart 1:" with an error saying the value must be only the video id, not a URL

### Requirement: BULKADD-004 A file that cannot be read stops the whole preview
A file the page cannot read as a batch MUST show one error for the whole file, as the table says, and preview no
song.

| The file | The error |
|---|---|
| empty or blank | "Input is empty — paste a JSON blob." |
| not JSON | "Invalid JSON: " and the reader's own message |
| JSON that is not an object with a `songs` property | "Top-level JSON must be an object with a \"songs\" array." |
| `songs` that is not an array | "\"songs\" must be an array." |
| `songs` that is empty | "\"songs\" array is empty — nothing to create." |

#### Scenario: an empty songs array
- **GIVEN** a file holding `{ "songs": [] }`
- **WHEN** the maintainer uploads it
- **THEN** the page shows "\"songs\" array is empty — nothing to create."
- **AND** no song is previewed

### Requirement: BULKADD-005 One bad song never hides the others
Every entry of `songs` MUST get its own card listing all of its own errors, so a song with errors never stops the others
being checked. An entry that cannot be read as a song - one that is not an object, or that holds a value of the wrong
kind, such as a bare number where text belongs, text that is no number where a number belongs, or a fraction where a
whole number does - MUST carry one error and no other: "Entry must be a JSON object." for a `null`, and "Entry could not
be read: " with the reader's own message for anything else. A song whose `name` repeats an earlier song's in the same
file, ignoring case and surrounding spaces, MUST carry a duplicate error naming the place of the first song of that
name, the first carrying none. The one exception is a `null` among a song's `charts`, which MUST stop the whole preview,
no song previewed.

#### Scenario: the same song twice
- **GIVEN** a file of three new, otherwise valid songs, songs 1 and 3 both named "District 1", the second spelled "district 1"
- **WHEN** the maintainer uploads it
- **THEN** song 3's card says "Duplicate song name — 'district 1' already appears as song 1 in this blob."
- **AND** song 1 is Ready

#### Scenario: a level written as a fraction
- **GIVEN** a file of two songs, the first new and valid, the second giving one of its charts `"level": 22.5`
- **WHEN** the maintainer uploads it
- **THEN** song 2's card carries the one error "Entry could not be read: " with the reader's message
- **AND** song 1 is Ready

### Requirement: BULKADD-006 The preview checks each song against the catalog
Each song without errors MUST be checked by name, ignoring case, against the songs that have a chart on Phoenix 2 and
the songs that have one on Phoenix, read from the catalog as it stands when the file is chosen, as the table says.

| The name belongs to | Its card | On Confirm |
|---|---|---|
| a song with a chart on Phoenix 2 | Will be skipped, with the warning "Already exists in the Phoenix 2 catalog — will be skipped." | skipped |
| a song with a chart on Phoenix and none on Phoenix 2 | Ready, with the notice "Exists in the Phoenix catalog — carried-over name collision, verify this is intentional." | created as a new song of that name (see BULKADD-011) |
| no song with a chart on either, though an older mix may carry one | Ready, with no notice | created as a new song (see BULKADD-011) |

#### Scenario: a song already on Phoenix 2
- **GIVEN** the Phoenix 2 catalog already holds "District 1"
- **WHEN** the maintainer uploads a file naming "District 1"
- **THEN** the song's card shows Will be skipped and "Already exists in the Phoenix 2 catalog — will be skipped."

### Requirement: BULKADD-007 The preview shows each song as it will be created
Above the cards the preview MUST count the songs that are Ready, that Will be skipped and that Has errors, as
"Ready: N", "Will be skipped: N" and "Has errors: N". Each card MUST head with the song's place in the file and its
name, such as "1. District 1", the name reading "Song N" when the song gives none, and its chip. A song without errors
MUST then show its jacket and its Song Name, Korean Name, Song Artist, Song Type (`Arcade`, `ShortCut`, `FullSong` or
`Remix`), Channel by name or "—" (see CHANNEL-004), BPM, a BPM that changes written as its lowest BPM, `~`, its lowest
BPM again, and Duration in minutes and seconds, with one chip per chart reading its type's shorthand, level and step
artist, such as "S22 · EXC" or "CoOp2 · EXC". Every card MUST end with its errors, then its warnings and notices. The
errors and warnings the file's own rules raise (BULKADD-002 to BULKADD-005) MUST be written in English in every
language.

#### Scenario: a ready song's charts
- **GIVEN** a file whose one song, new and valid, has a Single 22 and a Double 24 stepped by EXC
- **WHEN** the maintainer uploads it
- **THEN** the card shows the chips "S22 · EXC" and "D24 · EXC"
- **AND** the counts read "Ready: 1", "Will be skipped: 0" and "Has errors: 0"

### Requirement: BULKADD-008 One Phoenix 2 version for the whole batch
Every chart a batch creates MUST be stamped with the one Phoenix 2 version picked under Version. The list MUST offer
Phoenix 2's versions newest first, each reading "v", its name, its release date ("—" when it has none) and how many
Phoenix 2 charts were added in it, such as "v1.02.0 · 2026-10-15 · 35", with the newest picked when the page opens;
while Phoenix 2 has no version, a batch needs New version. Turning on New version MUST turn the list off and ask for a
Version name, required and at most 16 characters, kept as typed less the spaces around it, and an optional Release
date. The list and New version MUST be off while a batch is being created.

#### Scenario: a new version
- **GIVEN** the newest Phoenix 2 version is 1.02.0
- **WHEN** the maintainer confirms a batch with New version on, "1.03.0" entered and no release date
- **THEN** the batch's charts are stamped with 1.03.0
- **AND** 1.03.0 is Phoenix 2's newest version, with no release date

### Requirement: BULKADD-009 Confirm waits for a clean batch
Under the preview, Confirm and Create MUST show how many songs it will create, such as "Confirm and Create (9)", and
MUST stay off while a batch is being created, while no version is chosen, while any song has an error and while no
song is Ready. An error on any one song MUST block the whole batch; a skipped song, a warning and a notice MUST NOT. A
file refused for its size (see BULKADD-001) or stopped by a whole-file error (see BULKADD-004) MUST show no Confirm
and Create.

#### Scenario: one bad song in ten
- **GIVEN** a file of ten songs, nine Ready and one whose `durationSeconds` is 0
- **WHEN** the maintainer looks at Confirm and Create
- **THEN** it reads "Confirm and Create (9)" and is off

#### Scenario: every song already there
- **GIVEN** a clean file whose every song Will be skipped
- **WHEN** the maintainer looks at Confirm and Create
- **THEN** it reads "Confirm and Create (0)" and is off

### Requirement: BULKADD-010 The version is settled before any song
Confirm MUST settle the batch's version before it creates anything. The version picked under Version MUST be used
as it is. A New version name MUST be added to Phoenix 2 as its newest version (see VERSION-001), with the Release date
given or none, unless Phoenix 2 already has that name, in which case the version already there MUST be used, its
release date unchanged. A version settled this way MUST stay whatever then happens to the songs. When the version
cannot be settled, the page MUST say "Failed: " with the version's name, " · " and the error, create nothing, and keep
the batch on screen to try again.

#### Scenario: a new version that names an existing one
- **GIVEN** Phoenix 2 already has version 1.02.0, released 2026-10-15
- **WHEN** the maintainer confirms a batch with New version "1.02.0" and release date 2026-11-20
- **THEN** the batch's charts are stamped with the existing 1.02.0
- **AND** 1.02.0's release date stays 2026-10-15

### Requirement: BULKADD-011 What Confirm creates for each song
For each Ready song, Confirm MUST create a new song and new charts as the table says, each chart with an id of its
own (see CATALOG-005), and MUST NOT add an existing song or chart to Phoenix 2: a song named like a Phoenix song, or
like a song only an older mix carries, becomes a second song of that name, with charts of its own.

| Created | From the file |
|---|---|
| a new song | its `name`, `artist`, `type`, BPM and `durationSeconds`, and its jacket |
| the song's Korean name | its `koreanName`, always added as a new one |
| the song's channel on Phoenix 2 (see CHANNEL-004) | its `channel`; none when the file names none |
| a new chart per entry of `charts`, Phoenix 2 the mix it first appeared in | its `type` and `stepArtist`, and on a `CoOp` chart a player count of its `level` |
| the chart's place on Phoenix 2 | its `level`, and the batch's version (see BULKADD-008) |
| the chart's video | its `youtubeHash` and `channelName`, registered as VIDEO-007 says, so two singles of one song sharing a video get their sides (see VIDEO-008) |

#### Scenario: a song on its way back
- **GIVEN** the Phoenix catalog holds "Conflict" and the Phoenix 2 catalog does not
- **WHEN** the maintainer confirms a batch naming "Conflict" with one Double 24
- **THEN** a new song "Conflict" is created with one new D24 that first appeared on Phoenix 2
- **AND** the Phoenix "Conflict" and its charts are unchanged

### Requirement: BULKADD-012 Songs are created one at a time, and a failure stops only its own song
Confirm MUST create the songs in the file's order, a progress bar showing how far it has got, and a song that fails
MUST be reported (see BULKADD-013) without stopping the songs after it. A song's parts MUST be saved one after
another, the song first, then its Korean name, its channel and each chart with its place and video, and what was
saved before a failure MUST stay saved, so a failed song can be left with none of its charts or some of them. The
preview MUST NOT check the lengths the catalog can hold, so a value the table names passes the preview and fails its
song at Confirm.

| The value | Fails at | Left saved |
|---|---|---|
| `artist` over 128 characters, or `name` over 450 | the song | nothing |
| `name` of 129 to 450 characters, or `koreanName` over 128 | the song's Korean name | the song, with no Korean name, channel or chart |
| `stepArtist` over 128 characters, `channelName` over 30, or `youtubeHash` over 34 | that chart | the song, its Korean name and channel, and its earlier charts |

#### Scenario: a failure in the middle
- **GIVEN** a batch of three Ready songs, the second one's only chart naming a `channelName` of 40 characters
- **WHEN** the maintainer confirms it
- **THEN** the first and third songs are created with their charts
- **AND** the second song is left with no chart and reads Failed with the error

### Requirement: BULKADD-013 The results of a batch
As each song is done, the page MUST add it to Results by name with its status and detail, as the table says. When
the batch ends, the page MUST clear the preview, turn New version off, read the version list again with the batch's
version picked, and say "Created: N · Skipped: N · Failed: N", as a warning when any song failed.

| Status | Detail |
|---|---|
| Created | the song's charts, each its type's shorthand and level, such as "S22, D24" |
| Skipped | "Already exists in the Phoenix 2 catalog — will be skipped." |
| Failed | the error |

#### Scenario: a batch of two new songs and one skipped
- **GIVEN** a clean file of three songs, the second already on Phoenix 2
- **WHEN** the maintainer confirms it
- **THEN** Results lists the first and third as Created and the second as Skipped
- **AND** the page says "Created: 2 · Skipped: 1 · Failed: 0"

### Requirement: BULKADD-014 Uploading the file again retries what failed
Uploading the same file again MUST check it against the catalog as it then stands (see BULKADD-006): a song a batch
created reads Will be skipped, so a second Confirm creates only the songs that did not reach Phoenix 2. A failed song
that got none of its charts onto Phoenix 2 MUST read Ready, and confirming it MUST create a second song of that name
with all of its charts, the first left with none; one that got some of its charts there MUST read Will be skipped,
and its other charts MUST NOT be created.

#### Scenario: retrying a partial batch
- **GIVEN** a batch created songs 1 and 3 and failed song 2 before any of its charts
- **WHEN** the maintainer opens the page again and uploads the same file
- **THEN** songs 1 and 3 read Will be skipped and song 2 reads Ready

### Requirement: BULKADD-015 When the new songs show
When a batch ends it MUST refresh what Clear Cache refreshes (see CATALOG-013), so Phoenix 2's chart list and every
chart's video show the batch's songs, charts and videos from the next time they are read, as does the version list (see
VERSION-012). A new chart's own page, by its address or its id permalink, MUST answer within an hour (see CPAGE-003),
and an official import MUST map a song title written in Korean to the batch's song (see IMPMAP-006) within 48 hours,
since PIU Scores keeps its Korean song names in copies a batch does not refresh.

#### Scenario: the chart list right after a batch
- **GIVEN** a batch has just created "District 1" with an S22
- **WHEN** a visitor whose mix in view is Phoenix 2 next opens `/Charts`
- **THEN** District 1's S22 is on it

### Requirement: BULKADD-016 A batch settles nothing else
A batch MUST create only what BULKADD-010 and BULKADD-011 say and MUST announce nothing; what else a new chart needs
MUST arrive as the table says, never from the batch.

| After the batch | Until |
|---|---|
| a weekly import's row for the chart under Missing charts on `/Admin/OfficialLeaderboards` stays | the maintainer resolves it there (see SWEEP-021) |
| the chart has no PIU Center analysis | a PIU Center crawl or snapshot upload binds its key and banks it (see PIUC-007, PIUC-008) |
| the chart has no note count | one is learned (see CATALOG-010) |
| the chart has no step chart | one is banked (see STEPS-001) |

#### Scenario: a chart the weekly import could not find
- **GIVEN** the weekly import listed a Phoenix 2 D24 of "District 1" under Missing charts
- **WHEN** the maintainer confirms a batch that creates that chart
- **THEN** the chart is still listed under Missing charts until the maintainer resolves it
