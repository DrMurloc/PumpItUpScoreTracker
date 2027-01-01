---
prefix: Y26BADGE
---
# The 2026 recap's badges - forty-three habits, what each measures and what earns it

## Purpose

A badge of the 2026 recap names a habit of a player's, such as Goes Down Swinging or Sir, We're Closing: how they hit,
when they play, what they play next, what they pick, and who they play with. There are 43. Each is measured on the
player's own plays of the year, each has a minimum of its own, and nobody has to play much to earn one. A player's
type rests on their badges (see Y26TYPE-002), and their card is backed up by them (see Y26-013). Elsewhere on the site
a badge is a skill a chart asks for; here it's always a habit of a player's. This spec says what each badge measures,
the least it takes to measure it, and where its bar is. What counts as a play, a dated play, a session and a second
account is the recaps spec's (see DECK-002, DECK-003, DECK-010).

## Requirements

### Requirement: Y26BADGE-001 A badge is a measure, a minimum and a bar
A badge MUST be measured over the player's plays on Phoenix 2 in the time the 2026 recap covers (see DECK-001), unless
its rule says otherwise, and MUST be earned when its measure reaches its bar, the bar itself included. With less than
the minimum its rule gives, there MUST be no measure and no badge. Co-ops, fails and stopped runs MUST count as plays
unless a rule leaves them out. Badges MUST be decided anew each time the recap is worked out, so one earned in
September can be gone in December.

#### Scenario: exactly at the bar
- **GIVEN** 25 of PlayerOne's 50 dated plays are songs new in Phoenix 2
- **WHEN** their recap is worked out
- **THEN** they have New Song Smell

#### Scenario: one play short
- **GIVEN** all 49 of PlayerTwo's dated plays are songs new in Phoenix 2
- **WHEN** their recap is worked out
- **THEN** they don't have New Song Smell

### Requirement: Y26BADGE-002 How a run that isn't a pass ended
Every play that isn't a pass MUST be what the table says, read from what ended it (see HISTORY-007), and a fail MUST
be a lost run or a walk-off. A co-op MUST always be a lost run, because the site can't say what ended it.

| It is | When |
|---|---|
| a run stopped on purpose | it was cut short with 50 Misses or fewer while its lifebar couldn't have run out, so a Stage Pass command ended it |
| a walk-off | it was cut short with 51 Misses or more, in all and not in a row |
| a lost run | any other: it reached its last note broken, or the lifebar ran out |

#### Scenario: a stop isn't a fail
- **GIVEN** PlayerThree's run on Slam S18 ended on its first Great, with 412 Perfects and no Miss
- **WHEN** their fails are counted
- **THEN** it isn't one: they stopped it on purpose

### Requirement: Y26BADGE-003 Hard first passes
A first pass MUST be the player's first pass of a chart on Phoenix 2, whether or not they had passed it on Phoenix. A
player's hard first passes MUST be picked for singles and for doubles apart, among the first passes at level 10 and up
that came with a judgment for every note: from the highest level down, whole levels at a time, until a third of them
are in. A type with fewer than nine of those first passes MUST be left out.

#### Scenario: from the top down
- **GIVEN** PlayerFour's judged first passes on singles are two at S20, three at S19 and seven at S18
- **WHEN** their hard first passes are picked
- **THEN** they are the five at S20 and S19

#### Scenario: passed before, on Phoenix
- **GIVEN** PlayerFour passed Napalm S19 on Phoenix in 2024 and passes it on Phoenix 2 for the first time in August 2026
- **WHEN** their first passes are read
- **THEN** the pass in August is one of them

### Requirement: Y26BADGE-004 What other people do on the same chart
Where a badge compares a run with other people's, other people's MUST be the average over everybody else's runs of the
same kind on the same chart, with the average of everybody else's runs of that kind at the chart's type and level
counted in as four more runs. The player's own runs and those of second accounts (see DECK-010) MUST be left out of
both. A run MUST be left out of the comparison, and MUST NOT be compared with zero, when nobody else has one of its
kind at its type and level.

#### Scenario: a chart few have passed
- **GIVEN** one other player's hard first pass on a D24 scored 912,000, and everybody else's on D24s average 940,000
- **WHEN** PlayerFive's hard first pass on it is compared
- **THEN** other people's average is 934,400

