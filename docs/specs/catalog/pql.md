---
prefix: PQL
---
# PQL - the filter that says which charts you want

## Purpose

A filter is a line of text that says which charts somebody wants. `level between S20-S22 and passed = false` is every
single from S20 to S22 they haven't passed. PQL, the Pump Query Language, is the language it's written in. It can ask
about a chart, about its life through the mixes, about its song, about how hard it is, and about the player who asks,
on one mix or on several at once. People save filters and send them to each other, so a filter is the same text in all
nine languages of the site and finds the same charts wherever it's used. The pages themselves only ever call it a
filter. Nobody has to know the language to use it: whoever writes a filter is shown what can come next and how many
charts that leaves, and what's wrong comes with what would mend it. This spec says what can be written, what each sign
means, what a filter finds, and how somebody is helped to write one. The field it's written in has a spec of its own,
and each fact a filter asks about belongs to the spec named beside it.

## Requirements

### Requirement: PQL-001 A filter finds the charts that fit it
A filter MUST find exactly those charts that fit all it says, each as it is on the mix the filter is asked on (see
CATALOG-004), or on one of the mixes where there are several (see PQL-027), and never a ghost chart (see GHOST-002).
It is made of conditions - a field, a sign and what's wanted - joined with `and` and `or`. A filter with nothing in it
MUST find every chart there. The names of the fields and the other words of the language MUST be read in any letter
case and MUST NOT be translated.

| Somebody wants | The filter |
|---|---|
| singles 20 to 22 they haven't passed | `level between S20-S22 and passed = false` |
| doubles 18 to 21, but no remixes or full songs | `level between D18-D21 and songType notin ('Remix', 'Full Song')` |
| the pool of a tournament | `level in (S16-S18, D17-D19) and songType = 'Arcade' and channel <> 'R!SE Vol.1'` |
| D20s they never played, or scored below an AA | `level = D20 and (played = false or grade < 'AA')` |
| what the update 1.03.0 brought and they haven't tried | `version = '1.03.0' and played = false` |
| fast songs with "love" in their name | `song contains 'love' and bpm >= 180` |

#### Scenario: two singles left
- **GIVEN** PlayerOne has passed every Phoenix 2 single from S20 to S22 but Good Night S20 and 4NT S22
- **WHEN** `level between S20-S22 and passed = false` is asked for PlayerOne on Phoenix 2
- **THEN** it finds those two charts and nothing else

#### Scenario: an empty filter
- **GIVEN** Phoenix 2 holds 4,940 charts
- **WHEN** an empty filter is asked on Phoenix 2
- **THEN** it finds all 4,940

### Requirement: PQL-002 What can be asked about a chart and its song
A filter MUST be able to ask about the fields in the table, about a chart's life with those of PQL-028, and about the
player with those of PQL-009 and PQL-029. Each fact MUST be the one the rule named beside it gives, on the mix the
filter is asked on, and a chart the last column names MUST have none (see PQL-008).

| Field | What it asks | Written | No fact for |
|---|---|---|---|
| `level` | the level on its bubble; a co-op's is its number of players (see CATALOG-008), and before Exceed it is a name and a number (see PQL-004) | as PQL-004 says | - |
| `type` | its chart type (see CATALOG-006) | `'Single'`, `'Double'`, `'Co-op'`, `'Half-Double'`, `'Single Performance'`, `'Double Performance'` | - |
| `skill` | what the steps ask of you: PIU Center's own picks for the chart, three at most (`top3:`, see PIUC-010) | the badges' names (see SKILLS-022) | charts PIU Center has no analysis of, every co-op among them |
| `noteCount` | how many notes it has (see CATALOG-010) | a number | charts whose count hasn't been learned |
| `nps` | its notes per second (see PIUC-010) | a number | the same as `skill` |
| `version` | the update that brought it to this mix (see VERSION-002) | the names of the mix's versions, the oldest lowest (see VERSION-001) | charts whose update isn't known |
| `debut` | whether it first came out in this mix (see VERSION-002) | `true`, `false` | - |
| `debutMix` | the mix it first came out on (see CATALOG-005) | the mixes' short names (see MIXKIT-006), or their display names, the oldest lowest (see CATALOG-001) | - |
| `stepArtist` | who made the steps (see PQL-026) | a name | charts that credit nobody |
| `song` | the song's name | a name | - |
| `artist` | who made the song (see PQL-026) | a name | songs that credit nobody |
| `songType` | which cut of the song it is | `'Arcade'`, `'Short Cut'`, `'Full Song'`, `'Remix'` | - |
| `channel` | where the song sits on the machine (see CHANNEL-002) | the channels' names (see CHANNEL-001) | songs with no channel on the mix |
| `bpm` | every speed the song reaches (see PQL-007) | a number | songs with no BPM |
| `slowestBpm`, `fastestBpm` | the song's slowest part, and its fastest | a number | the same as `bpm` |
| `bpmChanges` | whether the song gets faster or slower on the way | `true`, `false` | the same as `bpm` |
| `duration` | how long the song runs | minutes and seconds, `2:10` | songs whose length isn't known |
| `passDifficulty` | how hard it is to pass for its level, the community's tier (see CTIER-001) | `'Overrated'`, the easiest, `'Very Easy'`, `'Easy'`, `'Medium'`, `'Hard'`, `'Very Hard'`, `'Underrated'`, the hardest | charts with no tier yet |
| `scoreDifficulty` | how hard it is to score for its level, the community's tier (see CTIER-001) | the same seven | charts with no tier yet, every co-op among them |
| `scoringLevel` | how hard it is to score, as a level with a decimal: its kept scoring level, never its listed one (see SCLVL-008), and on a mix with legacy scoring the rating the community's votes gave it (see TIERS-023) | a number | charts with none kept |

#### Scenario: a chart's facts and its song's
- **GIVEN** Odin D23 has 1,234 notes on Phoenix 2, and Odin runs for 2:07 at 200 BPM
- **WHEN** `noteCount > 1200 and duration >= 2:00 and bpm = 200` is asked on Phoenix 2
- **THEN** it finds Odin D23

#### Scenario: a chart rated on one mix alone
- **GIVEN** a chart is Hard to pass on Phoenix and has no tier on Phoenix 2 yet
- **WHEN** `passDifficulty = 'Hard'` is asked on Phoenix 2
- **THEN** it doesn't find that chart

#### Scenario: what the community voted on XX
- **GIVEN** the votes on XX rated Slam D21 at 21.7, and Slam has no other D21 there
- **WHEN** `song = 'Slam' and level = D21 and scoringLevel > 21.5` is asked on XX
- **THEN** it finds Slam D21

#### Scenario: where a chart comes from
- **GIVEN** Good Night S20 came out on Prime 2, and 4NT S20 on Phoenix
- **WHEN** `level = S20 and debutMix <= 'Prime 2'` is asked on Phoenix 2
- **THEN** it finds Good Night S20, and not 4NT S20

