---
prefix: NUMBERS
claims:
  routes: [/Leaderboards/Numbers, "/Leaderboards/Numbers/{Number}", /Leaderboards/HowItsCounted]
  jobs: [rebuild-leaderboards]
---
# Player numbers - what PIU Scores counts about how someone plays

## Purpose

Beside a player's ratings, PIU Scores counts how they play on Phoenix, Phoenix 2, Rise and Rise Arcade: arrows
pressed, hours and days played, how many tries a chart took, the longest run of top grades. Most of it is counted from
the plays an import or a tool brings in, and a few numbers from the player's records. No number counts toward
PUMBILITY. Plays are missed when an import comes too late to see them, so most numbers are at least what the player
really did, never more. This spec states what a play is here, what each number counts on each mix, and when a player's
numbers are worked out. Which plays are kept at all is the score history's spec (see HISTORY-001), and the official
PIU site's behavior is not described here.

## Requirements

### Requirement: NUMBERS-001 What counts as a play
A play MUST be a kept play (see HISTORY-001) that the table lets count, on a chart that isn't a ghost chart on its mix
(see GHOST-002), played on or after 2026-07-30; a number counted from judgments MUST also take the plays from
2026-07-17 on. A play made on a Limbo Day (see DAILY-004) MUST count like any other.

| A kept play that came from | Counts as a play |
|---|---|
| an official import, from the recent plays | yes |
| an official import, from the best list, kept at its card's date | yes |
| an official import, from the best list, kept at the time it was saved, because its card has no date (see BEST-011) or a different play already holds that time (see HISTORY-002) | no |
| `POST api/v2/players/me/plays` | yes, but not what the PIU Scores Watcher read off Rise's song list (`watcher-songlist`), which has only the time it was read |
| the Record Score form, `POST api/phoenixScores` or a spreadsheet upload | no |

#### Scenario: a first Phoenix import
- **GIVEN** PlayerOne's first Phoenix import saves 1,200 records from cards with no date, and keeps 38 plays from their recent plays
- **WHEN** their Phoenix numbers are worked out
- **THEN** their Plays is 38
- **AND** none of the 1,200 adds a day played

#### Scenario: trying for a low pass
- **GIVEN** today is Limbo Day, and PlayerTwo's import brings six plays of the day's S8
- **WHEN** their numbers are worked out
- **THEN** all six count in Plays, Time Played and Arrows Pressed

### Requirement: NUMBERS-002 What each number counts
A player's numbers MUST be kept for each mix apart, each counting what the table says of that player on that mix.

| Number | What it counts |
|---|---|
| Arrows Pressed | the Perfects, Greats, Goods and Bads of every play with judgments, hold ticks included as the game judges them |
| Perfects, Bads, Misses | that judgment, on the same plays |
| Time Played | the length of the songs played (see NUMBERS-003) |
| Plays | every play: passes, broken runs and stage breaks |
| Days Played | the days with a play, a day running from 05:00 UTC to the next 05:00 UTC |
| Stage Breaks | the plays that are stage breaks |
| Rough Games | the plays that earned a Rough Game (see PSCALC-004) |
| Most Tries | the plays one chart took (see NUMBERS-004) |
| Longest SSS+ Streak | the plays in a row at the top grade (see NUMBERS-005) |
| Perfect Games | the player's records that are passes scoring 1,000,000 |
| Full Combos | the player's records that carry the Full Combo or the Perfect Game mark (see PSCALC-005) |
| Charts Passed | the passes on the player's row of ratings (see RATING-007) |

#### Scenario: a play with no judgments
- **GIVEN** PlayerThree has 40 plays on Phoenix 2, 31 of them with judgments
- **WHEN** their numbers are worked out
- **THEN** their Plays is 40
- **AND** their Arrows Pressed adds up the 31

#### Scenario: a play after midnight
- **GIVEN** PlayerFour's only plays are at 22:00 UTC on 2026-12-04 and at 03:00 UTC on 2026-12-05
- **WHEN** their numbers are worked out
- **THEN** their Days Played is 1

### Requirement: NUMBERS-003 A stage break is timed up to where it ended
Time Played MUST add the whole length of its song for a play that reached the last note, passed or not. For a stage
break it MUST add the share of that length that the play's judged notes are of the chart's note count on the mix,
never more than all of it. A stage break with no judgments or on a chart with no note count, and any play of a song
with no length, MUST add nothing. A broken play from before 2026-08-17 whose judged notes fall short of the chart's
note count MUST count as a stage break.

