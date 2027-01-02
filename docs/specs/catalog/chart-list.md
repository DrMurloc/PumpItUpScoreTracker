---
prefix: CHLIST
claims:
  routes: [/Charts]
  api: [GET Chart, GET Record]
---
# The chart list - every chart of a mix, or of all of them, to search, filter and sort

## Purpose

`/Charts` lists every chart of the mix in view, or of every mix there ever was, for anyone. A player types part of a
name or a level, presses a quick filter, says more in the drawer, or opens a link somebody sent them, and sorts what's
left. Each result says which mix the chart comes from and, once signed in, how they stand on it. The address holds the
whole search, so it can be kept and shared. What a filter can ask, and what it finds, is the filter language's (see
PQL-001). The parts the list is made of are the component library's (see GAMELIB-006, and MIXKIT-001 for a chart's
line, MIXKIT-007 for the bar of mixes, MIXKIT-010 and MIXKIT-011). The chart's dialog (see DETAILS-001), the score
form (see RECORD-001), the lists To Do and Favorites (see CHARTS-021) and the export (see EXPORT-001) have specs of
their own.

## Requirements

### Requirement: CHLIST-001 Every chart, 24 to a page
`/Charts` MUST list, for anyone, every chart of the mix in view (see CURMIX-007), or of the mixes looked at (see
CHLIST-019), that fits what's asked, each once and never a ghost chart (see GHOST-002). It MUST say how many they are
and name the mix or the mixes, on a phone by the two buttons and the bar alone (see CHLIST-019), and MUST show 24 to a
page, with a pager where there's more than one. An address that names a page past the last MUST show the last one.

#### Scenario: a first look
- **GIVEN** Phoenix 2, the mix in view, has 4,940 charts
- **WHEN** a visitor opens `/Charts`
- **THEN** the search line begins "4,940 charts with"
- **AND** the first 24 stand under it, the highest level first, with a pager

#### Scenario: an old link past the end
- **GIVEN** 37 charts of Phoenix 2 fit a search, which is two pages
- **WHEN** somebody opens it with `Page=9`
- **THEN** the second page shows

### Requirement: CHLIST-002 What's typed finds names, and a level the way players write it
What's typed in the search line (see MIXKIT-011) MUST leave only the charts that have it, letter by letter, in the
order the list is in. Every word MUST begin a word of the song's name, its Korean name, its artist or its step artist,
or stand anywhere in one of them when it has three letters or more, and the artists MUST be known by each name PQL-026
gives them. The words MUST find their chart in any order and spread over several of these names, and capitals, accents
and signs MUST NOT matter. A level among them, written as in the table, MUST ask for that level (see PQL-004). A
number alone MUST be a name, since songs are called 1950. The search MUST NOT become part of the filter. Only the
first 200 letters MUST be read.

#### Scenario: what players type
- **GIVEN** Phoenix 2 is the mix in view
- **WHEN** somebody types what the table gives
- **THEN** the list holds the charts beside it

| Typed | Leaves |
|---|---|
| `slam` | 37 charts: those of the song Slam, and those of the songs credited to SLAM |
| `nimgo slam` | Paradoxx S21 and D25, whose song is by SLAM & Nato and whose steps are by NIMGO |
| `goodnight` | every chart of Good Night, its full song's too |
| `slam s18` | Slam S18 and 1948 S18 |
| `s18`, `S 18` | all 214 charts at S18 |
| `d20-22`, `s20+` | the doubles from 20 to 22, the singles from 20 up |
| `coop`, `co-op 3`, `c3` | every co-op, those for three players |
| `1950` | the charts of the song 1950 |

#### Scenario: a level from before Exceed
- **GIVEN** The Prex 3, the mix in view, has nine singles at 9, and six of them are a Crazy 9
- **WHEN** somebody types what the table gives
- **THEN** the list holds the charts beside it

| Typed | Leaves |
|---|---|
| `s9` | the nine |
| `crazy 9` | the six |

### Requirement: CHLIST-003 A slip finds the nearest name, and says so
Where nothing has the words, each one of four letters or more MUST be taken as the nearest word in the catalog's names
that begins with the same letter: one letter off up to six letters, two off from seven. The list MUST then show what
that finds, under "Nothing is called that. This is {name}", and a press on the name MUST put it into the field. Where
no name is that near, CHLIST-010 applies.

#### Scenario: a letter left out
- **GIVEN** Phoenix 2 has 15 charts of Beethoven Virus and Beethoven Influenza, and nothing called "beethovn"
- **WHEN** somebody types `beethovn`
- **THEN** the 15 are listed, under "Nothing is called that. This is beethoven"