### Requirement: PQL-003 What each sign means, and which fields take it
Each sign MUST keep the charts the table says, and only on the fields it names. `version`, `debutMix`, `onMix`,
`passedOn`, `passDifficulty`, `scoreDifficulty`, `grade` and `plate` hold names that have an order, so they MUST take
the signs of a number as well. `skill`, `artist`, `stepArtist`, `onMix`, `change`, `passedOn` and `savedIn` can hold
several names on one chart, and `everLevel` several levels. One that fits MUST be enough, and `<>` and `notin` MUST
keep only a chart none of whose names is meant.

| Sign | Keeps a chart whose fact | On |
|---|---|---|
| `=`, `<>` | is this; is anything but this | every field |
| `in (…)`, `notin (…)` | is one of these; is none of these | every field but the ones that are `true` or `false` |
| `>`, `>=`, `<`, `<=` | is above this; this or above; below this; this or below | levels, numbers, lengths, and names that have an order |
| `between …-…` | is one of the two ends, or lies between them | the same |
| `contains '…'`, `notcontains '…'` | has these letters somewhere in it; hasn't | names |
| `like '…'`, `notlike '…'` | fits a pattern, in which `%` is any letters or none and `_` is one; doesn't fit it | names; `like '%'` and `notlike '%'` on every field (see PQL-008) |

#### Scenario: signs on a chart with three skills
- **GIVEN** PIU Center's picks for Tales of Pumpnia S20 are Doublesteps, Brackets and Twists
- **WHEN** each filter of the table is asked on Phoenix 2
- **THEN** it finds that chart where the table says so

| Filter | Finds it |
|---|---|
| `skill = 'Twists' and skill = 'Brackets'` | yes, both are picks |
| `skill in ('Twists', 'Drills')` | yes, one is enough |
| `skill <> 'Twists'` | no |
| `skill contains 'bracket'` | yes |

#### Scenario: names that have an order
- **GIVEN** PlayerTwo's best on 4NT S22 is an AA+ on Phoenix 2
- **WHEN** `grade between 'AA'-'S'` is asked for PlayerTwo on Phoenix 2
- **THEN** it finds 4NT S22

### Requirement: PQL-004 How a level is written, and what it finds
A level MUST be written as the table says, from 1 to 29, a co-op from 2 to 5, and MUST find the charts beside it. `>`,
`>=`, `<`, `<=` and `between` MUST stay on the side the level names: `level >= S20` is singles alone. A whole side is
no level, so it MUST go with `=`, `<>`, `in` and `notin` only. `type` names one chart type, never a side. Before
Exceed a level was a name and a number, on a scale of its own (see CATALOG-006). On a mix from then a level MUST be
found by its number as everywhere, whatever its name and whether that is on file or not, and by its name as well, each
name being a side of its own.

| Written | Finds |
|---|---|
| `S20` | the Singles folder at 20 (see CATALOG-008): singles, and Single Performances where a mix has them |
| `D20` | the Doubles folder at 20: doubles, Half-Doubles and Double Performances |
| `20` | both of them, and no co-op |
| `CoOp3` | the co-ops for three players, also one that carries a level beside its players |
| `SP20`, `HD20`, `DP20` | the Single Performances, Half-Doubles or Double Performances at 20, and nothing else |
| `S`, `D`, `CoOp` | a whole side, whatever the level |
| `Crazy9`, `Hard8` | the charts with that name and number on a mix from before Exceed, with any of these names some mix has, written as one word: Normal, Hard, Crazy and Freestyle today, and the others are refused as no such value; `Crazy` alone is every chart with that name |

#### Scenario: doubles without the half-doubles
- **GIVEN** a mix holds doubles, Half-Doubles and Double Performances at 20
- **WHEN** `level = D20 and type <> 'Half-Double'` is asked on it
- **THEN** it finds the doubles and the Double Performances at 20, and no Half-Double

#### Scenario: a number alone
- **GIVEN** Phoenix 2 holds singles from 1 up, doubles from 4 up, and co-ops for two to five players
- **WHEN** `level <= 5` is asked on Phoenix 2
- **THEN** it finds the singles from 1 to 5 and the doubles at 4 and 5, and no co-op

#### Scenario: a level from before Exceed
- **GIVEN** the hardest single of Bee was a Crazy 9 on The Prex 3
- **WHEN** each filter of the table is asked on The Prex 3
- **THEN** it finds that chart where the table says so

| Filter | Finds it |
|---|---|
| `level = Crazy9` | yes |
| `level between Crazy7-Crazy9` | yes |
| `level = Crazy` | yes |
| `level >= Hard8` | no: Hard is another side |
| `level = S9` | yes |
| `level = 9` | yes |

### Requirement: PQL-005 Spans and lists
A span MUST hold both its ends and everything between them, and MUST mean the same with its ends turned round. Both
ends of a span of levels MUST be on one side. A list MUST hold any number of values and spans, side by side and in any
order, and `none` where charts can lack the fact (see PQL-008).

| Written | Finds |
|---|---|
| `level between S20-S22` | S20, S21 and S22 |
| `level between 20-22` | the same levels, singles and doubles |
| `level in (S20-S22, D21)` | S20, S21, S22 and D21 |
| `level notin (S20-S22, D21)` | every other chart, co-ops among them |
| `version between '1.01.0'-'1.02.0'` | what these two updates brought, and any between them |
| `duration in (1:30, 2:00-2:10)` | songs of 1:30, and of 2:00 to 2:10 |
| `scoringLevel in (21.5-24, none)` | 21.5 to 24, and the charts without a scoring level |

#### Scenario: both sides in one condition
- **GIVEN** a tournament's pool is S16 to S18 and D17 to D19
- **WHEN** `level in (S16-S18, D17-D19)` is asked on Phoenix 2
- **THEN** it finds the charts of these six levels, and no S19 and no D16

### Requirement: PQL-006 Names, and pieces of names
A name MUST stand between quotes, `'Good Night'`, and an apostrophe in it is written twice. `=`, `<>`, `in` and
`notin` MUST ask for the whole name, the other signs for a piece of it. Letter case, accents, full-width letters, the
shape of a quote or a dash, and several spaces in a row MUST NOT make a difference. Everything else MUST.

| Filter | Finds |
|---|---|
| `song = 'allegro piu mosso'` | Allegro Più Mosso |
| `song = 'King''s Tomb'` | King’s Tomb |
| `song = 'goodnight'` | nothing: there's a space in Good Night |
| `song = 'Good Night'` | Good Night, and not Good Night - FULL SONG - |
| `song contains 'good night'` | both |
| `song contains ' the '` | names with "the" between two other words |
| `song like 'love%'` | names that start with "love" |
| `artist = 'BanYa'` | the songs BanYa made, alone or with others (see PQL-026) |
| `artist contains 'BanYa'` | these, and the ones of BanYa Production |

#### Scenario: a name typed on a phone
- **GIVEN** a song is called Miss S' story, and a phone writes curly quotes
- **WHEN** `song = ‘Miss S’ story’` is asked on Phoenix 2
- **THEN** it finds the charts of Miss S' story

