---
prefix: PQL
---
# PQL - the filter that says which charts you want

## Purpose

A filter is a line of text that says which charts somebody wants. `level between S20-S22 and passed = false` is every
single from S20 to S22 they haven't passed. PQL, the Pump Query Language, is the language it's written in. It can ask
about a chart, about its song, about how hard it is, and about the player who asks. People save filters and send them
to each other, so a filter is the same text in all nine languages of the site and finds the same charts wherever it's
used. The pages themselves only ever call it a filter. This spec says what can be written, what each sign means, what
a filter finds, and what happens to a text that isn't one. The field it's written in has a spec of its own, and each
fact a filter asks about belongs to the spec named beside it.

## Requirements

### Requirement: PQL-001 A filter finds the charts of one mix that fit it
A filter MUST find exactly those charts of one mix that fit all it says, each as it is on that mix (see CATALOG-004),
and never a ghost chart (see GHOST-002). It is made of conditions - a field, a sign and what's wanted - joined with
`and` and `or`. A filter with nothing in it MUST find every chart of the mix. The names of the fields and the other
words of the language MUST be read in any letter case and MUST NOT be translated.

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
A filter MUST be able to ask about the fields in the table, and about the player with those of PQL-009. Each fact MUST
be the one the rule named beside it gives, on the mix the filter is asked on, and a chart the last column names MUST
have none (see PQL-008).

| Field | What it asks | Written | No fact for |
|---|---|---|---|
| `level` | the level on its bubble; a co-op's is its number of players (see CATALOG-008) | as PQL-004 says | - |
| `type` | its chart type (see CATALOG-006) | `'Single'`, `'Double'`, `'Co-op'`, `'Half-Double'`, `'Single Performance'`, `'Double Performance'` | - |
| `skill` | what the steps ask of you: PIU Center's own picks for the chart, three at most (`top3:`, see PIUC-010) | the badges' names (see SKILLS-022) | charts PIU Center has no analysis of, every co-op among them |
| `noteCount` | how many notes it has (see CATALOG-010) | a number | charts whose count hasn't been learned |
| `nps` | its notes per second (see PIUC-010) | a number | the same as `skill` |
| `version` | the update that brought it to this mix (see VERSION-002) | the names of the mix's versions, the oldest lowest (see VERSION-001) | charts whose update isn't known |
| `debut` | whether it first came out in this mix (see VERSION-002) | `true`, `false` | - |
| `song` | the song's name | a name | - |
| `artist` | who made the song | a name | songs that credit nobody |
| `songType` | which cut of the song it is | `'Arcade'`, `'Short Cut'`, `'Full Song'`, `'Remix'` | - |
| `channel` | where the song sits on the machine (see CHANNEL-002) | the channels' names (see CHANNEL-001) | songs with no channel on the mix |
| `bpm` | every speed the song reaches (see PQL-007) | a number | songs with no BPM |
| `slowestBpm`, `fastestBpm` | the song's slowest part, and its fastest | a number | the same as `bpm` |
| `bpmChanges` | whether the song gets faster or slower on the way | `true`, `false` | the same as `bpm` |
| `duration` | how long the song runs | minutes and seconds, `2:10` | songs whose length isn't known |
| `passDifficulty` | how hard it is to pass for its level, as the chart list has it (see CHARTS-010) | `'Overrated'`, the easiest, `'Very Easy'`, `'Easy'`, `'Medium'`, `'Hard'`, `'Very Hard'`, `'Underrated'`, the hardest | charts with no tier yet |
| `scoreDifficulty` | how hard it is to score for its level, as the chart list has it (see CHARTS-010) | the same seven | charts with no tier yet, every co-op among them |
| `scoringLevel` | how hard it is to score, as a level with a decimal: its kept scoring level, never its listed one (see SCLVL-008) | a number | charts with none kept |

#### Scenario: a chart's facts and its song's
- **GIVEN** Odin D23 has 1,234 notes on Phoenix 2, and Odin runs for 2:07 at 200 BPM
- **WHEN** `noteCount > 1200 and duration >= 2:00 and bpm = 200` is asked on Phoenix 2
- **THEN** it finds Odin D23

#### Scenario: a chart rated on one mix alone
- **GIVEN** a chart is Hard to pass on Phoenix and has no tier on Phoenix 2 yet
- **WHEN** `passDifficulty = 'Hard'` is asked on Phoenix 2
- **THEN** it doesn't find that chart

