---
prefix: Y26FEAT
---
# The 2026 recap's achievements - forty-three things to have done, and what each takes

## Purpose

An achievement of the 2026 recap is something a player did, once, that is worth telling: a pass after eleven fails, a
Perfect Game at the same second as somebody else's, a whole folder passed. There are 43, some held by most players and
some by a handful, and nearly all of them name the chart, the number or the day they were earned with. They back up a
player's card (see Y26-013) and fill a door of More from your year (see Y26-016). This spec says what each one takes,
and which of several is the one that's told. What counts as a play, a dated play and a session is the recaps spec's
(see DECK-002, DECK-003); fails, stopped runs and walk-offs are the badges' (see Y26BADGE-002).

## Requirements

### Requirement: Y26FEAT-001 What an achievement is earned with
An achievement MUST be earned with any play or record of the player's on Phoenix 2 in the time the 2026 recap covers,
dated or not, co-ops included, unless its rule says otherwise. Where a rule counts the charts or songs there are, those
added to Phoenix 2 after that time MUST NOT be among them. Walk-offs MUST count as fails, and a run stopped on purpose
as neither a fail nor a pass. "Others" are everybody else with a play on Phoenix 2, second accounts left out (see
DECK-010). Where several charts, sessions or days fit, the achievement MUST be told with the one its table gives, then
with the one at the higher level, then with the earlier one. One with "-" there names nothing.

#### Scenario: a tie
- **GIVEN** PlayerOne passed two charts after nine fails each, Papasito (feat. KuTiNA) D16 in August and Skybound D22 in October
- **WHEN** And Stay Down is told
- **THEN** it names Skybound D22

#### Scenario: new charts in January
- **GIVEN** PlayerOne passed all 23 charts of a folder in 2026, and a version of 7 January 2027 adds two to it
- **WHEN** their recap is worked out on 8 January
- **THEN** they still have You Know Pump It Up Doesn't Do Lamps, Right?

### Requirement: Y26FEAT-002 An achievement can be lost to somebody else
Achievements MUST be decided anew each time the recap is worked out. One that rests on what others have done MUST go
when it isn't true any more, until the recap is final (see DECK-008).

#### Scenario: a community catches up
- **GIVEN** PlayerTwo has The Last Stand for a D21 only they had passed in Example Crew
- **WHEN** another member of Example Crew passes it, and PlayerTwo's recap is worked out again
- **THEN** PlayerTwo doesn't have The Last Stand for that chart

### Requirement: Y26FEAT-003 Coming back to a chart that won
These MUST be earned as the table says.

| Achievement | What it takes | Told with |
|---|---|---|
| And Stay Down | one fail or more on a chart before the first pass of it | the most fails |
| Round Eleven | ten fails or more on a chart before the first pass of it | the most fails |
| I'll Be Back | the first pass of a chart 30 days or more after the first fail on it, to a tenth of a day, both dated and the pass with judgments | the longest wait |
| Okay, Now I Can Go Home | the last play of a session was the first pass of a chart they had failed in that same session, on dated plays, the pass with judgments | the most fails that session, then the earlier session |
| The Long Way to a Million | the first Perfect Game on a chart came on the fifth play of it or later, every play of it counting, walk-offs and stopped runs too | the most tries, then the earlier one |

#### Scenario: stops don't count as fails
- **GIVEN** PlayerThree stopped twelve runs on Slam S18 on purpose and failed it once, then passed it
- **WHEN** their recap is worked out
- **THEN** they have And Stay Down, with one fail
- **AND** not Round Eleven

### Requirement: Y26FEAT-004 Scores, plates and grades
These MUST be earned as the table says, the grades and plates read as Phoenix 2 gives them (see PSCALC-002,
PSCALC-004).

| Achievement | What it takes | Told with |
|---|---|---|
| A Cool Million | a pass with 1,000,000 | the highest level, a co-op only when there is no single or double |
| One. Single. Great. | a single or double passed with one Great and every other note Perfect, with judgments | the highest level |
| Any Day Now | a single or double whose best score is 995,000 to 999,999, played five times or more, however those plays ended | the most plays, then the better score |
| Taco Cat | a pass with a six-digit score that reads the same backward | the highest score |
| How Low Can You Go? | a pass with 100,000 to 499,999, which is an F | the lowest score |
| No Arrow Left Behind | a pass with ten Bads or more and no Miss, with judgments | the most Bads |
| Dinner for Eight | all eight plates, each earned on some pass, one they have beaten since counting too | - |
| The Full Report Card | all 16 letter grades, F to SSS+, each earned on some pass, beaten since or not | - |

#### Scenario: a plate they no longer hold
- **GIVEN** PlayerFour earned a Rough Game on a D20 in July and an Extreme Game on it in October, and holds the other seven plates
- **WHEN** their recap is worked out
- **THEN** they have Dinner for Eight

#### Scenario: a typing mistake isn't a low pass
- **GIVEN** PlayerFour's only pass under 500,000 is a typed 990
- **WHEN** their recap is worked out
- **THEN** they don't have How Low Can You Go?