### Requirement: PQL-007 Numbers, lengths and the speed of a song
A number MUST be compared with the number the pages print, and MUST NOT have more decimals than the table says. A
length MUST be written in minutes and seconds. `bpm` MUST ask about every speed of a song from its slowest part to its
fastest, so that one of them that fits is enough.

| Field | Decimals |
|---|---|
| `noteCount`, `score`, `recordedDays` | none |
| `nps`, `scoringLevel` | one |
| `bpm`, `slowestBpm`, `fastestBpm` | up to two |

#### Scenario: a song that changes its speed
- **GIVEN** ::POINT_NEMO:: runs from 100 to 440 BPM
- **WHEN** each filter of the table is asked on Phoenix 2
- **THEN** it finds the charts of ::POINT_NEMO:: where the table says so

| Filter | Finds them |
|---|---|
| `bpm = 200` | yes |
| `bpm <= 150` | yes |
| `bpm between 450-500` | no |
| `fastestBpm <= 150` | no |
| `slowestBpm >= 180` | no |
| `bpmChanges = true` | yes |

#### Scenario: the number on the page
- **GIVEN** a chart's scoring level is kept as 21.43, and its card prints 21.4
- **WHEN** `scoringLevel = 21.4` is asked
- **THEN** it finds that chart

### Requirement: PQL-008 A fact nobody knows is never a value
A chart without the fact a condition asks about MUST be found by `<>`, `notin`, `notcontains`, `notlike` and `none`,
and by nothing else. A missing fact MUST NOT count as 0, as the lowest or as a name, whatever the site keeps in its
place. `none` goes with `=`, `<>`, `in` and `notin`, and `notlike '%'` MUST ask the same on every field, `like '%'`
the opposite. `level`, `everLevel`, `debutMix`, `onMix` and the fields that are `true` or `false` don't take `none`.

#### Scenario: a chart with no pass difficulty yet
- **GIVEN** 1948 D29 has no pass difficulty on Phoenix 2
- **WHEN** each filter of the table is asked on Phoenix 2
- **THEN** it finds 1948 D29 where the table says so

| Filter | Finds it |
|---|---|
| `passDifficulty = none` | yes |
| `passDifficulty >= 'Hard'` | no |
| `passDifficulty < 'Hard'` | no |
| `passDifficulty <> 'Hard'` | yes |
| `passDifficulty notin ('Hard', none)` | no |
| `passDifficulty like '%'` | no |

#### Scenario: a song whose length nobody entered
- **GIVEN** a Rise song has no length on file
- **WHEN** `duration < 1:30` is asked on Rise
- **THEN** it doesn't find that song's charts

### Requirement: PQL-009 What can be asked about the player
A filter MUST be able to ask about the player who asks with the fields in the table, whoever wrote it, and always
about their best on the chart on the mix the filter is asked on (see BEST-002). With nobody signed in, a condition on
one of these fields MUST be left out (see PQL-011).

| Field | What it asks | Written | No fact for |
|---|---|---|---|
| `passed` | whether their best is a pass | `true`, `false` | - |
| `played` | whether they have a best on it, a pass or broken | `true`, `false` | - |
| `grade` | the letter of a pass (see PSCALC-003) | `'F'`, the lowest, to `'SSS+'` | charts they haven't passed, and a pass with no score or letter on file |
| `score` | the score of a pass, on a mix with Phoenix scoring | a number up to 1,000,000 | the same, and every chart on an older mix |
| `plate` | the plate of a pass, or the mark Rise gives for it (see PSCALC-004, PSCALC-005) | `'RG'`, the lowest, `'FG'`, `'TG'`, `'MG'`, `'SG'`, `'EG'`, `'UG'`, `'PG'` | charts they haven't passed, and mixes that give none |
| `savedIn` | which of their lists it's on (see CHARTS-021) | `'To Do'`, `'Favorites'` | charts on neither |
| `countsIn` | whether it's one of the fifty their PUMBILITY is made of, the combined pool (see RATING-003) | `'PUMBILITY'` | every other chart |
| `recordedDays` | how many days ago they set their best, in whole UTC days, 0 being today | a number | charts they haven't played |

#### Scenario: a broken best
- **GIVEN** PlayerThree's best on Odin S20 is broken, a 912,000 they set last week
- **WHEN** each filter of the table is asked for PlayerThree on Phoenix 2
- **THEN** it finds Odin S20 where the table says so

| Filter | Finds it |
|---|---|
| `played = true and passed = false` | yes |
| `grade >= 'A'` | no |
| `grade = none` | yes |
| `recordedDays <= 30` | yes |

#### Scenario: a filter somebody else wrote
- **GIVEN** PlayerOne sends PlayerTwo `level = S22 and passed = false`
- **WHEN** PlayerTwo asks it
- **THEN** it finds the S22s PlayerTwo hasn't passed

### Requirement: PQL-010 `and`, `or`, `not` and brackets
Conditions MUST be read from left to right, `and` and `or` alike, neither before the other. What stands in brackets
MUST be read first. `not` MUST turn round everything behind it, up to the end of its brackets or of the filter.

#### Scenario: remixes and full songs from 22 up
- **GIVEN** Phoenix 2 holds 4,940 charts, 132 of them of remixes
- **AND** at 22 or above it holds 47 charts of remixes, 20 of full songs and 722 of other songs
- **WHEN** each filter of the table is asked on Phoenix 2
- **THEN** it finds what the table says

| Filter | Finds |
|---|---|
| `songType = 'Remix' or songType = 'Full Song' and level >= 22` | 67: the remixes and the full songs from 22 up |
| `songType = 'Remix' or (songType = 'Full Song' and level >= 22)` | 152: every remix, and the full songs from 22 up |
| `not songType in ('Remix', 'Full Song') and level >= 22` | 4,873: every chart but those 67 |
| `songType notin ('Remix', 'Full Song') and level >= 22` | 722: the other charts from 22 up |

### Requirement: PQL-011 A text that can't be read is refused, and never guessed
A text that means nothing, or could mean two things, MUST be refused. The answer MUST say what's wrong first and where
it stands in the text. It MUST NOT look like a filter that finds every chart, nor like one that finds none. A
condition about the player with nobody signed in is no such text. It MUST be left out as if it weren't there, and the
answer MUST hold the charts that fit the rest and say which part was left out, so that `passed = false` alone finds
every chart. A page that needs the player for it refuses it instead, as the Chart Randomizer does (see RAND-001).

| Written | Refused, because |
|---|---|
| `level =`, `level between S20-`, `songType in ()` | something is still to come |
| `mkae = 5` | there's no such field |
| `Remix`, `180` | a value stands there without its field |
| `songType = 'Remixx'`, `level = S30` | the field has no such value |
| `20`, `level 20` | it could be singles, doubles or both; exactly 20, or from 20 up |
| `bpm = 180,200` | it could be one number or two |
| `level = S20 passed = true` | it doesn't say whether both have to fit |
| `songType >= 'Remix'`, `level >= S`, `level between S20-D22`, `passed = none` | the sign or the value doesn't go with the field |
| more than 1,000 letters, more than 100 conditions, or more than 10 brackets inside each other | it's too long |