#### Scenario: nobody to compare with
- **GIVEN** PlayerFive is the only one with a hard first pass at D27
- **WHEN** their hard first passes are compared
- **THEN** that one is left out of every comparison

### Requirement: Y26BADGE-005 The marks a player's misses leave
The three badges in the table MUST be measured over the player's hard first passes together, ten at least. Other
people's number of a judgment on a run MUST be their share of its notes (see Y26BADGE-004) times the notes of the
player's own run, added up over those passes. For Pump Mashter one MUST be added to every number before dividing, so
that a zero can't break it. A slip is a note that wasn't a Perfect.

| Badge | What's measured | Earned at |
|---|---|---|
| Pump Mashter | the player's Bads divided by other people's, and that divided by the player's Misses divided by other people's | 1.5 or more, and no fewer Bads than other people |
| Left It on Read | the share of the player's slips that were Misses, less other people's share | 7 percentage points or more |
| It's Called Great for a Reason | the share of the player's slips that were Greats, less other people's share | 8 percentage points or more |

#### Scenario: a masher
- **GIVEN** over 14 hard first passes PlayerSix has 209 Bads where other people would have 139, and 111 Misses where they would have 139
- **WHEN** their recap is worked out
- **THEN** the measure is 1.5 divided by 0.8, and they have Pump Mashter

### Requirement: Y26BADGE-006 First passes that land above or below other people's
Sightread or Secret Practice? and Rough Game, Good Time MUST be measured over ten hard first passes or more: the
player's score less other people's average on the chart (see Y26BADGE-004), averaged, and then how many of the 60
players nearest their competitive level (see RATING-008), among those with ten hard first passes too, average lower.

| Badge | Earned when |
|---|---|
| Sightread or Secret Practice? | 54 or more of the 60 are below them |
| Rough Game, Good Time | 6 or fewer of the 60 are below them |

#### Scenario: cleaner than their level
- **GIVEN** PlayerSeven's hard first passes average 18,000 points above other people's, more than 55 of the 60 players nearest their level
- **WHEN** their recap is worked out
- **THEN** they have Sightread or Secret Practice?

### Requirement: Y26BADGE-007 Goes Down Swinging: a lost run fought to its end
Goes Down Swinging MUST be measured over the player's lost runs on singles and doubles at level 10 and up that came
with 100 judgments or more, ten at least. For each run it takes the Goods and Bads for every Miss, one added to both
sides, divided by other people's on lost runs that ended the same way, finished or cut short (see Y26BADGE-004); the
runs MUST be averaged as multipliers, so that four times and a quarter come to once. It MUST be earned at 2 times or
more.

#### Scenario: twice the fight
- **GIVEN** PlayerEight's 18 lost runs show 2.5 times other people's Goods and Bads for every Miss
- **WHEN** their recap is worked out
- **THEN** they have Goes Down Swinging

### Requirement: Y26BADGE-008 How runs end, since August 20
The three badges in the table MUST be measured over the plays with judgments made from 00:00 UTC on 20 August 2026 on,
on every chart. A play with a score that is the same as an earlier one of the player's, in chart, score and judgments,
MUST be left out here and in Y26BADGE-005 to Y26BADGE-007.

| Badge | What's measured | Least to judge it | Earned at |
|---|---|---|---|
| Eyes Bigger Than Your Feet | the share of plays that are fails, runs stopped on purpose left out of both | 40 plays, stopped runs included | half or more |
| If at First You Don't SSS | the share of plays they stopped on purpose | 40 plays | 5% or more, and five runs or more |
| Exit, Stage Break | the share of fails that were walk-offs | 10 fails | a quarter or more |

#### Scenario: stops count toward the forty
- **GIVEN** since August 20 PlayerNine has 40 plays: 10 stopped on purpose, 15 fails and 15 passes
- **WHEN** their recap is worked out
- **THEN** they have Eyes Bigger Than Your Feet, with 15 of 30, and If at First You Don't SSS

### Requirement: Y26BADGE-009 A player's own day
A player's day (see DECK-003) MUST start in the middle of their quietest hours and not at midnight: the middle of the
longest stretch of the clock that holds no more than 2% of their dated plays, every session weighing the same, over
Phoenix 2 and, from their first dated play there on, Phoenix. That moment MUST read 06:00 on the player's own clock,
which gives each day its date and weekday. The clock MUST be the one nearest the time of the country on their account,
and without a country one at most 13 and a half hours ahead of UTC. For a player without a dated play on Phoenix 2 it
MUST go by those on Phoenix, and without one there either by those on Rise; with none at all, a day is the date in UTC.
For a badge, a day MUST count as played when a session began on it.