### Requirement: CHLIST-004 Five quick filters, for what's asked most
Over the list MUST stand the quick filters of the table (see MIXKIT-010), the last two only for whoever is signed in.
A press MUST add what the table says to the filter, or take it out again, and leave the rest of the filter as it was.
The first three are one group and the last two another: of a group one MUST be on at a time, and one of each MUST go
together. A quick filter MUST be lit whenever the filter asks the same, however it was written. One the mix has no
answer for MUST NOT be there: "New in" on a mix with one update, "Uprated from" and "Downrated from" on The 1st Dance
Floor, which has no mix before it, and on Exceed, where the scale is new.

| Quick filter | Leaves | Its filter |
|---|---|---|
| "New in v1.03.0", the mix's newest update (see VERSION-011) | what it brought | `version = '1.03.0'` |
| "Uprated from {mix}" | the charts with a higher level than on the mix before | `change = 'Uprated'` (see PQL-028), less the charts that mix didn't have |
| "Downrated from {mix}" | those with a lower one | `change = 'Downrated'`, less the same |
| "Not passed" | what the player hasn't passed on the mix, played or not | `passed = false` |
| "Passed" | what they've passed on it | `passed = true` |

The mix before is the one before it on the main line (see MIXKIT-006), and for a mix beside the main line the newest
of the main line older than it.

#### Scenario: what went up
- **GIVEN** 302 of Phoenix 2's charts have a higher level than on Phoenix, and 36 a lower one
- **WHEN** a visitor presses "Uprated from Phoenix", which says 302
- **THEN** the list holds those 302, and its filter is `change = 'Uprated'`

#### Scenario: a chart the mix before didn't have
- **GIVEN** 369 charts of XX, the mix in view, have a higher level than on the last mix that had them, and 21 of these weren't on Prime 2
- **WHEN** a visitor presses "Uprated from Prime 2"
- **THEN** the list holds the other 348

#### Scenario: one of each group
- **GIVEN** PlayerOne has pressed "Uprated from Phoenix" and "Not passed"
- **WHEN** they press "Downrated from Phoenix"
- **THEN** the list holds the charts that were downrated and that they haven't passed
- **AND** "Uprated from Phoenix" is off, and "Not passed" still on

### Requirement: CHLIST-005 What a result shows, in three looks
The list MUST offer the three looks of GAMELIB-006, Comfortable at first, and MUST remember the one picked as the
`Density__Charts` choice (see ACCOUNT-014). A result MUST show what the table says, with a border as GAMELIB-004 has
it. What's about the player MUST be there only for whoever is signed in. Everything else about the chart is in its
details (see CHLIST-012).

| | Comfortable | Compact | Table |
|---|---|---|---|
| its jacket, its difficulty, the song's name and its cut, unless that's the arcade's | yes | the name only for a screen reader | yes |
| where it's from: "New" when it first came out on this mix, or else "From" and the mix it did, by its short name (see MIXKIT-006) | yes | only for a screen reader | yes |
| who made the song, and who made the steps, as the game credits them | yes | - | yes |
| its BPM, left out where nobody knows it | yes | - | on a wide page (see CHLIST-014) |
| its skills: PIU Center's own picks for it (see SKILLS-022), on a phone two rows of them, held sideways one | yes | - | on a wide page (see CHLIST-014) |
| what it's sorted by (see CHLIST-006) | yes | yes | yes |
| the player's best on the mix: the score in the color of its grade, or a letter on a mix with legacy scoring; "Not played" without one | yes | the letter grade alone | yes |
| Record and To Do (see CHLIST-012) | yes | - | - |

#### Scenario: where a chart is from
- **GIVEN** Good Night S20 first came out on Prime 2, and PlayerOne has 971,204 on it on Phoenix 2
- **WHEN** they see its card with Phoenix 2 in view
- **THEN** it reads "From Prime 2" and 971,204

#### Scenario: nobody signed in
- **GIVEN** a visitor who isn't signed in
- **WHEN** they open `/Charts`
- **THEN** no card says anything of a score, not even "Not played", and none has Record or To Do

#### Scenario: coming back to the Table
- **GIVEN** PlayerOne picked the Table yesterday
- **WHEN** they open `/Charts` today
- **THEN** the results stand as the Table

### Requirement: CHLIST-006 The sorts, and which way each runs
The list MUST open on Level, but for what CHLIST-023 and CHLIST-024 say, and offer the sorts of the table. A press on
another sort MUST run it the way the table gives, and a press on the one in use MUST turn it round. A chart without
the fact MUST come last whichever way it runs, and charts that tie MUST follow by the song's name. A sort somebody
picked MUST be printed on every result, in the words of the table; the one the list opens with isn't.

