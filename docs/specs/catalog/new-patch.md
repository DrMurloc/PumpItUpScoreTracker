---
prefix: PATCH
---
# New patch - a Phoenix 2 update's songs, gathered, checked and brought in

## Purpose

When Phoenix 2 gets an update, PIUGAME posts a notice that names its new songs, and the charts' videos go up on the
official YouTube channel. On the Charts page of the admin home the maintainer has the site gather all of it, compare the
sources with each other and with the catalog, and bring the songs in, with what doesn't agree settled or left for the
maintainer. This spec holds where each thing comes from, what has to agree and what goes in. Adding songs from a file the maintainer made is stated by Bulk Add Charts
(see BULKADD-001). PIUGAME and YouTube themselves are not described here.

## Requirements

### Requirement: PATCH-001 Looking for the next update
"New patch", first on `/Admin/Charts`, MUST say which update came in last, with its day and how many songs and charts it
had, and offer "Look for the next one", which reads PIUGAME's notices of Phoenix 2 updates. When a newer one is out, the
earliest when there are several, it MUST say so, with its day, and offer "Bring in" and its version (see PATCH-009),
until the site restarts. An update whose notice has neither a song nor anything that can't be read MUST be passed over
and named. With none left, it MUST say "Nothing newer than" and the last one's version. The site MUST NOT look by
itself. Where the site has no key for YouTube (`YouTube:ApiKey`), and while a weekly import runs, the button MUST be off
and say why.

#### Scenario: nothing new
- **GIVEN** 1.04.0 is Phoenix 2's newest version in the catalog, and PIUGAME's newest update notice is the one for 1.04.0
- **WHEN** the maintainer presses Look for the next one
- **THEN** it says "Nothing newer than 1.04.0"

### Requirement: PATCH-002 An update is gathered in five steps that write nothing, and then added
Bringing an update in MUST run the table's steps in order, each ticking off with what it found (see STATLIB-007), as one
press of the run log (see RUNLOG-001). The steps before the last MUST change nothing in the catalog, on YouTube or on PIUGAME but the account's
language (see PATCH-005). A step that fails MUST stop there with its reason, and the press MUST be offered again.

| Step | What it says when done |
|---|---|
| Read PIUGAME's notice | the version, how many songs, and how many charts it lists |
| Find the videos on YouTube | how many videos, and how many charts have exactly one |
| Take names and jackets from PIUGAME | how many jackets and how many Korean names |
| Look for them in the catalog | how many are new, how many came from RISE and join their charts, how many are in already or lack charts, and how many may be in already |
| Settle what doesn't agree | how many things were settled, and how many are left for the maintainer |
| Add them | how many songs and charts are in, how many half-doubles RISE MIX got, and how many songs wait |

#### Scenario: version 1.04.0
- **GIVEN** the notice for 1.04.0 names ten songs with 90 charts, and nothing of it is in the catalog but two songs from RISE
- **WHEN** the first five steps are done
- **THEN** they say ten songs and 90 charts, one video for every chart, ten jackets and ten Korean names, and eight new songs with two that join their charts
- **AND** the catalog is as it was

### Requirement: PATCH-003 Where each thing comes from
A song of an update MUST be put together as the table says. What a source doesn't have MUST be left open, never guessed.

| What | From |
|---|---|
| the version and its day | the notice's title and its day in Korea |
| which songs, and their channel | the notice, the songs it lists under STEAM LINK in R!SE Vol.1; a category that names no channel PIU Scores has (see CHANNEL-001) is left open |
| the artist | the videos' own words, such as "Kep1er (케플러)", as most of them spell it; the notice where they give none |
| the BPM | the notice; the videos where it gives none |
| the charts | the notice's list; for a song it names without one, every chart its videos show so far, which waits for the maintainer (see PATCH-010) |
| the song's name, as the site keeps it | PIUGAME's boards in English |
| the Korean name | PIUGAME's boards in Korean, as they are written there |
| the jacket | PIUGAME's boards, copied to the site's own pictures; where that fails, PIUGAME's own is shown and the page says so |
| the type of the song | its name on the boards: a short cut, a full song, a remix, or arcade |
| the length | the song's background video, or the shortest of its charts' videos where it has none |
| each chart's video and step artist | the chart's own video on the official YouTube channel (see PATCH-004) |

#### Scenario: a song named without its charts
- **GIVEN** the notice for 1.02.0 names a song that came from RISE and lists no charts for it, and the channel has nine chart videos of it
- **WHEN** the update is gathered
- **THEN** the song has those nine charts, each with its own video

### Requirement: PATCH-004 A chart's video is the one whose title names it
A video MUST belong to a chart when its title holds the song's name, letter case, spaces, punctuation and Korean letters
aside, and the chart's kind and level. Only videos that went up on the official channel since the day of the update
before, in Korea, MUST be looked at, and a background video, a teaser or a video of RISE MUST NOT count as a chart's.
Where the title and the video's own words disagree on a level, the title MUST win.