#### Scenario: a song after midnight
- **GIVEN** PlayerTen plays between 19:00 and 02:00 by their own clock, and never in the morning
- **WHEN** they begin a session at 00:30 on a Saturday night
- **THEN** it counts for Saturday

### Requirement: Y26BADGE-010 Which days they play
The three badges in the table MUST go by the player's own days (see Y26BADGE-009), from their first dated play on
Phoenix 2 to their last import, or their last play when that's later, and never past the time the recap covers. Days
played on Phoenix in that time MUST count too. A play on Phoenix 2 dated before Phoenix 2 opened, on 9 July 2026, MUST
count for no day. {Name} is the player's name.

| Badge | What's measured | Least to judge it | Earned at |
|---|---|---|---|
| Do You Work Here? | the days played, out of all days | 8 days played, over 28 days | half or more |
| Can't, It's Thursday | the share of the days played that fall on their two most common weekdays | 10 days played, over 42 days | two thirds or more, on set weekdays (see Y26BADGE-011) |
| A Wild {Name} Appeared | the days played a week, and the days from one to the next | 5 days played, over 56 days | one day a week or less, the shortest wait 3 days or less, the longest 14 or more, and no set weekdays |

#### Scenario: every other day
- **GIVEN** PlayerEleven began a session on 58 of the 116 days from their first dated play to their last import
- **WHEN** their recap is worked out
- **THEN** they have Do You Work Here?

### Requirement: Y26BADGE-011 When somebody's weekdays are set
A player's weekdays MUST count as set when two of them hold two thirds of the days played or more and chance rarely
does the same. To find out, the days of each week, Monday to Sunday, are dealt out to weekdays at random, every week
keeping its number of days: in fewer than 5 of 100 such deals may the days come out as lopsided as the player's or
more. Lopsided MUST be measured over all seven weekdays together: for each weekday played, its days times the natural
logarithm of its days over a seventh of all days, added up. The deals MUST be 400, or their outcome worked out
exactly, and the same days MUST give the same answer every time.

#### Scenario: the same answer tomorrow
- **GIVEN** PlayerTwelve's 14 days played come out as set weekdays when they're worked out on Monday
- **WHEN** they're worked out again on Tuesday from the same 14 days
- **THEN** their weekdays are still set

### Requirement: Y26BADGE-012 How long their sessions run
Just One Credit and Sir, We're Closing MUST be measured over ten sessions or more: the length of the one in the middle
when they stand in order of length, or halfway between the two in the middle. A session's length MUST be the time from
its first song to its last, breaks of more than two hours left out, plus two minutes.

| Badge | Earned at |
|---|---|
| Just One Credit | 60 minutes or less |
| Sir, We're Closing | 180 minutes or more |

#### Scenario: a dinner break
- **GIVEN** the first and last songs of PlayerThirteen's session are five hours apart, with one break of two and a half hours
- **WHEN** its length is taken
- **THEN** it is 2 h 32 min

### Requirement: Y26BADGE-013 A session seen whole
A session MUST count as whole when PIU Scores saw it from its first song to its last: all of it lies within the 45
latest plays with judgments before an import, or before several whose stretches touch, and 80% or more of its own
plays came with judgments. The badges that ask what came next, and what came first, MUST use whole sessions where
their rule says so.

#### Scenario: an import two weeks late
- **GIVEN** PlayerFourteen imports after three sessions of 30 plays each, all with judgments
- **WHEN** their sessions are read
- **THEN** the last session is whole
- **AND** the first is not

### Requirement: Y26BADGE-014 How a session begins
The two badges in the table MUST be measured as it says. A session's middle level is the level half of its songs are
at or above and half at or below, its first song included.

| Badge | What's measured | Least to judge it | Earned at |
|---|---|---|---|
| Stretch First | how many levels the first song of a session sits below the session's middle level, averaged over the sessions; a co-op's level is its number of players | six sessions of five dated songs or more, whole or not, and 50 plays | 4 levels or more |
| The National Anthem | the share of sessions the same song opens, all its charts and cuts counting as one song, for the song that opens the most | eight whole sessions of four songs or more | a fifth or more, and three sessions or more |