#### Scenario: halfway
- **GIVEN** a song lasts two minutes, and its D23 has 1,000 notes on Phoenix 2
- **WHEN** PlayerFive's stage break on it, with 500 notes judged, is counted
- **THEN** it adds one minute to their Time Played

### Requirement: NUMBERS-004 Most Tries counts the plays up to a first pass
Most Tries MUST be the most plays a player made of one chart up to and including their first pass on it, and MUST name
that chart; between charts that took the same number it MUST name the one passed last. A chart MUST NOT count while
the player has never passed it, or while their play history holds a pass on it that isn't a play (see NUMBERS-001),
because that pass may be older than every play of theirs on it.

#### Scenario: the chart that took 41
- **GIVEN** PlayerSix's play history on Paradoxx S26 holds 40 plays without a pass, then a pass
- **WHEN** their numbers are worked out
- **THEN** their Most Tries is 41, on Paradoxx S26

#### Scenario: a chart passed long ago
- **GIVEN** PlayerSeven passed an S21 before 2026-07-30, and has since broken on it 12 times and passed it again
- **WHEN** their numbers are worked out
- **THEN** that S21 is not among the charts counted

#### Scenario: an old pass with no date
- **GIVEN** PlayerSeven's first Phoenix import brings three breaks and a pass on a D18 from their recent plays, and saves a better pass on it from a card with no date
- **WHEN** their numbers are worked out
- **THEN** that D18 is not among the charts counted

### Requirement: NUMBERS-005 The longest streak at the top grade
The streak MUST be the most plays in a row, by the time they were played, at the mix's highest letter grade (see
PSCALC-002), SSS on Rise and SSS+ on the other mixes, counted over the plays made on or after 2026-07-30, those with
judgments and the stage breaks, on charts of level 10 and above. A play at a lower grade, a broken run and a stage
break MUST end it. A play of a co-op, of a chart below level 10, and of a Limbo Day's chart on that day (see
DAILY-004) MUST neither count nor end it. A past Limbo Day's chart is known from its finished board, so on one
nobody passed, the day's chart counts like any other.

#### Scenario: Limbo in the middle
- **GIVEN** PlayerEight makes 12 plays at SSS+ in a row, then on Limbo Day a passing 310,000 on the day's S12, then three more plays at SSS+
- **WHEN** their numbers are worked out
- **THEN** their longest streak is 15

#### Scenario: a stage break ends it
- **GIVEN** PlayerNine makes 7 plays at SSS+ in a row, then a stage break on a D22, then 4 plays at SSS+
- **WHEN** their numbers are worked out
- **THEN** their longest streak is 7

### Requirement: NUMBERS-006 An estimate of the steps among the arrows
With Arrows Pressed, PIU Scores MUST keep an estimate of how many of them were steps and not hold ticks: each play's
arrows, less the share of its chart's notes that are hold ticks by the chart's step file (see STEPS-001). A chart with
no such share MUST take the average share of the charts at its level that have one; a level where fewer than five do,
and a co-op chart, MUST take the average share of every chart that has one.

#### Scenario: a chart of half hold ticks
- **GIVEN** half of a D20's notes are hold ticks by its step file
- **WHEN** PlayerTen's play on it, with 1,200 arrows, is counted
- **THEN** it adds 1,200 to their Arrows Pressed
- **AND** 600 to the estimate of steps

### Requirement: NUMBERS-007 Which numbers each mix has
Each mix MUST have the numbers the table gives, and every other mix MUST have none.

| Number | Phoenix and Phoenix 2 | Rise | Rise Arcade |
|---|---|---|---|
| Arrows Pressed, Time Played, Plays, Days Played, Perfects, Bads, Perfect Games, Most Tries, the longest streak | yes | yes | yes |
| Charts Passed | yes | no | yes |
| Full Combos | no | yes | no |
| Misses | no | yes | yes |
| Rough Games, Stage Breaks | yes | no | no |

#### Scenario: marks on Rise
- **GIVEN** PlayerEleven has records on Rise
- **WHEN** their Rise numbers are worked out
- **THEN** they have Full Combos and no Rough Games