| Sort | First | Goes by | Printed, and where nobody knows |
|---|---|---|---|
| Level | highest | the level, then the scoring level; a chart without one stands in the middle of its level | - |
| Scoring level | highest | the scoring level a filter's `scoringLevel` asks about (see PQL-002), exact and not rounded | "Scoring level 21.4", "Not rated" |
| Pass Difficulty | hardest | its pass difficulty (see CTIER-001) | "Pass: Very Hard", "Not rated" |
| Popularity | most | how many players have a score on it on the mix (see CSTATS-001), or on a mix with legacy scoring a letter, passed or not | "40 players" |
| Newest content | newest | the day it first came out on any mix | its update there and the day, "v1.03.0 · Nov 24, 2026", or the other mix and its update, "XX · v1.00.0" |
| Name | A to Z | the song's name | - |
| BPM | fastest | the song's fastest speed | "BPM 180", "BPM 100 to 440", "BPM unknown" |
| NPS | highest | its notes per second (see PIUC-010) | "NPS 7.3", "NPS unknown" |
| Duration | longest | the song's length | "2:07", "Length unknown" |
| My grade, signed in | highest | the player's best | the best itself |
| My recent, signed in | newest | when that best was set | "3 days ago", "Today" |
| Yours first, signed in | what they've played | see CHLIST-023; on one mix what they've played there | - |

#### Scenario: the hardest to pass
- **GIVEN** a chart of Phoenix 2 is Very Hard to pass, and another has no pass difficulty yet
- **WHEN** a visitor picks Pass Difficulty
- **THEN** the first stands among the first charts and reads "Pass: Very Hard"
- **AND** the second comes behind every rated one and reads "Not rated"

#### Scenario: the most played on an old mix
- **GIVEN** 12 players have a letter on Beethoven Virus S7 on NXA, two of them broken, and no other chart has as many there
- **WHEN** a visitor sorts the charts of NXA by Popularity
- **THEN** it stands first and reads "12 players"

#### Scenario: turned round
- **GIVEN** a visitor has sorted by BPM, the fastest first
- **WHEN** they press BPM again
- **THEN** the slowest come first, and the songs whose BPM nobody knows still last

### Requirement: CHLIST-007 The address holds the search, and Back goes through it
What's typed, the filter, the sort and the page MUST be read from the address and written back to it with every
change, under the keys of the table and without loading the page again, so that a link opens the same search for
anybody. A key MUST be left out where it says nothing new, and one that names nothing MUST count as missing. A change
to the search, the filter, the sort or the mixes MUST lead to the first page. Each change MUST be one step in the
browser's history, a word typed in one go as well, and Back MUST bring the list as it was, at the height it was left.
The look MUST NOT be part of the address.

| Key | Holds |
|---|---|
| `Text` | what's typed (see CHLIST-002) |
| `Filter` | the filter (see PQL-001) |
| `FilterFrom` | the mixes the filter was written for, only until the list over others is there (see CHLIST-022) |
| `Sort` | the sort by its English name, with `~back` behind it when it's turned round |
| `Mixes` | which mixes are looked at (see CHLIST-019) |
| `You` | `1` while "You" is on (see CHLIST-023) |
| `Page` | the page, from 2 up |

#### Scenario: a link somebody sent
- **GIVEN** 16 of the 37 charts that `slam` finds on Phoenix 2 are singles from S18 up
- **WHEN** somebody with Phoenix 2 in view opens `/Charts?Text=slam&Filter=level >= S18&Sort=BPM~back`
- **THEN** those 16 are listed, the slowest first, with "slam" in the search line

#### Scenario: Back through a search
- **GIVEN** a visitor typed "slam" on `/Charts` without a pause and turned to the second page
- **WHEN** they press Back twice
- **THEN** the first press brings the first page of "slam", and the second every chart

### Requirement: CHLIST-008 An older address opens the same charts
An address of `/Charts` with one of the keys below MUST open the charts it always opened, read as the table says, and
MUST be rewritten in the keys of CHLIST-007 without a step in the history. A name MUST be read in any letter case, a
list by its commas, and a value that names nothing MUST be dropped. `GET Chart` with no chart id and `GET Record` MUST
answer a permanent redirect to `/Charts`, without their query string.