#### Scenario: any chart of the song
- **GIVEN** PlayerFifteen's 15 whole sessions of four songs or more opened nine times with Hyperion: its S14, its D18 and its Short Cut
- **WHEN** their recap is worked out
- **THEN** they have The National Anthem, for Hyperion

### Requirement: Y26BADGE-015 What they play next
The five badges in the table MUST be measured as it says. A next song is the one played after it in the same session,
so a session's last song has none and is left out.

| Badge | What's measured | Least to judge it | Earned at |
|---|---|---|---|
| Best Two Out of Three | in whole sessions, how often the next song after a lost run is the same chart | 10 lost runs with a next song, and 50 plays | a third or more |
| That One Didn't Count | in whole sessions, how often the next song after a pass is the same chart | 30 passes with a next song, and 50 plays | 10% or more |
| The Usual, Please | the share of plays in whole sessions on a chart they had a dated pass on from an earlier session | 50 plays in whole sessions | 40% or more |
| No Second Dates | the share of plays in whole sessions that were their first of the chart on Phoenix 2, a play without a date from before it counting as an earlier one | 50 plays in whole sessions | 90% or more |
| This Isn't Over | of the singles and doubles that beat them, the share they played again in a later session, passed or not. A chart beat them when they failed it in a session, or stopped it on purpose, and still hadn't passed it when the session ended; each counts once, from the first such session, and those from their last three sessions are left out | 15 such charts, and 50 plays | half or more |

#### Scenario: the last song of the night
- **GIVEN** PlayerSixteen's whole session ends with a lost run on Gargoyle D20
- **WHEN** Best Two Out of Three is measured
- **THEN** that run is left out

#### Scenario: a grudge from the last session
- **GIVEN** PlayerSixteen first lost to Conflict D18 in the last session they played
- **WHEN** This Isn't Over is measured
- **THEN** that chart is not among those that beat them

### Requirement: Y26BADGE-016 What they pick, as a share of their plays
The nine badges in the table MUST be measured as the share of the player's plays it gives. A song MUST be as old as
its oldest chart on Phoenix 2 (see VERSION-002), a Short Cut or a Full Song being a song of its own here, and a song
that Rise had first MUST NOT count as new in Phoenix 2. The charts that carry a title MUST be those a Phoenix 2 title
asks for by name: the skill tracks' charts and the boss breakers' (see TITLE-002).

| Badge | The share that were | Of | Least to judge it | Earned at |
|---|---|---|---|---|
| New Song Smell | songs new in Phoenix 2 | dated plays | 50 | half or more |
| BanYa Raised You Right | songs from before Fiesta | dated plays | 50 | 12% or more |
| Will Dance for Titles | charts that carry a title | dated plays | 50 | 10% or more |
| Main Dancer | songs in the K-Pop channel (see CHANNEL-001) | dated plays | 50 | 20% or more |
| Places to Be | Short Cuts | dated plays | 50 | 7% or more |
| Are We There Yet? | Full Songs or Remixes | dated plays | 50 | 5% or more |
| What's the Other Pad For? | singles | singles and doubles, dated or not, walk-offs left out | 50 | 95% or more |
| I Paid for the Whole Stage | doubles | singles and doubles, dated or not, walk-offs left out | 50 | 80% or more |
| Who's Got Player 2? | co-ops | every play, dated or not, walk-offs left out | 50 | 8% or more, in three sessions or more, a co-op without a date counting the day it was saved as its session |

#### Scenario: a player without dates
- **GIVEN** PlayerSeventeen uploaded 540 plays from a spreadsheet, 530 of them singles and none a co-op, and has never imported
- **WHEN** their recap is worked out
- **THEN** they have What's the Other Pad For?
- **AND** none of the six badges measured on dated plays

### Requirement: Y26BADGE-017 How the charts of one session sit together
The two badges in the table MUST be measured on dated plays of singles and doubles, walk-offs left out, each chart
once a session, and averaged over the sessions that are big enough, each weighing as much as it has charts.

| Badge | What's measured | Least to judge it | Earned at |
|---|---|---|---|
| One Folder at a Time | how often two different charts taken from one session are from the same folder (see CATALOG-008) | three sessions of six different charts or more, and 50 plays | a quarter or more |
| The Whole Buffet | how many levels apart two different singles taken from one session are, or two different doubles, never a single and a double | three sessions with four different singles or four different doubles, and 50 plays | 2.9 levels or more |