### Requirement: NUMBERS-008 Numbers are worked out again whole, once the player goes quiet
A player's numbers on a mix, their Weekly Charts and Daily Step sums among them (see BOARDS-016, BOARDS-017), MUST
always be worked out again from everything stored for them there, never added to. That MUST happen when 30 seconds
have passed since the last thing in the table for that player and mix, once, however many there were. Chart #1s
and Best Chart Placement MUST be worked out for everyone on the mix at once, after any one player's numbers. A
profile going private or public changes them from the next time that happens.

| What sets it off | Its rule |
|---|---|
| a play is kept, whether or not it beats the player's record | HISTORY-001 |
| a record is saved, changed or withdrawn | BEST-001, BEST-012 |
| a stored session is undone | UNDO-010 |
| "Best scores" or "Play history" is deleted | BEST-013 |
| a Weekly Charts or Daily Step entry is saved | WEEKLY-008, DAILY-008 |
| "Weekly & Daily Step entries" are deleted | WEEKLY-023 |

#### Scenario: an import that beats nothing
- **GIVEN** PlayerTwelve's official import keeps 12 new plays and changes no record
- **WHEN** 30 seconds have passed
- **THEN** their Plays is 12 higher

#### Scenario: undoing an import
- **GIVEN** PlayerThirteen's numbers include 31 plays from an import they have just undone
- **WHEN** 30 seconds have passed
- **THEN** their numbers are what they were before that import

### Requirement: NUMBERS-009 `rebuild-leaderboards` works everyone out again every night
Where recurring jobs are not parked (`PreventRecurringJobs`), `rebuild-leaderboards` MUST run every day at 05:20 UTC,
after the day's boards have turned (see WEEKLY-002, DAILY-002), and MUST work out again the numbers of every player
with a play, a record, a weekly or Daily Step entry, or a number already kept, on Phoenix, Phoenix 2, Rise or Rise
Arcade. A player whose numbers can't be worked out MUST keep their last ones, and the rest MUST still be done. On a
Monday the run MUST then keep every figure a board with arrows ranks by, in place of the Monday's before (see
BOARDS-019); a missed Monday MUST be made up by the next run, once a first Monday has been kept.

#### Scenario: a song's length is corrected
- **GIVEN** a song PlayerFourteen has passed ten times has its length corrected from 1:50 to 2:00
- **WHEN** `rebuild-leaderboards` runs
- **THEN** their Time Played is 100 seconds longer

### Requirement: NUMBERS-010 By the Numbers shows every board at a glance
`/Leaderboards/Numbers`, a page of the PIU Scores Leaderboards (see BOARDS-001), MUST show a card for each number the
mix in view has (see NUMBERS-007), in the table's groups and order, under "Counted from every play that reaches PIU
Scores. + means at least that many, ≈ means about." with "How it's counted →". A card MUST show the number's first
three players and then, for a signed-in viewer who isn't one of them, their own row, under a dotted line like a
weekly card's (see WEEKLY-010) that counts every row between, players tied with them included, and MUST open the
number's board (see NUMBERS-011). A signed-in viewer MUST also find "All of yours on one page →", which opens their
own player page.

| Group | Its numbers, in order |
|---|---|
| "How Much" | Arrows Pressed, Time Played, Plays, Days Played |
| "How Well" | Perfects, the longest streak, Perfect Games, then Charts Passed or Full Combos |
| "The Rough Side" | Bads, then Misses or Rough Games and Stage Breaks, then Most Tries |

#### Scenario: a player outside the top three
- **GIVEN** PlayerFifteen is 25th of 88 on Arrows Pressed, no two of them tied
- **WHEN** they open `/Leaderboards/Numbers`
- **THEN** the Arrows Pressed card shows places 1 to 3, a dotted line reading "21 more", then their row

### Requirement: NUMBERS-011 A number's own board
`/Leaderboards/Numbers/{Number}` MUST rank the public players whose number is above zero, and the viewer when theirs
is, and no other private player (see SESSION-001), with the places, chips, search, pages and way to your row the
section's other boards have (see BOARDS-003, BOARDS-007, BOARDS-008, BOARDS-009, BOARDS-012), and no arrows. It MUST
offer a picker of the mix's numbers, the line the table gives, how sure the number is (see NUMBERS-012), and columns
of the player's Plays, left out on the Plays board, the table's second figure and the number, in that order but for
Most Tries, where the chart comes before the Plays. An address naming no number the mix has MUST open
`/Leaderboards/Numbers`. On a screen at most 600 pixels wide "Plays" MUST be left out, and on one at most 500 pixels
wide the second figure too.