### Requirement: Y26FEAT-005 Against the odds
These MUST be earned as the table says, on plays with judgments.

| Achievement | What it takes | Told with |
|---|---|---|
| Ten Notes From Home | the lifebar ran out on a single or double with ten notes or fewer to go, on a run with 8 Misses and Bads or more together | the fewest notes left, then the earlier run |
| How Is That a Pass? | a pass with five Misses or more on a single or double at level 10 and up, when 10 or fewer of the 100 most similar runs by others were passes (see Y26FEAT-006); only the 1,000 such passes with the most Misses are looked at | the fewest passes among the 100 |
| What's Everyone Complaining About? | a single or double passed on the first try, when a third or fewer of the others did, ten others or more; a walk-off and a stopped run on a first try count as not passing | the smallest share of the others |
| First Through the Wall | the first pass by anybody here of a chart that three or more others had failed before it, a dated one; when the first pass here has no date or no judgments, nobody gets that chart | the most who had failed it, then the earlier pass |

#### Scenario: a wall with no witness
- **GIVEN** five players failed a D26, and the first pass of it here was typed in
- **WHEN** PlayerFive passes it a week later, imported with judgments
- **THEN** nobody has First Through the Wall for that chart

### Requirement: Y26FEAT-006 How similar two runs are
For How Is That a Pass? the 100 most similar runs MUST be the nearest among the finished runs, passed or broken, that
others made on singles and doubles at level 10 and up with a judgment for every note, both types together. A run that
is the same as an earlier one of the same player's (see Y26BADGE-008) MUST count once. How far apart two runs are MUST
be the square root of the added squares of the four differences in the table, so that one level weighs as much as 16%
more notes, 16% more Misses or 42% more Bads.

| Difference in | Measured as |
|---|---|
| level | the levels |
| length | the natural logarithm of the notes, divided by 0.15 |
| Misses | the natural logarithm of the Misses plus one over the notes, divided by 0.15 |
| Bads | the natural logarithm of the Bads plus three over the notes, divided by 0.35 |

#### Scenario: your own runs aren't others'
- **GIVEN** PlayerSix has forty broken runs on Acquire S21, then a pass with 31 Misses
- **WHEN** the 100 most similar runs to that pass are taken
- **THEN** none of PlayerSix's forty is among them

### Requirement: Y26FEAT-007 Everything of something
These MUST be earned as the table says. A folder MUST have five charts or more to count, singles and doubles only (see
CATALOG-008). Titles MUST be those held when the recap is worked out, one from after the time it covers included.

| Achievement | What it takes | Told with |
|---|---|---|
| Full Discography | every song by one artist with four songs or more in the game played at least once, passed or not, on dated plays when they have any, with 50 plays or more in all. A cut is the same song, a song by several artists counts for each, the spellings of a name are one artist, and a song the catalog has no artist for counts for the one who made it | the artist with the most songs, then the first by name |
| The Whole Song and Dance | every chart of a song that has six or more passed, co-ops included, a cut being a song of its own | the most charts, then the first by name |
| Completionist | 90% or more of a folder passed | the fullest folder, then the bigger one |
| You Know Pump It Up Doesn't Do Lamps, Right? | a whole folder passed | the biggest folder |
| Clearly Has Friends | more than 10% of the co-ops for two passed | - |
| Friendship Is Magic | more than half of the co-ops for two passed | - |
| Title Hunter | a quarter or more of the mix's titles held (see TITLE-001) | - |
| Seriously, Leave Some Titles for the Rest of Us | more than half of the mix's titles held | - |
| Special Snowflake | a title that fewer than 1% of the players with any Phoenix 2 title hold, themself counted in | the rarest title, then the first by name |

#### Scenario: a small folder
- **GIVEN** PlayerSeven has passed all three charts of a folder that has three
- **WHEN** their recap is worked out
- **THEN** that folder earns them neither Completionist nor You Know Pump It Up Doesn't Do Lamps, Right?

### Requirement: Y26FEAT-008 Charts that speak for themselves
These MUST be earned as the table says. The bracket walls MUST be the singles from S21 up where PIU Center marks 70%
or more of the sections as brackets (see PIUC-010).

| Achievement | What it takes | Told with |
|---|---|---|
| What Are You Doing Up Here? | the hardest pass is three levels or more above the fifth hardest, singles and doubles apart, with 20 passes or more of that type | the type with the bigger gap, and there the hardest pass with the best score |
| Now You Can Play the Game | a double at D27 or higher passed | the highest level |
| Grand Mashter | on more than a quarter of all singles from S24 up, a record that is a pass under 950,000, so AA+ or lower | - |
| Big Feet or Injured Back? | SSS+, so 995,000 or more, on a bracket wall: Altale S21, Escape S21, Meteo5cience (GADGET mix) S21, Chobit Flavor S22, Rush-Hour S22, Darkside of The Mind S23, Galaxy Collapse S23, INVASION S23, Underworld ft. Skizzo (PIU Edit.) S23 or \* this game does not exist \* S24 | the highest score |
| Hand Holders | Canon D Co-op ×2 passed | - |
| I Played 1948 D29 and All I Got Was This Lousy Badge | any play of 1948 D29, however it ended | - |