#### Scenario: one folder all night
- **GIVEN** each of PlayerEighteen's three sessions holds six different charts, five of them S16
- **WHEN** their recap is worked out
- **THEN** two charts taken from a session are both S16 in 10 of 15 pairs, and they have One Folder at a Time

### Requirement: Y26BADGE-018 What could have raised their PUMBILITY
But Does It Count? and PUMBILITY? Never Heard of Her MUST be measured from the moment the player holds 50 passed
singles and doubles at level 10 or higher, over their plays from then on, 50 at least, dated or not and walk-offs left
out. A play could have raised PUMBILITY when a Perfect Game on its chart would be worth more (see PMBCALC-001) than
the 50th best of the charts they held at that moment. The same worth isn't more, and a co-op or a chart below level 10
never could (see PMBCALC-004).

| Badge | Earned when |
|---|---|
| But Does It Count? | 95% or more could have |
| PUMBILITY? Never Heard of Her | half or more couldn't have |

#### Scenario: co-ops for fun
- **GIVEN** since holding 50 passes PlayerNineteen has made 60 plays, 35 of them co-ops
- **WHEN** their recap is worked out
- **THEN** they have PUMBILITY? Never Heard of Her

### Requirement: Y26BADGE-019 The charts others leave alone
The two badges in the table MUST be measured over the different singles and doubles the player has played, passed or
not, each once. The half of a folder the world plays least MUST be read from each chart's average place on the
official popularity rankings of the finished weeks (see POPULAR-005), songs new in Phoenix 2 left out of the charts
and of the folders; the middle chart of an odd folder is in that half, and a chart without a place counts as popular.
The Hardmode charts MUST be the week's as they stand when the recap is worked out (see HMLIST-001).

| Badge | What's measured | Least to judge it | Earned at |
|---|---|---|---|
| Before It Was Cool | on dated plays, the share from the half of their folder the world plays least | 30 such charts, and 50 plays | 37.5% or more, and not Easy Mode Is Right There |
| Easy Mode Is Right There | from 13:00 UTC on 15 September 2026 on, when Hardmode opened, the share of those at level 14 and up that are Hardmode charts, on plays dated or not, walk-offs left out | 30 such charts, and 50 plays | 10% or more, with the Hardmode switch on (see HARDMODE-014) |

#### Scenario: both would fit
- **GIVEN** 40% of PlayerTwenty's charts are from the less played half, and they hold Easy Mode Is Right There
- **WHEN** their recap is worked out
- **THEN** they don't have Before It Was Cool

### Requirement: Y26BADGE-020 Is It Monday Yet?: the Weekly Charts, week after week
Is It Monday Yet? MUST be earned, with 50 plays or more, in either of two ways. One is having played, passed or not,
one of that week's Phoenix 2 Weekly Charts (see WEEKLY-001) in half or more of the player's weeks, and in four or
more; a dated play is enough, an entry on the board isn't needed, and a walk-off doesn't count. The other is an entry
on the Phoenix 2 Daily Step (see DAILY-008) on five different days. A week MUST start on Monday at 05:00 UTC, and the
player's weeks MUST run from the first with a dated play, that of 20 July 2026 at the earliest, to the latest there
is, those without a play counting too. Weeks and days that begin after the time the recap covers MUST NOT count.

#### Scenario: weeks away count
- **GIVEN** PlayerTwentyOne's first dated play was 16 weeks ago; they played a weekly chart in seven of those weeks, and have no Daily Step entry
- **WHEN** their recap is worked out
- **THEN** they don't have Is It Monday Yet?

### Requirement: Y26BADGE-021 Fan Club President: one artist, over and over
Fan Club President MUST be measured as how many times bigger one song artist's share of the player's charts is than
their share of everybody's, for the artist where that is most: dated plays, each chart once a session, and for
everybody those of every player with 50 plays or more in one pile, the player included. An artist nobody in that pile
has played MUST NOT be compared. Who made a song MUST be what PQL-026 says: the different spellings of a name are one
artist, and a song by two artists counts for both. It takes 15 such plays, three songs and five sessions of the
artist, and 50 plays in all, and MUST be earned at 4 times or more.