| Older key | Read as |
|---|---|
| `Song`, `SongName` | `Text`. A piece from the middle of a word is found from three letters on |
| `LevelMin`, `LevelMax`, or `Difficulty` for both, with `Type` or `ChartType` | `level between 20-22`, or `level >= 20` with one end; `level between S20-S22` with Single, Double or Co-Op alone; `type in (…)` for any other pick, and beside the level wherever its side would bring other types along (see PQL-004); the co-ops come along by their number of players, but not on a mix where co-ops have levels of their own, as on Infinity |
| `CoOp` | `level in (CoOp2, CoOp3)` |
| `Slots` | `level = Crazy9` with a level, else `level = Crazy` |
| `SongType`, `DebutMix`, `Version`, `StepArtist`, `Channel` | `songType`, `debutMix`, `version`, `stepArtist`, `channel` with `in (…)`, or `version <= '1.01.0'` for a mix's first updates; a channel by its token, or by its place in the game's order from 0 (see CHANNEL-001) |
| `Artist`, `SongArtist` | `artist in (…)`, which finds what they made with others as well (see PQL-026) |
| `Debut=1` | `debut = true` |
| `Badges` | `skill in (…)` |
| `BpmMin`, `NpsMin`, `NoteMin`, `SlMin`, `DurMin` and their `Max` | `bpm`, `nps`, `noteCount`, `scoringLevel` and `duration` from the one to the other, a length in seconds; `DurMax` without `DurMin` keeps the songs whose length nobody knows, as it always did: `duration in (0:00-1:30, none)` |
| `PassDiff`, `ScoreDiff` | `passDifficulty in (…)`, `scoreDifficulty in (…)` |
| `State` | `Unplayed` as `played = false`, `Played` as `played = true`, `Passed` as `passed = true`, `Failed` as `played = true and passed = false`, and `Unplayed` with `Failed` as `passed = false`; any others together joined by `or` |
| `ScoreState` | `passed` as `Passed`, `broken` and `notpassed` as `Failed`, `ungraded` as `Unplayed` |
| `PhxPlate`, `PhxGrade`, `LegGrade` | `plate in (…)`, `grade >= …` |
| `PhxMin`, `PhxMax` | `score` from the one to the other: a pass's score alone, so a broken run is no longer found |
| `RecFrom`, `RecTo` | `recordedDays`, counted from today |
| `Saved` | `savedIn in (…)`; a list with nothing on it finds nothing |
| `Vote` | nothing: it's dropped |
| `Sort`, `Dir` | `Sort` by its name today, such as `DebutEra` as Newest content; `~back` where `Dir` isn't the way that sort runs first |

#### Scenario: a bookmark from last year
- **GIVEN** a visitor with Phoenix 2 in view kept `/Charts?LevelMin=22&LevelMax=22&Type=Single&Badges=twists`
- **WHEN** they open it
- **THEN** the S22s with Twists are listed, and the address reads `Filter=level = S22 and skill = 'Twists'`
- **AND** Back leads to the page they came from

#### Scenario: a link about somebody's own scores
- **GIVEN** a visitor who isn't signed in follows a link to `/Charts?Difficulty=22&State=Unplayed`
- **WHEN** the page opens
- **THEN** every chart at 22 is listed, as CHLIST-011 says

#### Scenario: the address of a page that's gone
- **GIVEN** a bookmark of `/Record`
- **WHEN** a visitor opens it
- **THEN** the answer is a permanent redirect to `/Charts`

### Requirement: CHLIST-009 The first response is the list itself
The first response of `/Charts` MUST carry the heading "Charts", the mix's name, the number of charts and the page of
results its address asks for, a filter's too: each chart by its song's name and its difficulty as a link to its page
(see CPAGE-001), and where it's from. What shows once the live connection is up MUST be the same list, so that nothing
moves under a reader, and the tab MUST keep the title of SEO-018.

#### Scenario: a reader that runs no script
- **GIVEN** 118 charts of Phoenix 2, the mix in view, are at S22
- **WHEN** a reader that runs no script requests `/Charts?Filter=level = S22`
- **THEN** the answer reads "118 charts" and holds 24 links to chart pages

#### Scenario: reading before the page is live
- **GIVEN** a visitor on a slow phone has scrolled to the tenth chart
- **WHEN** the live connection comes up
- **THEN** the tenth chart is still where it was

### Requirement: CHLIST-010 Nothing fits: what to take away
A list without a chart MUST say so and where it looked, and MUST offer the ways out of the table, each with the number
of charts it brings and only where that's one or more.

| Way out | What it does |
|---|---|
| "Without {condition}", for up to three conditions of the filter, the one that brings most first | takes that one away |
| "{n} on other mixes", unless every mix is looked at; from one mix, with eight songs or fewer, those songs stand under it | goes to All Mixes with the same search and filter |
| "Start over", always | takes the search and the whole filter away, and stays on the mixes |

#### Scenario: one condition too many
- **GIVEN** Phoenix 2 has 118 charts at S22, 4 of them of a remix, and PlayerOne has passed all 4
- **WHEN** they ask for `level = S22 and songType = 'Remix' and passed = false`
- **THEN** the page reads "No chart on Phoenix 2 fits all of it"
- **AND** it offers to go without each of the three, "Remix" among them, with what each would bring

#### Scenario: a name the mix doesn't have
- **GIVEN** nothing on Phoenix 2 is called "adios", and 22 charts of three songs are on older mixes
- **WHEN** somebody types it
- **THEN** the page reads "Nothing is called “adios” on Phoenix 2", with "22 on other mixes" and "Start over"
- **AND** the three songs stand under it