| Number | Its line | The second figure |
|---|---|---|
| Arrows Pressed | "Every Perfect, Great, Good and Bad on plays that came with judgments. Hold ticks count, as they do in the game. Misses don't." | "Perfects", their share of the arrows |
| Time Played | "The length of every song you played. A stage break counts up to where it ended." | "Per day played" |
| Plays | "Every play PIU Scores has seen, passed or not. Walk-offs aren't kept." | "Per day played" |
| Days Played | "Days with at least one play." | none |
| Perfects | "Every Perfect on plays that came with judgments." | "Of arrows" |
| Longest SSS+ Streak, SSS on Rise | "The most plays in a row at SSS+, on charts from level 10 up. A lower grade or a stage break ends it, unless it was a Limbo Day's chart. Open a row to see the plays in it." | "Levels", the lowest and highest in it |
| Perfect Games | "Charts where your best score is 1,000,000." | "Passed", their Charts Passed |
| Charts Passed | "Different charts you have passed." | "Comp Lv", their competitive level |
| Full Combos | "Charts where your best has the Full Combo or Perfect Game mark." | "Passed" |
| Bads, Misses | "Every Bad on plays that came with judgments.", or "Every Miss …" | "Per play" |
| Rough Games | "Passes with more than 20 Misses." | "Of plays" |
| Stage Breaks | "Plays that ended before the song did." | "Of plays" |
| Most Tries | "The most plays it took you to pass one chart, and which chart." | "Chart", the chart, which opens its details (see DETAILS-001); at 500 pixels and under it goes under the player's name |

#### Scenario: a private rival's hours
- **GIVEN** PlayerSixteen's profile is private, and PlayerSeventeen holds them as a rival
- **WHEN** PlayerSeventeen opens Time Played
- **THEN** PlayerSixteen has no row on it

#### Scenario: opening a streak
- **GIVEN** PlayerEighteen's longest streak is 15 plays
- **WHEN** a visitor opens PlayerEighteen's row on the streak's board
- **THEN** the first 12 of its plays open beneath it, with "Show all 15 plays"

### Requirement: NUMBERS-012 Every number says how sure it is
A number MUST carry the sign the table gives wherever the site shows it, and on its own board MUST say what the last
column does. On a mix with an official site Arrows Pressed, Perfects and Bads MUST say "At least this many. Only plays
that came with judgments can be counted." instead, or, to a signed-in viewer whose Plays there didn't all come with
judgments, "At least this many. {n} of your {m} plays came with judgments.", {m} being their Plays and {n} how many of
those have judgments. Arrows Pressed MUST end that line with "; the other {k} would add about {x}.", {x} being their
own arrows per judged play over those {k}, to the nearest thousand; that clause MUST be left out when {x} would be 0.

| How sure | The numbers | Its sign | On its board |
|---|---|---|---|
| exact | Perfect Games, Full Combos, Charts Passed | none | "Exact. It comes from best scores, so nothing is missing once they are imported." |
| at least | every other number but the streak | "+" after it | "At least this many.", then "Plays beyond your last 50 are missed when you import late." on a mix with an official site, "Plays made while the PIU Scores Watcher was closed are missed." on Rise and Rise Arcade |
| about | the longest streak, and the estimate of steps (see NUMBERS-006), which MUST be rounded to the nearest thousand | "≈" before it | "About this many. A play that never reached PIU Scores could have ended the streak, or made it longer." |

#### Scenario: a streak's sign
- **GIVEN** PlayerNineteen's longest streak is 15 and they have 1,204 plays
- **WHEN** a visitor opens the streak's board
- **THEN** PlayerNineteen's row reads "1,204+" and "≈ 15"

