---
prefix: PATCH
---
# New patch - a Phoenix 2 update's songs, gathered and checked

## Purpose

When Phoenix 2 gets an update, PIUGAME posts a notice that names its new songs, and the charts' videos go up on the
official YouTube channel. On the Charts page of the admin home the maintainer has the site gather all of it, compare the
sources with each other and with the catalog, and say what the update holds and what doesn't agree. This spec holds where
each thing comes from and what has to agree. Adding songs from a file the maintainer made is stated by Bulk Add Charts
(see BULKADD-001). PIUGAME and YouTube themselves are not described here.

## Requirements

### Requirement: PATCH-001 Looking for the next update
"New patch", first on `/Admin/Charts`, MUST say which update came in last, with its day and how many songs and charts it
had, and offer "Look for the next one", which reads PIUGAME's notices of Phoenix 2 updates. With a newer update there, it
MUST gather it (see PATCH-002); with none, it MUST say "Nothing newer than" and the last one's version. The site MUST
NOT look by itself. Where the site has no key for YouTube (`YouTube:ApiKey`), the button MUST be off and say so.

#### Scenario: nothing new
- **GIVEN** 1.04.0 is Phoenix 2's newest version in the catalog, and PIUGAME's newest update notice is the one for 1.04.0
- **WHEN** the maintainer presses Look for the next one
- **THEN** it says "Nothing newer than 1.04.0"

### Requirement: PATCH-002 An update is gathered in five steps that write nothing
Gathering an update MUST run the table's steps in order, each ticking off with what it found (see STATLIB-007), as one
press of the run log (see RUNLOG-001), and MUST change nothing in the catalog, on YouTube or on PIUGAME but the account's
language (see PATCH-005). A step that fails MUST stop there with its reason, and the press MUST be offered again.

| Step | What it says when done |
|---|---|
| Read PIUGAME's notice | the version, how many songs, and how many charts it lists |
| Find the videos on YouTube | how many videos, and how many charts have exactly one |
| Take names and jackets from PIUGAME | how many jackets and how many Korean names |
| Look for them in the catalog | how many are new, and how many came from RISE and join their charts |
| Settle what doesn't agree | how many things don't agree |

#### Scenario: version 1.04.0
- **GIVEN** the notice for 1.04.0 names ten songs with 90 charts, and nothing of it is in the catalog but two songs from RISE
- **WHEN** the five steps are done
- **THEN** they say ten songs and 90 charts, one video for every chart, ten jackets and ten Korean names, and eight new songs with two that join their charts
- **AND** the catalog is as it was

### Requirement: PATCH-003 Where each thing comes from
A song of an update MUST be put together as the table says. What a source doesn't have MUST be left open, never guessed.

| What | From |
|---|---|
| the version and its day | the notice's title and its day in Korea |
| which songs, and their channel | the notice, the songs it lists under STEAM LINK in R!SE Vol.1; a category that names no channel PIU Scores has (see CHANNEL-001) is left open |
| the artist | the videos' own words, such as "Kep1er (케플러)"; the notice where they give none |
| the BPM | the notice; the videos where it gives none |
| the charts | the notice's list; for a song it names without one, every chart its videos show |
| the song's name, as the site keeps it | PIUGAME's boards in English |
| the Korean name | PIUGAME's boards in Korean, as they are written there |
| the jacket | PIUGAME's boards |
| the type of the song | its name on the boards: a short cut, a full song, a remix, or arcade |
| the length | the song's background video, or the shortest of its charts' videos where it has none |
| each chart's video and step artist | the chart's own video on the official YouTube channel (see PATCH-004) |

#### Scenario: a song named without its charts
- **GIVEN** the notice for 1.02.0 names a song that came from RISE and lists no charts for it, and the channel has nine chart videos of it
- **WHEN** the update is gathered
- **THEN** the song has those nine charts, each with its own video

### Requirement: PATCH-004 A chart's video is the one whose title names it
A video MUST belong to a chart when its title holds the song's name, letter case, spaces, punctuation and Korean letters
aside, and the chart's kind and level. Only videos of the official channel that went up since the last update came in
MUST be looked at, and a background video, a teaser or a video of RISE MUST NOT count as a chart's. Where the title and
the video's own words disagree on a level, the title MUST win.

#### Scenario: a title in Korean first
- **GIVEN** a video is called "더 라스트 스탠드 (The Last Stand) S18"
- **WHEN** the update's songs are matched
- **THEN** it is the video of The Last Stand's S18

### Requirement: PATCH-005 Korean names are read without getting in the import's way
Reading the Korean names switches the language of the account the weekly import signs in with (see SWEEP-009). The site
MUST NOT do so while a weekly import runs, MUST put the language back to English whatever happens in between, and MUST NOT
let a weekly import start before it is back.

#### Scenario: PIUGAME stops halfway
- **GIVEN** the site has read four of ten Korean names, and the fifth fails
- **WHEN** the step ends
- **THEN** the account's language is English again
- **AND** the step says why it failed

### Requirement: PATCH-006 What the catalog already has
Each song MUST be looked for in the catalog by its name and by its Korean name, letter case and punctuation aside, and
MUST be put in one row of the table.

| The catalog has | The song |
|---|---|
| nothing like it | is new |
| nothing of that name, but a song by the same artist whose name holds this one's, is held by it or differs in at most two letters | doesn't agree (see PATCH-007) |
| the song on Rise, and not on Phoenix 2 | joins: each single is paired with the Rise single it was made from, in order of level, at most one level apart; every other chart is new |
| the song with all of the update's charts on Phoenix 2 | is in already, and is left out |
| the song on Phoenix 2 with other charts, or on another mix only | doesn't agree (see PATCH-007) |

#### Scenario: a song from RISE
- **GIVEN** Bamboo is on Rise with singles 7, 13 and 17, and the update has it with S7, S13, S17 and D18
- **WHEN** it is looked for in the catalog
- **THEN** its three singles join the charts Rise has, and the D18 is new

### Requirement: PATCH-007 What has to agree before a song is ready
A song MUST be ready when every row of the table holds, and MUST otherwise be listed under "What doesn't agree" with the
row that doesn't, in words, and what each source says.

| Has to hold |
|---|
| every chart has exactly one video |
| its charts of level 20 and over are the ones PIUGAME's boards have for the song |
| the BPM of the notice, where it gives one, is the BPM of its videos |
| it has a jacket, a length and a step artist for each chart |
| its Korean name is there, and no other song in the catalog or in the update has it |
| the catalog has nothing like it, or it joins a song of Rise without a pair left open |

#### Scenario: two sources, two speeds
- **GIVEN** the notice says 129 BPM for BUBBLE GUM, and all eight of its videos say 119
- **WHEN** the update is gathered
- **THEN** BUBBLE GUM stands under "What doesn't agree", with both numbers and who says which

### Requirement: PATCH-008 The gathered update is shown before anything else happens
Once gathered, the update MUST be shown on `/Admin/Charts`: its version and day, every song with its jacket, artist,
channel, BPM, charts and whether it came from RISE, and what doesn't agree. It MUST be there on the next visit too, until
a newer one is gathered, it is in, or the site restarts.

#### Scenario: coming back later
- **GIVEN** 1.04.0 was gathered this morning and nothing else was done
- **WHEN** the maintainer opens `/Admin/Charts` in the evening
- **THEN** its ten songs are listed as they were