### Requirement: CHLIST-011 A filter nobody can read finds nothing, and one about a player needs them
An address whose filter can't be read (see PQL-011) MUST list no chart, and never every chart. It MUST say "The filter
isn’t finished", with "Finish it in PQL", which opens the drawer where it's written (see CHLIST-015), and "Start
over". Where a part of the filter is finished that part MUST count (see PQL-016), and the same words MUST stand over
what it finds and open the drawer there. For somebody who isn't signed in, what a filter asks about the player MUST be
left out, the charts that fit the rest MUST be listed, and a line over them MUST say what is about the player (see
PQL-022) and lead to signing in and back (see SIGNIN-008). What was left out MUST stay in the address.

#### Scenario: a filter cut off on the way
- **GIVEN** a link lost its end in a chat and reads `/Charts?Filter=level =`
- **WHEN** somebody opens it
- **THEN** the page reads "The filter isn’t finished", and no chart is listed

#### Scenario: only its end is missing
- **GIVEN** Phoenix 2, the mix in view, has 118 charts at S22
- **WHEN** somebody opens `/Charts?Filter=level = S22 and pas`
- **THEN** the 118 are listed, under "The filter isn’t finished"

#### Scenario: a friend's list
- **GIVEN** PlayerOne sends a friend `/Charts?Filter=level = S22 and passed = false`, and Phoenix 2 has 118 charts at S22
- **WHEN** the friend opens it with Phoenix 2 in view, not signed in
- **THEN** all 118 are listed
- **AND** over them stands "`passed` is about you. Sign in to use it."

### Requirement: CHLIST-012 From a result: its details, a score, To Do
A press on a result MUST open the chart's details over the list (see DETAILS-001), with Previous and Next through the
page's charts (see DETAILS-023), and MUST leave the search as it is; opened in a new tab, a result MUST lead to the
chart's page (see CPAGE-001). For a chart on a mix with Phoenix scoring the dialog MUST be handed the chart's place on
the official play ranking, among all charts and among those of its own type and level, where it has one (see
POPULAR-017). On a card, Record MUST open the form of a chart's details in a dialog of its own (see RECORD-014), and
To Do MUST put the chart on that list or take it off (see CHARTS-021). The card MUST show at once what was saved, its
border too.

#### Scenario: opening a result
- **GIVEN** a visitor has typed "slam" on `/Charts`
- **WHEN** they press Slam S18
- **THEN** its details open over the list
- **AND** the address still carries `Text=slam`

#### Scenario: a first pass
- **GIVEN** PlayerTwo has no score on Good Night S20 on Phoenix 2, where it's on none of their lists
- **WHEN** they press Record on its card and save a pass of 965,000
- **THEN** the card reads 965,000 and has the border of a passed chart

### Requirement: CHLIST-013 The community's ratings change once a day, and its scores are counted as they're shown
The tiers and scoring levels the page reads for a mix, the community's votes among them, MUST be read once and kept
until the first 13:00 UTC after, so a change to any of them MUST show on `/Charts` from the next 13:00 UTC. How many
scores a chart has (see CSTATS-001) MUST be counted when the chart is shown, for the charts on the page alone, so that
nobody waits for a whole mix to be counted. Only a list sorted by Popularity, and an export that holds the counts (see
EXPORT-008), MUST go by every chart's count, which is read once and kept the same way. How many players have a letter
on it (see CHLIST-006) MUST be read once and kept too. The player's own best scores and lists MUST NOT wait for 13:00
UTC.

#### Scenario: a new scoring level before the refresh
- **GIVEN** the page last read Phoenix's scoring levels at 14:00 UTC on 2026-11-23, when Conflict S22's was 22.4
- **AND** it has been 22.5 since 09:00 UTC on 2026-11-24
- **WHEN** a visitor sorts `/Charts` by Scoring level at 10:00 UTC on 2026-11-24
- **THEN** Conflict S22's card still prints "Scoring level 22.4"

#### Scenario: the most popular first
- **GIVEN** Phoenix's counts were read at 14:00 UTC yesterday, when Conflict S22 had 40 scores, and it has 90 now
- **WHEN** a visitor sorts `/Charts` by Popularity at 10:00 UTC
- **THEN** it stands among the charts that had 40

### Requirement: CHLIST-014 On a wide page the Table has columns, and a head sorts
From 960 pixels wide the Table MUST have the columns below, in this order; narrower, each chart is a row without
heads. A column MUST NOT be there where nobody knows it of any chart of the mixes looked at. Where there's no room for
all, whole columns MUST go, in the order of the last column and never the one the list is sorted by. A press on a head
MUST sort as the menu does (see CHLIST-006), a second one MUST turn it round, and the head in use MUST say which way
it runs. A sort that was picked and has no column MUST bring one of its own, but Yours first, which has nothing to
print. What nobody knows of a chart MUST read "–", and a press anywhere on a row but on its line MUST open the chart's
details.