#### Scenario: a slip in a long filter
- **GIVEN** somebody asks `level between S20-S22 and songType = 'Remixx'`
- **WHEN** the filter is read
- **THEN** the answer says that `songType` has no such value, and points at `'Remixx'`
- **AND** it holds no charts and no number of charts

#### Scenario: a link opened signed out
- **GIVEN** PlayerOne sends somebody a link to `level = S22 and passed = false`
- **WHEN** they open it without signing in
- **THEN** it finds every S22
- **AND** the answer says that `passed = false` was left out

### Requirement: PQL-012 What's written another way is read, and kept in one
A text that can only mean one thing MUST be read as that, however it's written. What's kept of a filter MUST find the
same charts, MUST read the same from then on, and MUST have brackets wherever `and` stands beside `or` and behind a
`not` that covers several conditions. Only what has to change MUST change; the rest stays as it was typed.

| Written | Kept |
|---|---|
| `S20`; `s20-22`; `d21+`; `20 <= level <= 22` | `level = S20`; `level between S20-S22`; `level >= D21`; `level between 20-22` |
| `s20 d21`; `level = S20, D21` | `level in (S20, D21)` |
| `level = single 20`; `level = C3`; `level = CoOp ×3` | `level = S20`; `level = CoOp3` |
| `level != S20`; `level is not S20`; `songType not in ('Remix')` | `level <> S20`; `songType notin ('Remix')` |
| `bpm at least 180`; `bpm over 180`; `bpm up to 150`; `bpm ≥ 180` | `bpm >= 180`; `bpm > 180`; `bpm <= 150`; `bpm >= 180` |
| `songType = full song`; `songType = "Full Song"`; `songType = FullSong` | `songType = 'Full Song'` |
| `song = Miss S' story`; `song love` | `song = 'Miss S'' story'`; `song contains 'love'` |
| `song type = 'Remix'`; `Added in = 1.02` | `songType = 'Remix'`; `version = '1.02.0'` |
| `songType = 'Remix' or 'Full Song'` | `songType in ('Remix', 'Full Song')` |
| `not passed`; `debut = yes` | `passed = false`; `debut = true` |
| `score >= 990k`; `duration > 2 minutes` | `score >= 990000`; `duration > 2:00` |
| `level = S20 and`; `(level = S20`; `songType = 'Remix` | `level = S20`; `(level = S20)`; `songType = 'Remix'` |
| `level = S20 or level = D20 and passed = false` | `(level = S20 or level = D20) and passed = false` |
| `crazy 9` | `level = Crazy9`, on a mix from before Exceed alone; anywhere else the field has to be written |

#### Scenario: another spelling of a value
- **GIVEN** a tool writes channels as `RiseVol1` and the machine as R!SE Vol.1
- **WHEN** `channel = 'RiseVol1'` is asked on Phoenix 2
- **THEN** it finds the charts of R!SE Vol.1
- **AND** the filter is kept as it was typed

### Requirement: PQL-013 The same filter on another mix
Every field MUST be read on every mix, and a mix that knows a fact of none of its charts has it missing on all of them
(see PQL-008). A value that only another mix has, a version among them, MUST be read and find nothing, and one that no
mix has MUST be refused. Grades MUST keep one order on all mixes, with or without the plus grades, and a mark of Rise
MUST be read as the plate it's kept as.

#### Scenario: a filter that moves
- **GIVEN** Phoenix 2 has no Half-Doubles but ghosts, Rise has no other doubles, and its grades have no plus
- **WHEN** each filter of the table is asked on the mix beside it
- **THEN** it finds what the table says

| Filter | Mix | Finds |
|---|---|---|
| `type = 'Half-Double'` | Phoenix 2 | nothing |
| `channel = 'J-Music'` | Phoenix 2 | nothing |
| `level = D12` | Rise | its Half-Doubles at 12 |
| `grade >= 'A+'` | Rise | AA and better |
| `plate = 'FC'` | Rise | full combos, kept as Ultimate Games |
| `passDifficulty = 'Hard'` | XX | nothing |
| `scoringLevel >= 21` | XX | the charts its community rated 21.0 or higher |
| `version = '2.08.0'` | Phoenix 2 | nothing: XX and Phoenix had an update of that name, Phoenix 2 had none |
| `version = '9.99.0'` | Phoenix 2 | refused: no mix had such an update |
| `grade >= 'AA'` | XX and Phoenix 2 | an S or better on a chart read on XX, which gives no AA, and an AA or better on one read on Phoenix 2 (see PQL-027) |

### Requirement: PQL-014 The levels a filter names
Beside its charts a filter MUST tell which levels it names, so that a page can show them and a draw can take one chart
from each. They MUST be the levels of the mix that fit its conditions on `level`, and on `type` where that keeps or
leaves whole levels, whatever its other conditions leave of them. A filter that doesn't ask about levels, or only
inside an `or` with something else, MUST name none.

| Filter | Names |
|---|---|
| `level between S20-S22 and passed = false` | S20, S21 and S22, also for somebody who has passed every S20 |
| `level = 20 and songType = 'Remix'` | S20 and D20 |
| `type = 'Double' and level >= 28` | D28 and D29 |
| `level = S20 or level = D21` | S20 and D21 |
| `level = S20 or passed = false` | none |
| `songType = 'Remix'` | none |
| `level = Crazy9` | none: the names from before Exceed are on no map |

#### Scenario: a level that's all passed
- **GIVEN** PlayerOne has passed every S20 of Phoenix 2 and no S21
- **WHEN** `level between S20-S21 and passed = false` is asked for PlayerOne
- **THEN** it finds S21s alone
- **AND** it names S20 and S21

### Requirement: PQL-015 How soon a filter knows what changed
A filter MUST go by the facts the chart list goes by, and a change MUST reach it as the table says.

| What changed | A filter knows it |
|---|---|
| a chart, its level, its song, its update or its channel | at once when the maintainer adds charts or uses Clear Cache (see CATALOG-013), otherwise within a day (see CATALOG-012) |
| a note count that was learned | with the next filter |
| a pass difficulty, a score difficulty, a scoring level, PIU Center's analysis | from the next 13:00 UTC on (see CHLIST-013) |
| the player's bests, their To Do list, their Favorites, their PUMBILITY | with the next filter |
| `recordedDays` | at midnight UTC |

#### Scenario: a pass a minute ago
- **GIVEN** PlayerFour asked `level = S20 and passed = false` and got Good Night S20 among others
- **AND** they have since recorded a pass on it
- **WHEN** they ask the same filter again
- **THEN** it no longer finds Good Night S20