#### Scenario: a grade raised since
- **GIVEN** PlayerEight held AA+ or lower on 12 of 47 singles from S24 up, and has raised one of the twelve to AAA
- **WHEN** their recap is worked out
- **THEN** they don't have Grand Mashter: eleven of 47 is under a quarter

### Requirement: Y26FEAT-009 One session to remember
These MUST be earned within one session, on dated plays.

| Achievement | What it takes | Told with |
|---|---|---|
| New Shoes? | five or more charts they had passed in an earlier session replayed, and the old best beaten on every one, by plays with judgments. An equal score or only failing it spoils it, and charts with a Perfect Game are left out | the most charts |
| Stairway to Heaven | six songs or more in a row, each exactly one level higher than the one before, passed or not, singles and doubles mixed; a co-op breaks the climb | the longest climb, then the earlier one |

#### Scenario: one old score stands
- **GIVEN** in one session PlayerNine beats their old best on eight charts and ties it on a ninth
- **WHEN** their recap is worked out
- **THEN** that session doesn't earn New Shoes?

### Requirement: Y26FEAT-010 In the same second
These MUST be earned on the same chart as somebody else, both having finished it at most one second apart (see
Y26BADGE-022), once being enough, whoever the other is.

| Achievement | What it takes | Told with |
|---|---|---|
| Twinsies | exactly the same score, under 1,000,000 | the highest level |
| Perfect Couple | a Perfect Game each, both with judgments | the highest level |

#### Scenario: two charts of one song
- **GIVEN** PlayerTen finishes Airplane S17 and PlayerEleven Airplane D18 in the same second, both with 987,120
- **WHEN** their recaps are worked out
- **THEN** neither has Twinsies for it

### Requirement: Y26FEAT-011 First in the world, for a week at least
Technically, Number One in the World MUST be earned with first place, ties included, on an official chart board as
DECK-011 reads them, in any finished week, also when the place is lost since. It MUST be told with the first place
DECK-011 picks.

#### Scenario: a place that's gone
- **GIVEN** PlayerTwelve shared first place on Witch Doctor S21 in September and is 14th there now
- **WHEN** their recap is worked out
- **THEN** they have Technically, Number One in the World

### Requirement: Y26FEAT-012 For the flag and the community
These MUST be earned as the table says. A community MUST be one players made themselves, never World or a country's
(see PLACE-001; a Private one: see Y26FLAG-005), and its people and a flag's are those with a play on Phoenix 2. Days
MUST be each player's own (see Y26BADGE-009), and a run MUST be days one after the other with a dated play by somebody
there. On a flag's days plays on Phoenix since 1 July 2026 MUST count too, also those of somebody who only plays
Phoenix, whose own days go by them. A play on Phoenix 2 dated before it opened (see Y26BADGE-010) MUST NOT count here.

| Achievement | What it takes | Told with |
|---|---|---|
| The Last Stand | the only one in their community to have passed a single or double that three or more others there have tried | the most who tried it |
| One Small Step | the first dated play on Phoenix 2 under their flag, passed or not, everybody who finished in that second sharing it. Nobody gets it when somebody else under the flag has a score without a date saved before it | that play |
| Full House | everybody under their flag, two or more, or everybody in their community, three or more, had a dated play on the same day | the first such day |
| Not on My Watch | the only one under their flag with a dated play that day, inside a run of 14 days or more, not its first or last day, at least four weeks ago, with three players or more under the flag | a day in the longest such run |
| Just Hold On (To All Fighters) | the only one in their community with a dated play on Phoenix 2 that day, inside a run of 30 days or more, not its first or last day, with three members or more | the latest such day in the longest run |

#### Scenario: holding the run together
- **GIVEN** somebody in Example Crew, a community of five, has had a play every day from 3 October to 20 November 2026, and on 9 November only PlayerThirteen did
- **WHEN** PlayerThirteen's recap is worked out
- **THEN** they have Just Hold On (To All Fighters)

#### Scenario: a flag held up from Phoenix
- **GIVEN** somebody under PlayerFourteen's flag, of five players, played on each of 20 days, but on the ninth only somebody who only plays Phoenix did, and on the eleventh only PlayerFourteen
- **WHEN** PlayerFourteen's recap is worked out five weeks later
- **THEN** they have Not on My Watch, for the eleventh, in a run of 20 days

#### Scenario: a country that isn't a community
- **GIVEN** PlayerFourteen is in the country community of Peru and in no other, and is the only one there who has passed a D25 that six others tried
- **WHEN** their recap is worked out
- **THEN** they don't have The Last Stand

### Requirement: Y26FEAT-013 One of One: a pair nobody else holds
One of One MUST be earned with two badges that nobody else holds together (see Y26BADGE-001), None of the Above, Feet
First and Look, No Feet! not looked at.

#### Scenario: a rare pair
- **GIVEN** PlayerFifteen is the only player who holds both Stretch First and Main Dancer
- **WHEN** their recap is worked out
- **THEN** they have One of One