### Requirement: NUMBERS-013 How It's Counted explains every number and board
`/Leaderboards/HowItsCounted`, a page of the PIU Scores Leaderboards, MUST show the three signs with an example of
each: the viewer's own PUMBILITY, Arrows Pressed and estimate of steps when they have all three, and "16,420",
"245,300+" and "≈ 131,000" for anyone else. Then "Each Number" MUST list every board and number of the mix in view,
under "Exact", "At least" and "About", with what it counts, since when, and what it misses. Since MUST read as the
table says, its dates written out the way the page's language does (see LANG-010). On Phoenix the plays' line MUST read,
for what it misses, "Plays beyond your last 50 when you import, walk-offs, and scores PIUGAME gives no date for.".

| What is counted from | Since, on a mix with an official site | Since, on Rise and Rise Arcade |
|---|---|---|
| records | "The start" | "The start" |
| weekly entries | "13 July 2026", on Phoenix "June 2024" | "29 November 2026" |
| Daily Step entries | "13 July 2026" | "29 November 2026" |
| plays, the streak included | "30 July 2026" | "You started" |
| judgments | "17 July 2026" | "You started" |

#### Scenario: a visitor on Phoenix 2
- **GIVEN** a visitor's mix in view is Phoenix 2
- **WHEN** they open `/Leaderboards/HowItsCounted`
- **THEN** Arrows Pressed is under "At least", since "17 July 2026", missing "Plays that came without judgments."

#### Scenario: a date in Korean
- **GIVEN** a visitor reads the site in Korean, with Phoenix 2 in view
- **WHEN** they open `/Leaderboards/HowItsCounted`
- **THEN** the plays are counted since "2026년 7월 30일"

### Requirement: NUMBERS-014 How It's Counted tells you what is missing of yours
A signed-in viewer with a play on the mix in view MUST find "Your Play History" on How It's Counted: how many plays of
theirs are counted and since when, how many of those came with judgments and how many without, and what would keep
more of them, as the table says. A viewer with no play there MUST find only the table's first line, and a visitor who
isn't signed in MUST NOT see the section.

| Mix | It says | And |
|---|---|---|
| with an official site | "Import at least once every 50 plays. PIUGAME only lists your last 50, so older ones are gone by the next import." with a link to Import Scores | "{n} of your imports arrived with all 50 plays new, so a few plays before them are probably missing.", "before it" when it was just one, when any did: an import that kept 50 or more judged plays of theirs made on or after 2026-07-17 |
| Rise, Rise Arcade | "Keep the PIU Scores Watcher open while you play. It sends every play with its judgments." with a link to Community Tools | "Scores you type or upload count on every board, but they bring no plays, so they add nothing here." |

#### Scenario: a full import
- **GIVEN** PlayerTwenty has made 14 imports on Phoenix 2, and two of them each kept 50 new judged plays
- **WHEN** they open `/Leaderboards/HowItsCounted`
- **THEN** it says "2 of your imports arrived with all 50 plays new, so a few plays before them are probably missing."

### Requirement: NUMBERS-015 The charts and the day a player's page names
With a player's numbers (see NUMBERS-008) PIU Scores MUST keep the facts the table gives for the mix, each naming its
chart, or its day. A fact with nothing to name MUST NOT be kept, and a fact MUST NOT have a board of its own. A tie
the table doesn't settle goes to the later one.

| Fact | On | What it names | Its figure |
|---|---|---|---|
| Most Played Chart | every mix | the chart with the most plays | how many |
| Rarest Pass | Phoenix, Phoenix 2 | of the charts they have passed, the one the fewest public players have, the higher level on a tie | how many have, the player counted in |
| Best Chart Placement | Rise | of their passes, the chart they place best on among public players' records, the one with more players on a tie, then the higher level | the place, and of how many |
| Pad and Keyboard | Rise Arcade | the chart where their record is furthest above their own Phoenix 2 record, a broken one included; a broken record of theirs is never above a pass | the points |
| Closest Call | every mix | the record that is a pass and fewest points short of the next letter grade (see PSCALC-002) | the points, and the grade |
| Biggest Jump | every mix | the play that beat the best pass they had before it by the most points | the points |
| Biggest Day | every mix | the day with the most plays, days running as in NUMBERS-002 | how many |

#### Scenario: a near miss
- **GIVEN** PlayerTwentyOne's Phoenix 2 records include a passing 984,698 on Hi Bi D22, and no other is as close under a grade
- **WHEN** their numbers are worked out
- **THEN** their Closest Call is Hi Bi D22, 302 short of SS+