### Requirement: PQL-016 What isn't finished doesn't count yet
While somebody writes a filter, the number of charts, the number at each level and the filter in words MUST belong to
what's finished of it. A condition that's unfinished or can't be read MUST count as if it weren't there, and the
answer MUST say what it left out. A quote or a bracket that's still open at the end MUST count as closed, and the
answer MUST say when a number or a name at the caret may still go on, so that a page can wait with what it does. The
answer MUST count the charts at every level twice: as the whole filter leaves them, and as its conditions that aren't
about levels do, so that a map can show what another level would bring. The answer MUST also say what each piece of
the text is: a field, a sign, a value, a level and its side, a joiner, a bracket, or a word nobody knows.

| Written so far | Counts as |
|---|---|
| `level = S20 and pas` | `level = S20` |
| `level between S20-` | an empty filter |
| `songType in ('Remix'` | `songType in ('Remix')` |
| `level = S20 and mkae = 5 and bpm > 180` | `level = S20 and bpm > 180` |
| `bpm > 20`, the caret behind it | itself, and it may still go on: 200 |
| `song contains 'lo`, the caret behind it | `song contains 'lo'`, and it may still go on |

#### Scenario: on the way to a second condition
- **GIVEN** Phoenix 2 holds 144 charts at S20
- **WHEN** somebody has written `level = S20 and pas`
- **THEN** the answer counts 144 charts, all of them at S20
- **AND** it still counts the charts at every other level, for the map
- **AND** it says that `pas` is left out

### Requirement: PQL-017 What can come next, at every place
At every place in a text the answer MUST list what can stand there, as the table says. Taking a row MUST write it in
place of the word the caret is in, and MUST leave everything behind the caret as it was. The list MUST leave out a
field that no chart of the mix has a fact for, what the mix never gives a player - a plate, a score or PUMBILITY on a
mix with legacy scoring - everything about the player for somebody who isn't signed in, and a ready filter that finds
nothing. Behind a sign its field doesn't take, such as `song > `, it MUST NOT offer a value.

| The caret is | What's listed, in this order |
|---|---|
| in an empty filter | the ten fields, the ready filters, up to three filters used last, all the fields, how to filter |
| behind `and`, `or`, `not` or `(` | the ten fields, all the fields, `(` and `not` |
| in letters where a field goes | what PQL-018 says |
| behind a field | every sign it takes, each always in its place; for a field that's `true` or `false` also `= true` and `= false`, first of all on a phone |
| in letters behind a field | the signs that start so or that the word means, and the value with its sign: `= 180`, `>= 180`, `<= 180`; `contains 'love'` |
| behind a sign, on levels | every level the mix has, singles, doubles and co-ops apart, each side's own letter first; then the numbers for either side; and on a mix from before Exceed the names its levels have |
| behind a sign, on names from a set | each of them, and `none` last where charts lack the fact; the best, hardest or newest first where they have an order; a badge with what it asks of you: "You turn sideways" for Twists |
| behind a sign, on a song or an artist | with nothing written the ten most common artists, and no song; then the piece itself, and up to six names that hold it |
| behind a sign, on a number or a length | the one that's written, five round ones, and the lowest and the highest there is on the mix |
| in a list that holds something | the same, with what's in the list ticked, and `and` and `or`, which close it |
| behind a finished condition | `and`, `or`, one more value, and `)` while a bracket is open; at a desk only once somebody asks for the list |
| in letters behind a finished condition | `and` or `or` where they start so, then what PQL-018 says with `and` in front |
| behind `no`, `not` or `without` and a word | the condition that leaves it out: `songType <> 'Remix'`, `passed = false` |

| | For a player | Signed out |
|---|---|---|
| The ten fields | `level`, `passed`, `songType`, `grade`, `skill`, `bpm`, `version`, `onMix`, `passedOn`, `savedIn` | `level`, `songType`, `skill`, `song`, `artist`, `onMix`, `debutMix`, `passDifficulty`, `version`, `bpm` |
| The ready filters | `level between S20-S23 and passed = false`; `passedOn = 'XX' and passed = false`; `change = 'Uprated'`; `savedIn = 'To Do' and passed = false` | `level between 15-17 and songType = 'Arcade'`; `change = 'Uprated'`; `debutMix < 'Exceed'` |

#### Scenario: behind a sign
- **GIVEN** Phoenix 2 holds 4,521 charts of Arcade songs, 227 of short cuts, 132 of remixes and 60 of full songs
- **WHEN** somebody has written `songType = `
- **THEN** the list offers `'Arcade'` with 4,521, `'Short Cut'` with 227, `'Remix'` with 132 and `'Full Song'` with 60

#### Scenario: a mix without plates
- **GIVEN** PlayerFive's mix in view is XX, which gives no plates
- **WHEN** they open the list of all the fields
- **THEN** `grade` is in it, and `plate` isn't

### Requirement: PQL-018 What a word brings up
Letters where a field goes MUST bring up at most twelve rows, in the table's order, each a field or a whole condition.
A field that was found by another word than its name MUST show that word. Where nothing fits, the answer MUST say that
there's no such thing here.

| First to last | For example |
|---|---|
| a level the way players write it | `s20-22`: `level between S20-S22` |
| everything a number alone can be the number of | `20`: `level = 20`, `level = S20`, `level = D20`, `scoringLevel >= 20` |
| a condition the word stands for | `failed`: `played = true and passed = false`; `to do`: `savedIn = 'To Do'` |
| a value or a song of that very name | `remix`: `songType = 'Remix'`; `good night`: `song = 'Good Night'` |
| fields whose name starts so, the ten fields first | `so`: `songType`, `song` |
| fields with such a word in their name, in the reader's word for them, or among the other words for them | `length`: `duration`; `speed`: `bpm` |
| values, songs and artists that hold the letters | `love`: `song contains 'love'` |
| a field a letter or two off, where nothing else fits | `chanel`: `channel` |

#### Scenario: half a word
- **GIVEN** songs of Phoenix 2 have "twist" in their name
- **WHEN** somebody has written `twist`
- **THEN** the list offers `skill = 'Twists'`, `skill = 'Bracket Twists'` and `song contains 'twist'`, in this order

### Requirement: PQL-019 The number beside a row, its place, and the row Enter takes
A row that finishes a condition MUST carry the number of charts the whole filter finds once the row is taken. A row
that only goes on - a field, a sign, the first end of a span - MUST carry none. A row that would leave no chart MUST
stay in the list and be marked. Names without an order MUST stand with the most common first, counted among the charts
the rest of the filter leaves, and those that lead to nothing last. While a list is open its rows MUST keep their
places. With letters written, Enter MUST take the first row in which they start a word, and none once what's written
is whole; with none written, the first field, sign or name at a desk, and none on a phone.

#### Scenario: one more in a list
- **GIVEN** Phoenix 2 holds 132 charts of remixes and 60 of full songs
- **WHEN** somebody has written `songType in ('Remix', `
- **THEN** `'Remix'` is ticked, and `'Full Song'` carries 192