| Column | Holds | Sorts by | Goes |
|---|---|---|---|
| Level | the chart's difficulty | Level | never |
| Chart | the jacket, the song's name and who made it, with a bookmark on a To Do chart | Name | never |
| Step Artist | who made the steps | - | last |
| From | where it's from (see CHLIST-005) | Newest content | sixth |
| Through the mixes, over several mixes in place of From | the chart's line (see MIXKIT-001) | Mixes it stood on (see CHLIST-024) | sixth |
| Skills | PIU Center's own picks for it | - | fifth |
| Pass Difficulty | its tier, in the tier's color | Pass Difficulty | fourth |
| Scoring level | with one decimal | Scoring level | third |
| NPS | with one decimal | NPS | second |
| BPM | the song's | BPM | first |
| My score, signed in | the grade, the plate and the score | My grade | never |

#### Scenario: from a head
- **GIVEN** a visitor on a desktop views `/Charts` as the Table
- **WHEN** they press NPS
- **THEN** the rows run from the highest NPS down, and the head says so

#### Scenario: a mix nobody rated
- **GIVEN** no chart of The Prex 3, the mix in view, has a pass difficulty or a scoring level
- **WHEN** a visitor picks the Table
- **THEN** it has neither column

#### Scenario: a sort without a column
- **GIVEN** a visitor views the Table
- **WHEN** they pick Duration in the menu
- **THEN** a column Duration stands before My score, and the longest songs come first

### Requirement: CHLIST-015 One filter, said in two ways
Filters MUST open a drawer with two sides: "Options", to press, and "PQL", the field CHOOSE-012 describes, with its
list and its help. Both MUST be the same filter: what's pressed in one MUST stand in the other. What Options has no
button for, such as an `or`, it MUST say in words, with the way to it in PQL, and a press there MUST add to it. The
list and its number MUST follow each press, and what's being written as far as it's finished (see PQL-016). "Clear
all" MUST empty the filter and leave the search. ✕, "Show {n} charts", Escape, Back and a press beside the drawer MUST
all close it and take nothing away, and what was done in it MUST be one step in the history.

#### Scenario: from one side to the other
- **GIVEN** PlayerOne has stroked S20 to S22 on the map in Options and pressed "Not passed"
- **WHEN** they turn to PQL
- **THEN** the field reads `level between S20-S22 and passed = false`

#### Scenario: something only PQL can say
- **GIVEN** the filter is `(level = S22 or level = D24) and bpm >= 180`, where the first condition is an `or`
- **WHEN** PlayerOne presses "Remix" in Options
- **THEN** the filter is the same with `and songType = 'Remix'` behind it
- **AND** Options says the first condition in words

#### Scenario: Back
- **GIVEN** a player has pressed three choices in the drawer
- **WHEN** they press Back
- **THEN** the drawer is closed, and the list still holds what the three leave

### Requirement: CHLIST-016 What Options asks
Options MUST ask what the table says, in its order, each part only where it says. The parts up to Channel MUST stand
open, and those behind it folded, each saying in words what's picked in it. Any other span, with two ends of one's
own, is written in PQL.

| Part | Asks | There |
|---|---|---|
| Level | the levels, on the map of CHOOSE-001; before Exceed the names levels had. Beside a level that's picked, "Add the ones that were {level} once" asks for every level a chart ever had (see PQL-028), with how many that adds | always |
| Type | the chart types | where two of them would find something |
| Your scores | Passed, Not passed, Broken, Not played | signed in |
| Skills | the nine most charts have, or all of them | always |
| Song Artist, Step Artist | the five people with most of the charts that are left, and anybody by name (see PQL-026) | always |
| Song type | the cuts of a song | always |
| Channel | the mix's channels, in the game's order (see CHANNEL-003) | where the mix has channels |
| Your scores on other mixes | passed or not, on each mix they've passed something on, or on any | signed in |
| Grade, plate and lists | a lowest grade, a span of scores, the plate, To Do and Favorites, the top 50 on Phoenix 2, how long ago the best was set; before Phoenix the grade is a letter, with no score and no plate | signed in |
| How hard it is | to pass, to score, the scoring level, notes per second, notes; where nobody has rated the mix's charts it says so | always |
| Speed and length | BPM, whether it changes, the song's length | always |
| Through the mixes | what the mix did to the chart, which update brought it, or in its place "Up to" one, everything that came with it or before, for a machine that's behind; the mix it first came out on; which mixes it was on or wasn't | always, the updates on a mix with more than one |

#### Scenario: a machine one update behind
- **GIVEN** Phoenix 2's newest update is 1.03.0, and 4,847 of its 4,940 charts came with 1.02.0 or before
- **WHEN** a player whose machine has 1.02.0 picks it under "Up to"
- **THEN** the filter is `version <= '1.02.0'`, and the list holds those 4,847

#### Scenario: a mix without channels
- **GIVEN** no song of Exceed, the mix in view, has a channel
- **WHEN** a visitor opens the drawer
- **THEN** there is no Channel in it