#### Scenario: a title in Korean first
- **GIVEN** a video is called "더 라스트 스탠드 (The Last Stand) S18"
- **WHEN** the update's songs are matched
- **THEN** it is the video of The Last Stand's S18

### Requirement: PATCH-005 Korean names are read without getting in the import's way
Reading the Korean names switches the language of the account the weekly import signs in with (see SWEEP-009). The site
MUST NOT do so while a weekly import runs, MUST put the language back to English whatever happens in between, and MUST
NOT let a weekly import start before it is back. Bring in MUST be off while a weekly import runs. This holds within one
running site; after a restart in between, the import's next sign-in sets the language (see SWEEP-009).

#### Scenario: PIUGAME stops halfway
- **GIVEN** the site has read four of ten Korean names, and the fifth fails
- **WHEN** the step ends
- **THEN** the account's language is English again
- **AND** the step says why it failed

### Requirement: PATCH-006 What the catalog already has
Each song MUST be looked for in the catalog by its name, letter case and punctuation aside, and MUST be put in one row
of the table. A ghost chart (see GHOST-001) MUST NOT count as being on Phoenix 2.

| The catalog has | The song |
|---|---|
| nothing like it | is new |
| nothing of that name, but a song by the same artist whose name holds this one's, is held by it or differs in at most two letters | doesn't agree (see PATCH-007) |
| several songs of that name, and not exactly one of them on Phoenix 2 | doesn't agree |
| a song of that name by the same artist on Rise, and on no older mix | joins: each single is paired with the Rise single it was made from, in order of level, at most one level apart; every other chart is new |
| a song of that name on Rise by another artist | doesn't agree |
| a song of that name on an older mix, and not on Phoenix 2 | doesn't agree |
| another song with its Korean name | doesn't agree; a Korean name alone never joins |
| the song with all of the update's charts on Phoenix 2 | is in already, and is left out |
| the song on Phoenix 2 from this update, with some of its charts missing | gets the charts it lacks |
| the song on Phoenix 2 with other charts | is left out, and the page says which charts differ |

#### Scenario: a song from RISE
- **GIVEN** Bamboo is on Rise with singles 7, 13 and 17, and the update has it with S7, S13, S17 and D18
- **WHEN** it is looked for in the catalog
- **THEN** its three singles join the charts Rise has, and the D18 is new

### Requirement: PATCH-007 What has to agree before a song is ready
A song MUST be ready when every row of the table holds, and MUST otherwise be listed under "What doesn't agree" with the
row that doesn't, in words, and what each source says. What belongs to no song MUST be listed there too and hold no song
back: a line of the notice that can't be read, a count of songs that doesn't match, and videos of a song neither the
notice nor Phoenix 2 has.

| Has to hold |
|---|
| every chart has exactly one video, and every video of the song names a chart it has |
| PIUGAME's boards have exactly one song of its name, with the same charts of level 20 and over |
| the notice, where it gives one, and all of its videos say the same BPM |
| it has an artist, a BPM, a length, a jacket, at least one chart, and a step artist for each chart with a video |
| the notice lists its charts: where only its videos show them, one may still be missing |
| every chart the notice lists for it can be read |
| its Korean name is there, and no other song in the catalog or in the update has it |
| the catalog has nothing like it, or it joins a song of Rise with no pair left open and no Rise single left over |
| nothing about it has changed since the maintainer last saw it |

#### Scenario: two sources, two speeds
- **GIVEN** the notice says 129 BPM for BUBBLE GUM, and all eight of its videos say 119
- **WHEN** the update is gathered
- **THEN** BUBBLE GUM stands under "What doesn't agree", with both numbers and who says which

#### Scenario: a video that isn't up yet
- **GIVEN** the notice for 1.02.0 names The Last Stand without its charts, the video of its D14 isn't up yet, and nothing else about it disagrees
- **WHEN** the update is brought in
- **THEN** The Last Stand stands under "What doesn't agree" with the eight charts its videos show, and doesn't go in

### Requirement: PATCH-008 What an update brought is shown
While an update comes in and afterwards, `/Admin/Charts` MUST show it: its version and day, every song with its jacket,
artist, channel, BPM, charts and whether it came from RISE, what didn't agree and how it was settled, and the songs that
wait. It MUST be there on the next visit too, until a newer one is found.

#### Scenario: coming back later
- **GIVEN** 1.04.0 came in this morning, with one BPM settled
- **WHEN** the maintainer opens `/Admin/Charts` in the evening
- **THEN** its ten songs are listed, and "What didn't agree" says which number went in and why