#### Scenario: beside another condition
- **GIVEN** Phoenix 2 holds 144 charts at S20, 23 of them with Bracket Twists and 20 with Brackets
- **WHEN** somebody has written `level = S20 and skill = bra`
- **THEN** `'Bracket Twists'` carries 23 and stands before `'Brackets'` with 20
- **AND** Enter takes `'Bracket Twists'`

#### Scenario: a level that's written already
- **GIVEN** the list of levels is open
- **WHEN** somebody has written `level = S20`
- **THEN** Enter takes no row, and asks for the charts

### Requirement: PQL-020 A press on a word that's there already
A press on a word of a filter MUST list what could stand there instead, with what stands there now marked, beside the
pieces of its condition and the filter without it. A row that would leave a text nobody can read MUST NOT be offered.

| Pressed | What's listed |
|---|---|
| a field | the fields that take the same sign and the same value |
| a sign | every sign of its field; the value stays where it can, so `= S20` turns into `between S20-S20` and asks for the other end |
| a value, or one end of a span | what could stand there |
| a list | its values, the ones in it ticked, to press as many as one likes |
| `and` or `or` | both |
| a bracket | the filter without that pair |
| `not` | the condition turned round, `passed = false` for `not passed = true`, and the condition without `not` |

#### Scenario: a condition that leaves nothing
- **GIVEN** PlayerOne has passed every S20 of Phoenix 2, and has 1,734 other charts still to pass
- **WHEN** they press `level` in `level = S20 and passed = false`
- **THEN** the answer offers the pieces `level`, `=` and `S20`
- **AND** it offers the filter without them, `passed = false`, with 1,734

### Requirement: PQL-021 What's wrong, and what would mend it
Of a text that can't be read (see PQL-011) the answer MUST say what's wrong first, in one line in the reader's
language, and how many more things are. It MUST offer up to three mends, each as what would stand there and with the
number of charts the filter then finds. What nothing can mend MUST be offered to be taken out. Where none of the
site's lines fits, the line MUST be "Did you mean this?" over the mends. A condition the caret is still in MUST NOT be
called wrong until somebody asks for the charts.

| Written | The line | The mends |
|---|---|---|
| `songType = 'Remixx'` | `songType` has no `'Remixx'`. | `'Remix'` |
| `channel = 'Twists'` | `'Twists'` belongs to `skill`. | `skill = 'Twists'` |
| `chanel = 'K-Pop'` | There’s no `chanel` here. | `channel` |
| `xyzzy` | There’s no `xyzzy` here. | take it out |
| `20` | Singles, Doubles or both? | `level = 20`, `level = S20`, `level = D20` |
| `180` | `180` of what? | `bpm >= 180`, `bpm <= 180`, `noteCount >= 180` |
| `level 20` | What goes between `level` and `20`? | `level = 20`, `level >= 20`, `level <= 20` |
| `level = S20 passed = true` | Should both fit, or is one enough? | `and passed = true`, `or passed = true` |
| `songType >= 'Remix'` | `>=` needs an order, and `songType` has none. | `songType = 'Remix'`, `songType <> 'Remix'` |
| `level between S20-D22` | `S20` and `D22` are on two sides. | `level in (S20-S22, D20-D22)`, `level between S20-S22`, `level between D20-D22` |
| `level = S30` | Levels go from 1 to 29. | `S26` on Phoenix 2, its last one |
| `bpm = 180,200` | Did you mean this? | `bpm in (180, 200)` |
| `passed = false`, signed out, on a page that refuses it (see PQL-011) | `passed` is about you. Sign in to use it. | take it out |

#### Scenario: two mistakes
- **GIVEN** somebody has left the field with `level = S20 and mkae = 5 and foo = 3` in it
- **WHEN** the filter is read
- **THEN** the answer says "There’s no `mkae` here." and that there's 1 more
- **AND** it offers to take `mkae = 5` out

### Requirement: PQL-022 What works, but may surprise
A filter that can be read but may not mean what somebody thinks MUST come with one line that says so: the first of the
table that applies, with the other filter and its number of charts where there is one. Where nothing fits, the filter
MUST be tried without each of its first eight conditions.

| When | The line, for example | The other filter |
|---|---|---|
| nobody is signed in, and a condition about the player was left out (see PQL-011) | `passed` is about you. Sign in to use it. | - |
| `and` stands beside `or`, and another way to read them finds other charts | Left to right it’s 67. The other way it’s 152. | that way, in brackets |
| `not` covers several conditions | `not` covers all that follows. For the first alone it’s 722. | the first turned round |
| two answers are asked of a field that has one: `level = S20 and level = S21` | No chart has two answers for `level`. Did you mean either? | `level between S20-S21` |
| every chart fits | Every chart fits this. | - |
| only another mix has a value it names | Phoenix 2 has no `'J-Music'`. Another mix has. | - |
| no mix looked at had an update it names, and another did: `version = '2.08.0'` on Phoenix 2 | There was no `'2.08.0'` on Phoenix 2. Phoenix had it. | - |
| it names a mix whose songs nobody has: `onMix = 'Pro'` | Nobody has the charts of `'Pro'` yet. | - |
| none does, and it asks for a `score` on a mix with legacy scoring | On XX there are letters, and no scores. | `grade >= 'S'` |
| none does, and nobody knows that fact of any chart there: `passDifficulty` on XX | Nobody knows `passDifficulty` on XX. | - |
| none does, and several mixes are asked, all of them from before Exceed: `level = S9` | Before Exceed a level had a name, on a scale of its own. | `level = Normal`, `level = Hard`, `level = Crazy` |
| none does | Nothing fits all of it. Without `level = S20` it’s 1,734. With one condition alone: No chart fits this. | without that condition |
| none does, and a name is why | No song is called just `'goodnight'`. | the nearest names |
| none does, and the level is above the mix's last | There’s no `S28` on Phoenix 2. The last one is `S26`. | `level = S26` |
| a side brought other types along, and the filter names no type | 12 of these are Half-Double. | `… and type <> 'Half-Double'` |
| charts are left out because nobody knows the fact | 37 more might fit, but their `bpm` isn’t known. | `bpm in (180, none)` |
| the same about the player, where a chart they never passed could be meant too: `grade < 'AA'` | 1,734 more have no `grade` of yours. | `(grade < 'AA' or grade = none)` |
| songs found by `bpm` reach other speeds as well: `level = D20 and bpm <= 150` | 4 of these change speed on the way. | `level = D20 and fastestBpm <= 150` |
| a whole number is asked of a field with decimals: `level = S20 and scoringLevel = 21` | That’s 21.0 alone. From 21 to 21.9 it’s 29. | `level = S20 and scoringLevel between 21-21.9` |
| the filter came by a link and asks about the player | This asks about you, whoever sent it. | - |

#### Scenario: read from left to right
- **GIVEN** Phoenix 2 holds 132 charts of remixes, 47 of them at 22 or above, and 20 of full songs at 22 or above
- **WHEN** `songType = 'Remix' or songType = 'Full Song' and level >= 22` is asked on Phoenix 2
- **THEN** the answer finds 67 charts, and says that the other way it's 152
- **AND** the other filter is `songType = 'Remix' or (songType = 'Full Song' and level >= 22)`