### Requirement: PQL-003 What each sign means, and which fields take it
Each sign MUST keep the charts the table says, and only on the fields it names. `version`, `passDifficulty`,
`scoreDifficulty`, `grade` and `plate` hold names that have an order, so they MUST take the signs of a number as well.
`skill` and `savedIn` can hold several names on one chart, and one that fits MUST be enough.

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
no level, so it MUST go with `=`, `<>`, `in` and `notin` only. `type` names one chart type, never a side.

| Written | Finds |
|---|---|
| `S20` | the Singles folder at 20 (see CATALOG-008): singles, and Single Performances where a mix has them |
| `D20` | the Doubles folder at 20: doubles, Half-Doubles and Double Performances |
| `20` | both of them, and no co-op |
| `CoOp3` | the co-ops for three players, also one that carries a level beside its players |
| `SP20`, `HD20`, `DP20` | the Single Performances, Half-Doubles or Double Performances at 20, and nothing else |
| `S`, `D`, `CoOp` | a whole side, whatever the level |

#### Scenario: doubles without the half-doubles
- **GIVEN** a mix holds doubles, Half-Doubles and Double Performances at 20
- **WHEN** `level = D20 and type <> 'Half-Double'` is asked on it
- **THEN** it finds the doubles and the Double Performances at 20, and no Half-Double

#### Scenario: a number alone
- **GIVEN** Phoenix 2 holds singles from 1 up, doubles from 4 up, and co-ops for two to five players
- **WHEN** `level <= 5` is asked on Phoenix 2
- **THEN** it finds the singles from 1 to 5 and the doubles at 4 and 5, and no co-op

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
| `artist = 'BanYa'` | the songs BanYa is credited with alone |
| `artist contains 'BanYa'` | these, and the ones credited to BanYa & Cranky |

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
the opposite. `level` and the fields that are `true` or `false` don't take `none`.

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
about their best on the chart on the mix the filter is asked on (see BEST-002). A filter with one of these fields and
nobody signed in MUST be refused (see PQL-011).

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
it stands in the text. It MUST NOT look like a filter that finds every chart, nor like one that finds none.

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
| `passed = false`, with nobody signed in | it asks about a player who isn't there |
| more than 1,000 letters, more than 100 conditions, or more than 10 brackets inside each other | it's too long |

#### Scenario: a slip in a long filter
- **GIVEN** somebody asks `level between S20-S22 and songType = 'Remixx'`
- **WHEN** the filter is read
- **THEN** the answer says that `songType` has no such value, and points at `'Remixx'`
- **AND** it holds no charts and no number of charts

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

#### Scenario: another spelling of a value
- **GIVEN** a tool writes channels as `RiseVol1` and the machine as R!SE Vol.1
- **WHEN** `channel = 'RiseVol1'` is asked on Phoenix 2
- **THEN** it finds the charts of R!SE Vol.1
- **AND** the filter is kept as it was typed

### Requirement: PQL-013 The same filter on another mix
Every field MUST be read on every mix, and a mix that knows a fact of none of its charts has it missing on all of them
(see PQL-008). A value that only another mix has MUST be read and find nothing, and one that no mix has MUST be
refused; versions are each mix's own. Grades MUST keep one order on all mixes, with or without the plus grades, and a
mark of Rise MUST be read as the plate it's kept as.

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
| `version = '2.08.0'` | Phoenix 2 | refused: Phoenix 2 had no such update |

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

#### Scenario: a level that's all passed
- **GIVEN** PlayerOne has passed every S20 of Phoenix 2 and no S21
- **WHEN** `level between S20-S21 and passed = false` is asked for PlayerOne
- **THEN** it finds S21s alone
- **AND** it names S20 and S21

### Requirement: PQL-015 How soon a filter knows what changed
A filter MUST go by the facts the chart list goes by, and a change MUST reach it as the table says.

| What changed | A filter knows it |
|---|---|
| a chart, its level, its song, its update or its channel | at once when the maintainer adds charts or uses Clear Cache (see CATALOG-013), otherwise within a day of the chart list (see CATALOG-012) |
| a note count that was learned | with the next filter |
| a pass difficulty, a score difficulty, a scoring level, PIU Center's analysis | from the next 13:00 UTC on (see CHARTS-024) |
| the player's bests, their To Do list, their Favorites, their PUMBILITY | with the next filter |
| `recordedDays` | at midnight UTC |

#### Scenario: a pass a minute ago
- **GIVEN** PlayerFour asked `level = S20 and passed = false` and got Good Night S20 among others
- **AND** they have since recorded a pass on it
- **WHEN** they ask the same filter again
- **THEN** it no longer finds Good Night S20