#### Scenario: a song by two artists
- **GIVEN** PlayerTwentyTwo plays Versailles, a song by HyuN and MIIM, in six sessions
- **WHEN** their artists are counted
- **THEN** it counts for HyuN and for MIIM

### Requirement: Y26BADGE-022 Playing together
Two people MUST count as having played together each time both finished the same song at most one second apart, on
dated plays on Phoenix 2 from official imports, on the same chart or on two different ones. Somebody finishes a song
once in a second: of several plays of it in one, the first MUST count. What a recap says about it MUST read "together"
and MUST NOT say that they stood side by side, because two players matched online leave the same trace.

| Badge | What's measured | Least to judge it | Earned at |
|---|---|---|---|
| Everybody's Player Two | how many people they've played together with three times or more | 50 dated plays | five or more |
| Joined at the Bar | the share of their dated plays together with the one person they share most with, three at least, to a tenth of a percent | 50 dated plays | 20% or more |

#### Scenario: two charts of one song
- **GIVEN** PlayerTwentyThree finishes Do the Dance S8 at 20:14:05 UTC, and PlayerTwentyFour Do the Dance D18 at 20:14:06
- **WHEN** their recaps are worked out
- **THEN** they have played together once

### Requirement: Y26BADGE-023 Feet against hands
Feet First and Look, No Feet! MUST be measured over the charts the player has passed both ways, in any year: on a pad,
on Phoenix or Phoenix 2, and on a keyboard, on Rise or Rise Arcade. Each chart sets their better score of the two pad
mixes against their better score of the two keyboard ones, and the higher wins it; a tie is nobody's. It takes five
such charts and no other plays. No other badge MUST count anything played on Rise or Rise Arcade.

| Badge | Earned when |
|---|---|
| Feet First | the feet win more charts than the hands |
| Look, No Feet! | the hands win more charts than the feet |

#### Scenario: as many each
- **GIVEN** of PlayerTwentyFive's nine charts played both ways the feet win four, the hands win four and one is a tie
- **WHEN** their recap is worked out
- **THEN** they have neither badge

### Requirement: Y26BADGE-024 None of the Above
None of the Above MUST be earned by a player with 50 plays or more who holds no other badge, Feet First and Look, No
Feet! not looked at.

#### Scenario: hands and nothing else
- **GIVEN** PlayerTwentySix has 80 plays, holds Look, No Feet! and no other badge
- **WHEN** their recap is worked out
- **THEN** they have None of the Above too

### Requirement: Y26BADGE-025 The number a badge is told with
Where a badge backs something up, it MUST be told with its measure in the player's own numbers, over the plays its
rule counts, except as the table says. A share MUST be rounded to a whole percent on screen. The badges of
Y26BADGE-016 on dated plays, both of Y26BADGE-019, Best Two Out of Three and That One Didn't Count MUST add what most
people do: the share of the player in the middle among those with 30 such plays or more, and "hardly any" when it's
under 1%. A share of dated plays MUST say so when fewer than 70% of the player's plays have a date.

| Badge | It's told with |
|---|---|
| Rough Game, Good Time | the letter grade of the middle score among their first passes on singles and doubles no more than two levels below their competitive level for the type (see RATING-008) |
| If at First You Don't SSS | how many runs they stopped, and the grade they stopped for most often (see HISTORY-007), or "the goal" when that was a plate or none is known |
| A Wild {Name} Appeared | the longest wait between two days played |
| Just One Credit, Sir, We're Closing | the length of the middle session, with the songs in the middle one for the first and the longest session for the second |
| No Second Dates | the share of all their plays that were the first of a chart they hadn't passed on Phoenix either |
| One Folder at a Time | the folder they've played most different charts of, and how many of how many |
| The Whole Buffet | the lowest and the highest level of one type in the session where those were furthest apart, of two alike the one that went higher |
| What's the Other Pad For?, I Paid for the Whole Stage | how many plays were of the other kind, or that not one was |
| Is It Monday Yet? | the weeks with a weekly chart out of their weeks, and no number at all when those are fewer than half |

#### Scenario: most people
- **GIVEN** 42 of PlayerTwentySeven's 120 dated plays, all their plays, are K-Pop, and the player in the middle plays 12%
- **WHEN** their type is told
- **THEN** it reads "42 of 120 plays were K-Pop, 35%. Most people: 12%."