### Requirement: PQL-023 A filter in words, and its short names
The answer MUST take a filter apart into the conditions between its outer `and`s, so that each can be said in the
reader's language: in words, and as a short name for a small place. For each of them it MUST also hold the filter
without that condition, and how many charts that finds. What stands in brackets is one of them. A value MUST keep the
word it has in PQL, a badge, a channel and a tier too, so that it's found again in the text; only a short name says
the kinds of songs in the reader's language.

| Condition | In words | Short name |
|---|---|---|
| `level between S20-S22` | Level: S20 to S22 | the levels themselves |
| `level = D` | Level: any Double | the same |
| `level = Crazy9` | Level: Crazy 9 | Crazy 9 |
| `passed = false` | Passed: no | Not passed |
| `debut = false` | New in this mix: no | From older mixes |
| `debutMix = 'NX2'` | Debut mix: NX2 | Since NX2 |
| `onMix <> 'Phoenix 2'` | On mix: not Phoenix 2 | Not on Phoenix 2 |
| `everLevel = S17` | Ever at level: S17 | Once S17 |
| `change = 'Uprated'` | Change: Uprated | Uprated |
| `stepArtist = 'NIMGO'` | Step artist: NIMGO | Steps by NIMGO |
| `songType = 'Arcade'` | Song type: Arcade | Arcade only |
| `songType notin ('Remix', 'Full Song')` | Song type: not Remix or Full Song | No remixes or full songs |
| `channel = 'K-Pop'` | Channel: K-Pop | Only K-Pop |
| `skill <> 'Twists'` | Skill: not Twists | No Twists |
| `grade >= 'AA'` | Your grade: AA or better | Your grade AA or better |
| `passDifficulty < 'Hard'` | Pass difficulty: easier than Hard | Pass difficulty easier than Hard |
| `bpm between 180-200` | BPM: 180 to 200 | BPM 180 to 200 |
| `song contains 'love'` | Song: with “love” in it | “love” |
| `passDifficulty = none` | Pass difficulty: not known | Pass difficulty not known |
| `passDifficulty notin ('Hard', none)` | Pass difficulty: known, not Hard | Pass difficulty known, not Hard |
| `savedIn = 'To Do'` | Saved in: To Do | On your To Do list |
| `passedOn = none` | Passed on: nowhere | Passed nowhere |

#### Scenario: what a condition costs
- **GIVEN** Phoenix 2 holds 449 singles from S20 to S22, and PlayerOne hasn't passed 31 of them
- **WHEN** `level between S20-S22 and passed = false` is asked for PlayerOne
- **THEN** the answer holds two conditions, "Level: S20 to S22" and "Passed: no"
- **AND** the filter without the second is `level between S20-S22`, with 449

### Requirement: PQL-024 What's written for somebody
What can only mean one thing MUST be written the way it's kept (see PQL-012), as soon as it's finished, as the table
says. What has two meanings MUST stay as it is, and so MUST everything behind the caret.

| When | What's written |
|---|---|
| a space, a comma, a sign or `)` ends something finished | `s20-22 ` becomes `level between S20-S22 `; `not passed ` becomes `passed = false `; `level != ` becomes `level <> `. A name that could still go on waits |
| a comma follows a finished value | `level = S20,` becomes `level in (S20, ` |
| `(` or `'` is written in front of other text | its other half as well, with the caret between them |
| Enter, or the button that asks for the charts | the whole filter as it's kept; one that can't be read stays as it is, with the caret at what's wrong |
| levels are picked on a map of all levels | the condition on levels anew, in its place or in front of the others, the shortest way it can be said: `level between 20-22` for both sides, `level >= S20`, `level <> CoOp`. All levels of the mix, or none, are no condition |

#### Scenario: levels from the map
- **GIVEN** a filter reads `level = S20 and passed = false`
- **WHEN** S21 and S22 are picked on the map in place of S20
- **THEN** it reads `level between S21-S22 and passed = false`

#### Scenario: a filter without levels
- **GIVEN** a filter reads `passed = false or debut = true`
- **WHEN** S20 is picked on the map
- **THEN** it reads `level = S20 and (passed = false or debut = true)`

#### Scenario: another pick, beside levels inside an or
- **GIVEN** a filter reads `level = S21 and (level = S20 or passed = false)`, S21 picked on the map
- **WHEN** S22 is picked there
- **THEN** it reads `level = S22 and (level = S20 or passed = false)`

### Requirement: PQL-025 All the fields, and how to filter
The list of all the fields MUST show those of PQL-017 in five groups - Chart, Mixes, Song, How hard, You - and MUST
find one by its name, by what it means in the reader's language, by another word for it, or by one of its values. A
field in it MUST say what it holds, how many charts of the mix have a fact for it, a real chart as an example, its
signs and its values, ready to be added to what's written. "How to filter" MUST explain PQL by filters that can be
pressed, each with the number of charts it finds on the mix, and MUST let somebody try them without touching their own
filter until they add one to it.

#### Scenario: found by a value
- **GIVEN** somebody has opened the list of all the fields
- **WHEN** they search it for "remix"
- **THEN** it shows `songType`, and says that "Remix" is why

#### Scenario: trying a filter
- **GIVEN** a player's filter is `level = S20`, and they have opened "How to filter"
- **WHEN** they press the example `songType <> 'Remix'` there
- **THEN** the example's charts are counted, and their own filter still reads `level = S20`

### Requirement: PQL-026 Who made it are the people behind a credit
`artist` and `stepArtist` MUST hold everybody behind a credit, each under one name, and the credit itself as it's
printed. So a song by two people is found under each of them, and a filter for the whole credit finds it too. Who is
behind a credit MUST be what the table says, and the same wherever the site counts songs or charts for somebody (see
Y26BADGE-021). Two names the game keeps apart, such as BanYa and BanYa Production, MUST stay two. `none` MUST find
only what names nobody.

| A credit | Who is behind it |
|---|---|
| names with `&`, `x`, `+`, `/`, `vs`, `feat.`, "remixed by" or "produced by" between them | each of them: HyuN and MIIM for "HyuN & MIIM" |
| a name with something in brackets behind it | the name: IVE for "IVE (아이브)" |
| another spelling, or another name of somebody's | that person: Yahpp for "YAHPP", MAX for "SLAM", Cosmograph for "Lunatic Sounds" |
| a name that only looks like several | that one: "Seo Taiji & Boys" |
| none, on a song whose maker is known all the same | that person: sakuzyo for Destr0yer |
| ANDAMIRO, the maker of the game, in place of a step artist | nobody, but the credit can still be asked for |

#### Scenario: a song by two
- **GIVEN** Paradoxx is credited to SLAM & Nato, and SLAM is another name of MAX's
- **WHEN** each filter of the table is asked on Phoenix 2
- **THEN** it finds Paradoxx S21 where the table says so