### Requirement: PATCH-009 One press brings the ready songs in, each whole or not at all
"Bring in" MUST add every song that is ready (see PATCH-007), one after another, without asking again. A new song MUST be
created with everything PATCH-003 gives it, and a song from RISE MUST keep its song and the charts it's paired with, which
come to Phoenix 2 at their level there (see CATALOG-005), and get its other charts, its channel, its Korean name and what
the song and those charts have empty: BPM, length, step artist and video. What isn't empty MUST stay as it is, but for the song's name, which MUST take the spelling
of PIUGAME's boards, because imports find it by that. Every
chart MUST carry the update's version, which is made with its day when Phoenix 2 doesn't have it (see VERSION-001). A
song MUST go in with all of it or with nothing, and one that fails MUST wait with its reason (see PATCH-010) without
stopping the ones after it. Pressing again MUST add only what isn't in yet. When it's done, the lists MUST be read
afresh as BULKADD-015 says, and nothing MUST be announced.

#### Scenario: a restart in the middle
- **GIVEN** the site restarted when six of ten songs were in
- **WHEN** the maintainer presses Bring in 1.04.0 again
- **THEN** the other four go in, and the first six are as they were

### Requirement: PATCH-010 A song that isn't ready waits for the maintainer
A song with something nobody settled MUST NOT go in, and MUST wait on `/Admin/Charts` with its jacket, its charts and
what is missing or doesn't agree, in words, and with a field or a choice for exactly that. "Add the song" MUST then add
it as PATCH-009 says.

A song the notice names without its charts MUST wait with the ones its videos show so far, and ask for nothing but that
press when everything else about it agrees. Until then, each press of Bring in MUST read its videos anew, and MUST NOT
add it. Once it's in, a chart whose video comes later goes in with the next press of Bring in (see PATCH-006).

A chart without a video MUST be allowed to go in without one, and the page MUST say so before. A waiting song MUST count
under what waits for the maintainer (see ADMIN-005) and MUST outlast a restart, until the catalog has it on Phoenix 2,
however it got there. What the maintainer typed for it MUST NOT be kept for another press of Bring in, which asks for it
again; what was picked from a choice, or chosen as PATCH-011 says, MUST be.

#### Scenario: a chart nobody filmed
- **GIVEN** Until Defined CO-OP x2 of 1.02.0 has no official video, and everything else about the song agrees
- **WHEN** 1.02.0 is brought in
- **THEN** the five other songs the notice lists with their charts go in, and Until Defined waits with a field for a video's address
- **AND** pressing Add the song without an address adds it with no video for that chart

#### Scenario: a video that came the next day
- **GIVEN** The Last Stand waits with the eight charts its videos showed yesterday, and the video of its D14 is up now
- **WHEN** the maintainer presses Bring in 1.02.0 again
- **THEN** it still waits, with nine charts
- **AND** pressing Add the song adds it with all nine

#### Scenario: a chart typed wrong
- **GIVEN** the maintainer typed "S16, D18" for a song the notice names without charts, and it still waits for its videos
- **WHEN** they press Bring in 1.02.0 again
- **THEN** the song waits without charts, and its field for them is empty again

### Requirement: PATCH-011 A language model may choose, and nothing else
Where the site has a key for it (`ClaudeApi:ApiKey`), what doesn't agree MUST be put to a language model, once for the
whole update, however often it is pressed, with what each source says and the answers it may give. It MUST answer with
one of those or that the maintainer has to decide. An answer that isn't among them, no answer within two minutes, a
refusal, an answer that was cut off and no key MUST all leave the song waiting. It MUST NOT be asked for a name, a
level, a video or a number that no source gives, nor whether a song's videos show all of its charts, and MUST NOT be
asked at all when nothing in the table disagrees. What it chose MUST be shown with its reason.

| Doesn't agree | It may choose |
|---|---|
| the BPM | one of those the notice and the videos give |
| a chart with several videos | one of them |
| a chart with no video | one of the update's videos that belong to no chart |
| a song the catalog has under a name that is nearly the same, or under the same name by another artist | that it's that song, or that it isn't |

#### Scenario: a line copied from the song above
- **GIVEN** the notice says 129 BPM for BUBBLE GUM, like the song above it, and all eight of its videos say 119
- **WHEN** the language model answers 119
- **THEN** BUBBLE GUM goes in with 119, and the page says so with both numbers

#### Scenario: only the maintainer can tell
- **GIVEN** the notice names a song without its charts, and nothing else about the update disagrees
- **WHEN** the update is brought in
- **THEN** the language model isn't asked, and the song waits for the maintainer

#### Scenario: an answer nobody offered
- **GIVEN** the same two numbers
- **WHEN** the language model answers 124
- **THEN** BUBBLE GUM waits for the maintainer

### Requirement: PATCH-012 The half-doubles of RISE MIX come in as ghost charts
The half-doubles a notice adds to RISE MIX MUST go in with the update as ghost charts of Phoenix 2 (see GHOST-001), on
the songs and at the levels Rise has them; a song named without a level means every half-double Rise has on it. One that
Rise doesn't have under that name and level MUST wait, as PATCH-010 says, for its name on Rise or one of the
half-doubles Rise has on that song, or to be left out.

#### Scenario: two half-doubles
- **GIVEN** a notice adds Conflict HD18 and HD21 to RISE MIX, and Rise has both
- **WHEN** the update is brought in
- **THEN** both are ghost charts on Phoenix 2