### Requirement: CHLIST-017 Every choice says what it would leave
Beside each choice in Options MUST stand how many charts the list would hold with it, together with the search and all
else that's asked (see LIB-025). Choices of one kind MUST add up, and choices of two kinds MUST narrow each other. A
choice that's on among others of its kind MUST say how many of the list's charts are its own. One that would find
nothing MUST be faint, stay in its place and still take a press.

#### Scenario: songs at 22
- **GIVEN** Phoenix 2 has 266 charts at level 22, and 244 of them have an Arcade song, 9 a remix, 7 a short cut and 6 a full song
- **WHEN** a visitor has picked level 22 and opens the drawer
- **THEN** Song type reads Arcade 244, Remix 9, Short Cut 7 and Full Song 6

#### Scenario: a second one of a kind
- **GIVEN** the same visitor has pressed "Remix", and the list holds 9 charts
- **WHEN** they press "Short Cut" as well
- **THEN** the list holds 16 charts, and the two still say 9 and 7

### Requirement: CHLIST-018 What's on stands in words over the list
Over the list each condition of the filter MUST stand in words, by its short name (see PQL-023), with a ✕ that takes
out that one alone. A press on the words MUST open the drawer where the condition is said. What a quick filter says by
being lit MUST NOT be said again. Where there's no room for all of them the last place MUST say how many more there
are and open the drawer. "Clear" MUST take the whole filter away and leave the search, and the button Filters MUST say
how many conditions there are, those of the quick filters too, but not what was left out for want of a sign-in (see
CHLIST-011). Of a filter that isn't finished the list MUST NOT name the conditions: the line of CHLIST-011 stands
there.

#### Scenario: three conditions
- **GIVEN** PlayerOne's filter is `level = S22 and skill = 'Twists' and passed = false`
- **WHEN** they look over the list
- **THEN** "S22" and "With Twists" stand there, each with a ✕, and "Not passed" is lit among the quick filters
- **AND** Filters says 3

### Requirement: CHLIST-019 The mix in view, or all of them
Two buttons MUST say which mixes the list looks at: the mix in view, by its short name, and All Mixes. They MUST be in
reach on every screen, over the bottom nav on a phone (see NAV-016). With All Mixes the bar of mixes MUST stand there
(see MIXKIT-007) to pick one mix, a stretch or all of them, the list MUST follow what's picked, and over each mix the
bar MUST say how many charts a press on it would list, with the search and the filter as they are. Which mixes are
looked at MUST stand in the address as the table says, and never in the filter (see PQL-027), so that an address with
`Mixes` lists the same charts for everybody, whatever their mix in view. The mix in view alone MUST NOT wait for the
others.

| `Mixes` | Looks at |
|---|---|
| missing | the mix in view |
| `All` | every mix |
| `xx` | that mix alone, written as a chart's address writes it (see CPAGE-002) |
| `nx-new-xenesis..fiesta-2` | the stretch between the two, both included |
| `fiesta,prime` | those named |
| a name no mix has | counts as missing |

#### Scenario: a stretch
- **GIVEN** 2,337 charts were on one of the six mixes from NX to Fiesta 2
- **WHEN** a visitor pulls the bar from NX to Fiesta 2
- **THEN** the list holds those 2,337
- **AND** the address reads `Mixes=nx-new-xenesis..fiesta-2`

#### Scenario: a link between two players
- **GIVEN** PlayerOne, with Phoenix 2 in view, sends PlayerTwo `/Charts?Mixes=xx&Text=adios`
- **WHEN** PlayerTwo opens it with Rise in view
- **THEN** the 11 charts of Everglow's Adios on XX are listed, as they were for PlayerOne
- **AND** the mix pill still says Rise

### Requirement: CHLIST-020 Over several mixes a chart stands once, on its newest
Over several mixes each chart MUST be listed once, read on the newest of them that has it, the main line first (see
PQL-027), and everything its result says MUST be of that mix: its level, its update, its ratings, how many have played
it. The result MUST name that mix where it isn't the mix in view, and in place of where it's from and its skills MUST
draw its levels through the mixes (see MIXKIT-001), a press on which opens the song's page (see SONGPAGE-002). Who
made the song and who made the steps, and its BPM, MUST stay where they are. Its details MUST open on that mix (see
DETAILS-002), and Record MUST save there, with the form saying so. A level from before Exceed MUST be written as
MIXKIT-005 has it.

#### Scenario: a chart that's gone
- **GIVEN** PICK ME S17 was on Prime 2 and XX, and on nothing newer
- **WHEN** a visitor with Phoenix 2 in view looks at All Mixes
- **THEN** it's listed once, as an S17, with "XX" on its card

#### Scenario: a score on an old mix
- **GIVEN** PlayerOne finds PICK ME S17 on All Mixes
- **WHEN** they press Record on it, tap SS and save
- **THEN** the form has named XX, and the SS is their record there

### Requirement: CHLIST-021 Your score is the one on the mix the chart is read on
Over several mixes a result MUST show the player's best on the mix the chart is read on. Without one there it MUST say
"Not played", and beside it their best from the newest other mix they have one on, with that mix's name. A score from
one mix MUST NOT stand for another's.