| Filter | Finds it |
|---|---|
| `artist = 'MAX'` | yes |
| `artist = 'Nato'` | yes |
| `artist = 'SLAM & Nato'` | yes |
| `artist = 'SLAM'` | no: that's a credit of its own, on other songs |
| `artist <> 'MAX'` | no |

#### Scenario: steps by two
- **GIVEN** the steps of 1949 D28 are credited to FEFEMZ & EXC
- **WHEN** `level = D28 and stepArtist = 'EXC'` is asked on Phoenix 2
- **THEN** it finds 1949 D28

### Requirement: PQL-027 Over several mixes a chart is found once, read on one of them
A filter MUST be able to be asked of one mix, of several, or of every mix there is. Each chart MUST be found once,
read on the newest of these mixes that has it, the main line first (see MIXKIT-006): Rise, Rise Arcade and Infinity
speak only for a chart the main line hasn't there. The answer MUST say for each chart which mix that is. What this
spec says of "the mix" MUST then hold for each chart on the mix it's read on, as the table says, so two conditions
that were true on two different mixes find nothing. A level from before Exceed MUST then be found by its name alone,
and never by `S9`, `9` or `S`, so that the old scale and today's don't mix. Which mixes are looked at MUST NOT be part
of a filter, so one that was kept or sent finds on a mix what it found there before, and `mix` MUST be refused as a
field (see PQL-011).

| Condition | Over several mixes it asks |
|---|---|
| `level`, `noteCount`, `channel`, `passDifficulty` and the like | how the chart is on the mix it's read on |
| `version` | which update of that mix brought it: 19 mixes have one called "Release", and each chart is asked about its own mix's |
| `debut` | whether it came out on the mix it's read on |
| `passed`, `played`, `grade`, `score` and the like | about the player's best on that mix, in that mix's letters |
| `debutMix`, `onMix`, `everLevel`, `change`, `passedOn` | the same as on one mix (see PQL-002, PQL-028, PQL-029) |

#### Scenario: one chart, read here and there
- **GIVEN** the hardest single Bee had on The Prex 3 was a Crazy 9 there, an S15 on Prime 2 and an S16 on XX, and is an S17 on Phoenix and Phoenix 2
- **WHEN** each filter of the table is asked of the mixes beside it
- **THEN** it finds that chart where the table says so

| Filter | Asked of | Finds it |
|---|---|---|
| `level = S17` | XX and Phoenix 2 | yes, read on Phoenix 2 |
| `level = S16` | XX and Phoenix 2 | no |
| `level = S16` | Prime 2 and XX | yes, read on XX |
| `level = Crazy9` | The Premiere 3 and The Prex 3 | yes, read on The Prex 3 |
| `level = S9` | The Premiere 3 and The Prex 3 | no: only its name finds it |
| `level = S16` | every mix | no |

#### Scenario: Rise speaks last
- **GIVEN** a chart of Extravaganza is an S19 on Phoenix and an S18 on Rise, which is newer
- **WHEN** `song = 'Extravaganza' and level = S19` is asked of Phoenix and Rise
- **THEN** it finds that chart, read on Phoenix

#### Scenario: everything there is
- **GIVEN** 10,195 charts stand on one mix or more, and none of them is a ghost
- **WHEN** an empty filter is asked of every mix
- **THEN** it finds all 10,195, each once

### Requirement: PQL-028 What can be asked about a chart's life
A filter MUST be able to ask about a chart's life with the fields in the table, on one mix as on several. `onMix` and
`everLevel` MUST look at every mix there is, whichever ones are looked at, and `change` MUST ask what the mix the
chart is read on did to it.

| Field | What it asks | Written | Signs | `none` |
|---|---|---|---|---|
| `onMix` | which mixes have had it, whether or not it's still there | as `debutMix` is (see PQL-002) | those of a name that has an order | not taken: every chart has been on one |
| `everLevel` | which levels it has stood at, those from before Exceed by their names alone (see PQL-027) | as PQL-004 says | those of `level` | not taken |
| `change` | how the mix changed it, as the next table says | `'Uprated'`, `'Downrated'`, `'Back'` | those of a name | it stayed as it was, or is new |

| `change` | The chart |
|---|---|
| `'Uprated'`, `'Downrated'` | has a higher level, or a lower one, than on the last mix of the main line before this one that had it |
| `'Back'` | is on this mix of the main line, wasn't on the one right before it, and was on an older one |

Levels MUST be compared on one scale alone: from The Prex 3 to Exceed nothing is uprated or downrated, and before
Exceed only a chart that kept its level's name, or had none on file on both mixes, can be. A co-op's number of players
is no level. A chart can be `'Back'` and uprated at once.

#### Scenario: Bee's life
- **GIVEN** a single of Bee came out on The Premiere 3 as a Crazy 9, was one on The Prex 3 too, was an S16 on XX and is an S17 on Phoenix and Phoenix 2, and was never an S9
- **WHEN** each filter of the table is asked on Phoenix 2
- **THEN** it finds that chart where the table says so

| Filter | Finds it |
|---|---|
| `everLevel = S16 and level = S17` | yes |
| `everLevel = Crazy9` | yes |
| `everLevel = S9` | no |
| `onMix = 'XX'` | yes |
| `onMix <> 'Prex 3'` | no |
| `change = 'Uprated'` | no: it was an S17 on Phoenix already |
| `change = none` | yes |

#### Scenario: back, and easier
- **GIVEN** a single of Storm was an S3 on Fiesta 2, was on none of Prime, Prime 2 and XX, and is an S2 on Phoenix
- **WHEN** `change = 'Back' and change = 'Downrated'` is asked on Phoenix
- **THEN** it finds that chart

#### Scenario: what Phoenix 2 hasn't got
- **GIVEN** PICK ME S17 was on Prime 2 and XX, and on nothing newer
- **WHEN** `onMix = 'XX' and onMix <> 'Phoenix 2'` is asked of every mix
- **THEN** it finds PICK ME S17, read on XX

### Requirement: PQL-029 Where the player has passed it
`passedOn` MUST ask on which mixes the player has passed the chart, whichever mixes are looked at, while `passed` goes
on asking about the mix the chart is read on. Its mixes MUST be written, ordered and signed as those of `onMix` are
(see PQL-028), and a broken best MUST NOT count. `none` MUST find what the player has passed nowhere. With nobody
signed in it MUST be left out, as every condition about the player is (see PQL-011).

#### Scenario: passed before, but not here
- **GIVEN** PlayerOne passed Good Night S20 on XX, broke on it on Phoenix 2, and has passed 4NT S20 nowhere
- **WHEN** each filter of the table is asked for PlayerOne on Phoenix 2
- **THEN** it finds the two charts where the table says so

| Filter | Good Night S20 | 4NT S20 |
|---|---|---|
| `passedOn = 'XX' and passed = false` | yes | no |
| `passedOn <> 'XX'` | no | yes |
| `passedOn in ('Phoenix', 'Phoenix 2')` | no | no |
| `passedOn = none` | no | yes |
| `passed = false` | yes | yes |