#### Scenario: passed on XX
- **GIVEN** PlayerOne passed Good Night S20 with an SS on XX, and never played it on Phoenix or Phoenix 2
- **WHEN** they look at it on All Mixes
- **THEN** its card reads "Not played", and beside it "XX" with the SS
- **AND** its border is that of a chart passed on another mix (see GAMELIB-004)

### Requirement: CHLIST-022 The quick filters ask the same of several mixes
Over several mixes the quick filters MUST ask what the table says. When the mixes looked at change, by the bar or by
the two buttons, one that's on MUST go on asking the same of the new ones, and MUST go where they have no answer for
it (see CHLIST-004). Whoever reloads the page or comes back to it before the new list is there MUST get that same list.
The mix pill MUST leave the filter as it is (see CURMIX-003), and a filter that came with a link MUST stay as it was
sent.

| Quick filter | Over several mixes |
|---|---|
| "New in", "Uprated from", "Downrated from" | about the newest mix looked at, the main line first, and only the charts that are on it |
| "Not passed" | passed on none of the mixes looked at |
| "Passed" | passed on one of them at least |

#### Scenario: from one mix to all
- **GIVEN** PlayerThree has "Not passed" on with Phoenix 2 in view, and passed Good Night S20 on XX alone
- **WHEN** they press All Mixes
- **THEN** "Not passed" is still on, and its filter is `passedOn = none`
- **AND** Good Night S20 is no longer listed

### Requirement: CHLIST-023 "You" shows how far you got on every mix
On the bar a signed-in player MUST find "You" (see MIXKIT-007). While it's on, each mix MUST say how many of the
charts asked for they've passed there, and the list MUST open on "Yours first", unless another sort was picked: first
what they've played, the charts they played on more of the mixes looked at before the others, then everything else,
the hardest first. For somebody who isn't signed in `You` in an address MUST count as missing.

#### Scenario: which mixes have I played
- **GIVEN** PlayerThree has played on Phoenix and Phoenix 2, and has 1,274 passes on Phoenix
- **WHEN** they press "You" on All Mixes
- **THEN** Phoenix says 1,274 on the bar, and every mix before it says they haven't played there
- **AND** the first charts of the list are ones they've played on both

### Requirement: CHLIST-024 What stands first over several mixes, and what was before Exceed
All Mixes MUST open on "Mixes it stood on", and one mix or a stretch on Level. Over several mixes the list MUST offer
the two sorts of the table beside those of CHLIST-006, and My grade MUST put the bests of newer mixes before those of
older ones. Sorted by Level over several mixes, charts read on one from before Exceed MUST come last, under a heading
of their own, "Before Exceed", since their levels are on another scale; on one such mix alone they're sorted by their
number.

| Sort | First | Goes by | Printed |
|---|---|---|---|
| Mixes it stood on | most | how many mixes have had the chart | "12 mixes" |
| Level changes | most | how often its level changed on the main line; a chart never on the main line since Exceed comes last both ways | "3 changes" |

#### Scenario: the longest lived
- **GIVEN** Extravaganza S13 has been on 28 mixes, more than any other chart
- **WHEN** a visitor presses All Mixes
- **THEN** it stands first

#### Scenario: a stretch over two scales
- **GIVEN** a visitor looks at the mixes from The Premiere 3 to Zero, sorted by Level
- **WHEN** they turn to the last page
- **THEN** the charts that are only on The Premiere 3 or The Prex 3 stand there under "Before Exceed"

### Requirement: CHLIST-025 The lists stand side by side, and what's asked goes along
Every list of the table MUST lead to the others, each with how many entries it would show for what's asked now, where
there's room for the number. The search, the filter, the mixes looked at and "You" MUST go along. The sort and the
page MUST NOT, since each list has sorts of its own.

| List | Address | An entry counts |
|---|---|---|
| Charts | `/Charts` | when the chart fits |
| Songs | `/Songs` | when one of the song's charts does |
| Song Artists | `/Artists` | when one of the person's songs does |
| Step Artists | `/StepArtists` | when one of the charts they stepped does |
| Mixes | `/Mixes` | always: nothing is asked of this list, and what was asked before stays in its links to the others |

#### Scenario: from charts to songs
- **GIVEN** a visitor has typed "slam" on `/Charts` with Phoenix 2 in view, which leaves 37 charts of 6 songs
- **WHEN** they press Songs, which says 6
- **THEN** `/Songs` lists the 6, with "slam" still in the search line

#### Scenario: everything there ever was
- **GIVEN** 10,195 charts of 1,149 songs have been on a mix, by 427 people and stepped by 147
- **WHEN** a visitor opens `/Charts?Mixes=All`
- **THEN** Songs says 1,149, Song Artists 427 and Step Artists 147
