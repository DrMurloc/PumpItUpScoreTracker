---
prefix: CSTATS
---
# Chart Stats - a chart's difficulty, passes, scores, letters, plates and history

## Purpose

Chart Stats tells anyone looking at a chart, signed in or not, what the players PIU Scores tracks have done on it and
what has happened to it across mixes. On the chart page it is the plain-language sentences and the Pass Difficulty,
Score Difficulty and Plates chips in the hero, the Scores tracked and Pass rate the hero's fact tiles print, the Chart
Stats section's four graphs - Passes by competitive level, Scores by competitive level, Letter grades on this board
and Plates earned - and the levels the chart has held on every mix that carries it; in the chart details dialog it is
the `Stats` tab. This spec owns a chart's tracked scores and pass rate and a chart's life across mixes. Where the
chart page lays these out is the chart page's (see CPAGE-007, CPAGE-010, CPAGE-011, CPAGE-017), the description the
numbers feed is the SEO spec's (see SEO-006), and the tab's Played row is the official popularity spec's (see
POPULAR-017). The tier lists the sentences read are the community tier lists' (see CTIER-001), Difficulty By Letter is
the scoring levels spec's (see SCLVL-009), and the skill chips, the PUMBILITY top 50s by title and the similar charts
are their own specs' (see SKILLS-001, PRESENCE-001, SIMILAR-015). All of it reads the mix the chart is shown on.

## Requirements

### Requirement: CSTATS-001 A chart's tracked scores and pass rate
A chart's tracked scores on a mix MUST be every player's best on the chart on that mix (see BEST-001), public and
private players alike, and its passes MUST be the bests among them that carry a score and are not broken. Its pass
rate MUST be its passes over its tracked scores, 0 when it has none, written as a whole percent with a half rounding
to the even percent. The letter-grade records of a legacy mix MUST NOT be counted.

#### Scenario: a chart with one broken best
- **GIVEN** PlayerOne, PlayerTwo and PlayerThree hold bests on Baroque Virus D20 on Phoenix, PlayerThree's broken
- **WHEN** a visitor opens the chart's Phoenix page
- **THEN** the hero reads 3 Scores tracked and 67% Pass rate

#### Scenario: a half percent
- **GIVEN** a chart on Phoenix 2 has 200 tracked scores and 125 passes
- **WHEN** a visitor opens its Phoenix 2 page
- **THEN** the hero reads 62% Pass rate

### Requirement: CSTATS-002 Where a player's best sits by competitive level
Chart Stats MUST place each best at its player's competitive level on the mix (see RATING-008): the singles level on a
Single chart and the doubles level on every other chart, rounded to the nearest whole level with a half going to the
even level. A best whose player has no competitive level on the mix MUST be left out of everything read by level. The
two graphs read by level (see CSTATS-004, CSTATS-005) MUST also leave out every player whose level is 1.0 or below;
the sentences (see CSTATS-009, CSTATS-010) MUST NOT.

#### Scenario: a doubles chart
- **GIVEN** PlayerFour's singles level on Phoenix is 18.2 and their doubles level is 21.5, and they pass a Phoenix D21
- **WHEN** a visitor opens Passes by competitive level on that chart's Phoenix page
- **THEN** PlayerFour's pass is counted at level 22

#### Scenario: an unrated player
- **GIVEN** PlayerFive's doubles level on Phoenix is 0.8 and they pass a Phoenix D21
- **WHEN** a visitor opens Passes by competitive level on that chart's Phoenix page
- **THEN** PlayerFive's pass is on no level of the graph

### Requirement: CSTATS-003 The Chart Stats section's graphs
The chart page's Chart Stats section MUST show the cards below, in this order, each where the table says.

| Card | Shown |
|---|---|
| "Passes by competitive level" | where at least one best with a score on the mix sits at a level the graphs read |
| "Scores by competitive level" | where at least one level holds 10 or more of those bests |
| "Letter grades on this board" | where the chart has Difficulty By Letter percentiles on the mix (see SCLVL-013) |
| "Plates earned" | where the chart has at least one best with a score on the mix |
| "No scores recorded yet — import yours to light this up." | in place of Plates earned, where the chart has no best with a score on the mix |

#### Scenario: a chart nobody has scored
- **GIVEN** a chart on Phoenix 2 with no bests and no Difficulty By Letter percentiles
- **WHEN** a visitor opens its Phoenix 2 page
- **THEN** Chart Stats shows only "No scores recorded yet — import yours to light this up."

### Requirement: CSTATS-004 Passes by competitive level
Passes by competitive level MUST plot, at every level that holds one of the graphs' bests, how many of the bests there
pass, along a number axis of competitive level, with a dashed marker at the chart's own level labelled with its
difficulty, such as `D21`.

#### Scenario: a level of broken runs
- **GIVEN** on a Phoenix S20 the bests at level 17 are three broken runs, and level 19 holds five passes
- **WHEN** a visitor opens Passes by competitive level on its Phoenix page
- **THEN** level 17 reads 0 passes and level 19 reads 5
- **AND** a marker labelled `S20` stands at level 20

### Requirement: CSTATS-005 Scores by competitive level
Scores by competitive level MUST plot, at every level holding 10 or more of the graphs' bests, passing or broken, the
lowest score there as "Min", their average with any fraction dropped as "Average" and the highest as "Max", on a scale
that ends at 1,000,000, with the same marker at the chart's own level. A signed-in player whose best on the chart on
the mix carries a score MUST also see it on that card as one point, "My Score", at their own rounded level (see
CSTATS-002), whether or not that level is plotted, and even where their own level is 1.0 or below.

#### Scenario: a thin level is left off
- **GIVEN** on a Phoenix D22 level 21 holds 14 bests and level 18 holds 3
- **WHEN** a visitor opens Scores by competitive level on its Phoenix page
- **THEN** level 21 has a Min, an Average and a Max
- **AND** level 18 has none

#### Scenario: the player's own point
- **GIVEN** PlayerSix is signed in, their doubles level on Phoenix is 19.4 and their best on a Phoenix D22 is 951,230
- **WHEN** PlayerSix opens Scores by competitive level on that chart's Phoenix page
- **THEN** a "My Score" point stands at level 19 and 951,230

### Requirement: CSTATS-006 Letter grades on this board
Letter grades on this board MUST plot the chart's Difficulty By Letter percentiles on the mix it is shown on (see
SCLVL-013), one point for each grade it has a percentile for, from AA up to PG in that order (see SCLVL-010), on a
scale from 0 to 100.

#### Scenario: a chart's letter curve
- **GIVEN** a chart's Difficulty By Letter percentiles are 20 for AAA, 45 for S and 85 for SS
- **WHEN** a visitor opens Letter grades on this board on its page
- **THEN** the points read AAA 20, S 45 and SS 85, in that order

#### Scenario: one chart on two mixes
- **GIVEN** a chart's AAA percentile is 20 on Phoenix and 60 on Phoenix 2
- **WHEN** a visitor opens Letter grades on this board on its Phoenix 2 page
- **THEN** the AAA point reads 60

### Requirement: CSTATS-007 Plates earned
Plates earned MUST show one bar for each award the mix hands out (see PSCALC-003), lowest first and each named by its
shorthand on the mix - Rough Game through Perfect Game, or No Miss, Full Combo and Perfect Game on Rise - counting the
passing bests on the mix that carry it, whatever their players' competitive levels, an award nobody earned at 0, each
bar in the color of the plate it is kept as (see PSCALC-005, THEME-011).

#### Scenario: plates nobody earned
- **GIVEN** a Phoenix D18's passing bests carry 40 Talented Game and 12 Marvelous Game plates and no other plate
- **WHEN** a visitor opens Plates earned on its Phoenix page
- **THEN** the bars read RG 0, FG 0, TG 40, MG 12, SG 0, EG 0, UG 0 and PG 0

#### Scenario: a Rise chart's marks
- **GIVEN** a Rise S18's passing bests carry 6 Perfect Game and 2 Full Combo marks, and 4 carry none
- **WHEN** a visitor opens Plates earned on its Rise page
- **THEN** the bars read NM 0, FC 2 and PG 6, and no others

### Requirement: CSTATS-008 Each graph is led by its sentence or its own caption
Each card MUST open with the sentence the table names where that sentence speaks for the chart, and with the card's
own caption otherwise; Plates earned MUST always open with its caption.

| Card | Sentence | Caption otherwise |
|---|---|---|
| Passes by competitive level | the passing band (see CSTATS-009) | "Where this chart's passes sit, by competitive level." |
| Scores by competitive level | where scores open up (see CSTATS-010) | "Minimum, average, and maximum score at each competitive level." |
| Letter grades on this board | the steepest letter step (see CSTATS-011) | "How this board's letter grades distribute." |
| Plates earned | none | "Plates earned by this board's clears." |

#### Scenario: too few passes for a band
- **GIVEN** a Phoenix chart has 12 passes among players with a competitive level
- **WHEN** a visitor opens its Phoenix page
- **THEN** Passes by competitive level opens with "Where this chart's passes sit, by competitive level."

### Requirement: CSTATS-009 The passing band
Where a chart's passes on the mix among players with a competitive level number 20 or more, Chart Stats MUST say
"Passes cluster between competitive levels {lower} and {upper}.", where, with the passers' levels in order from lowest,
{lower} is the level at position (n − 1) ÷ 4 and {upper} the level at position 3 × (n − 1) ÷ 4, counting from 0 and
dropping any fraction, n being the number of passes.

#### Scenario: twenty passes
- **GIVEN** a chart's 20 passes sit 5 at level 20, 10 at level 21 and 5 at level 22
- **WHEN** a visitor opens its page
- **THEN** Chart Stats says "Passes cluster between competitive levels 20 and 21."

### Requirement: CSTATS-010 Where scores open up
Chart Stats MUST say "Scores open up around competitive level {level}." where, among the levels holding 10 or more
passes, at least two have an average score - over every best there with a score, passing or broken - the lowest of
them averages below 975,000, and a higher one averages 975,000 or more; {level} MUST be the lowest level that does. A
level holding fewer than 10 passes MUST NOT be read.

#### Scenario: a stray passer far below
- **GIVEN** a chart's bests average 985,000 at level 12, held by one passer, then 940,000 at 20, 960,000 at 21 and 978,000 at 22, each of those with 40 or more passes
- **WHEN** a visitor opens its page
- **THEN** Chart Stats says "Scores open up around competitive level 22."

#### Scenario: a curve that never arrives
- **GIVEN** a chart's populated levels average 940,000 at 20 and 950,000 at 21
- **WHEN** a visitor opens its page
- **THEN** Chart Stats says nothing about where scores open up

### Requirement: CSTATS-011 The steepest letter step
Where a chart has Difficulty By Letter percentiles on the mix for two or more letter grades (see SCLVL-013), Chart Stats
MUST find, with the grades in order from lowest, the largest rise in percentile from one grade to the next - the first
such rise on a tie - and where that rise is 25 points or more MUST say "Most clears stall below {grade} — the steepest
step on this board.", {grade} being the higher grade of that pair.

#### Scenario: a wall at SSS
- **GIVEN** a chart's percentiles are 40 for SS, 55 for SS+ and 88 for SSS
- **WHEN** a visitor opens its page
- **THEN** Chart Stats says "Most clears stall below SSS — the steepest step on this board."

### Requirement: CSTATS-012 Pass Difficulty against Score Difficulty
Where a chart holds a tier other than Not Rated on both the mix's stored Pass list and its stored Scores list (see
CTIER-001) - the stored lists themselves, the Official Scores list taking no part - and the two are not both Medium,
Chart Stats MUST say "{pass phrase} — {score phrase}." with the phrases the table gives, the tiers named as TIERS-006
names them; Phoenix's lists MUST NOT stand in for another mix's.

| Tier | Pass phrase | Score phrase |
|---|---|---|
| 1+ Level Easier | "Plays a level easier than its label" | "generous to score once you're through" |
| Very Easy | "Very easy to pass for its level" | "generous to score once you're through" |
| Easy | "Easy to pass for its level" | "generous to score once you're through" |
| Medium | "Fairly rated to pass" | "scores about as expected" |
| Hard | "Hard to pass for its level" | "stingy to score even when passed" |
| Very Hard | "Very hard to pass for its level" | "stingy to score even when passed" |
| 1+ Level Harder | "Plays a level harder than its label" | "stingy to score even when passed" |

#### Scenario: hard to pass, easy to score
- **GIVEN** a chart is Very Hard on the stored Pass list and Easy on the stored Scores list on Phoenix
- **WHEN** a visitor opens its Phoenix page
- **THEN** Chart Stats says "Very hard to pass for its level — generous to score once you're through."

#### Scenario: Official Scores does not count
- **GIVEN** a Phoenix 2 chart is Hard on the stored Pass list and on the stored Scores list, and Very Easy on the Official Scores list
- **WHEN** a visitor opens its Phoenix 2 page
- **THEN** Chart Stats says "Hard to pass for its level — stingy to score even when passed."

### Requirement: CSTATS-013 The hero says at most two sentences
The chart page's hero MUST say the first two of the sentences of CSTATS-012, CSTATS-011 and CSTATS-010 that speak for
the chart, in that order, the first as its headline and the second beneath it, and no other sentence of this spec.

#### Scenario: all three speak
- **GIVEN** a chart's Pass Difficulty, steepest letter step and where-scores-open-up sentences all speak
- **WHEN** a visitor opens its page
- **THEN** the hero's headline is the Pass Difficulty sentence and the steepest letter step is beneath it
- **AND** the hero does not say where scores open up

### Requirement: CSTATS-014 Plates run smooth or spiky
Where 50 or more of a chart's passing bests on the mix carry a plate, Chart Stats MUST compare the middle of those
plates - the lower middle on an even count, in the ladder's order Rough Game to Perfect Game - with the plate the middle
passing score predicts, the lower middle on an even count, as the table gives; it MUST show "Plates · spiky" where the
plates sit one or more rungs below the predicted plate and "Plates · smooth" where they sit one or more above, and
nothing where they meet.

| Middle passing score | Predicted plate |
|---|---|
| 1,000,000 | Perfect Game |
| 996,000 to 999,999 | Ultimate Game |
| 972,000 to 995,999 | Marvelous Game |
| 964,000 to 971,999 | Talented Game |
| below 964,000 | Fair Game |

#### Scenario: plates below the scores
- **GIVEN** 50 of a chart's passing bests carry Rough Game and its middle passing score is 975,000
- **WHEN** a visitor opens its page
- **THEN** the hero shows "Plates · spiky"

#### Scenario: too few plates
- **GIVEN** 49 of a chart's passing bests carry a plate
- **WHEN** a visitor opens its page
- **THEN** the hero shows no Plates chip

### Requirement: CSTATS-015 How soon a change shows
The tracked scores, the pass rate, the sentences, the hero's Pass Difficulty, Score Difficulty and Plates chips and
the chart's life across mixes MUST be read from a copy kept per chart and mix until the first 13:00 UTC after it was
made, the levels across mixes inside it as the catalog's copy has them then (see CATALOG-012); the graphs MUST read
the bests from the next time the section is read.

#### Scenario: a score saved in the morning
- **GIVEN** a Phoenix D20's copy was made at 08:00 UTC, PlayerSeven's doubles level on Phoenix is 20.3, and they save their first pass on it at 09:00 UTC
- **WHEN** a visitor opens the chart's page at 10:00 UTC
- **THEN** Passes by competitive level counts PlayerSeven's pass
- **AND** the Scores tracked tile does not yet count it

### Requirement: CSTATS-016 A chart's levels across mixes
A chart's levels across mixes MUST be its level on every mix whose catalog carries it, ordered on the timeline oldest
first, Rise Arcade then Rise standing between Phoenix and Phoenix 2. A chart MUST have a life across mixes only where
some mix carries it and either it debuted on a mix other than the one it is shown on or its level is not the same on
every mix that carries it.

#### Scenario: a chart that never moved
- **GIVEN** a chart debuted on Phoenix 2 at S19 and no other mix carries it
- **WHEN** a visitor opens its Phoenix 2 page
- **THEN** the chart has no life across mixes and the page shows no History section

#### Scenario: a carry-over that held its level
- **GIVEN** a chart debuted on Phoenix at D20 and is D20 on Phoenix 2
- **WHEN** a visitor opens its Phoenix 2 page
- **THEN** the chart has a life across mixes

### Requirement: CSTATS-017 A chart's life as events
A chart's life across mixes MUST read as events, oldest first, going through its levels across mixes in order and
taking, for each mix after the first, the first row of the table that fits. A mix's release MUST be the earliest patch
any chart's row on that mix names. Removals MUST be told only for Prime 2, XX, Phoenix and Phoenix 2, so a chart
missing from any other mix MUST read as nothing there.

| Case | Events |
|---|---|
| the first mix that carries it | Debuted, on that mix, at the patch its row entered the mix in, with its level |
| Prime 2, XX, Phoenix or Phoenix 2 lies between this mix and the one before it, carrying none of it | Removed, on the first such mix, at that mix's release and with no level; then Revived on this mix, at the patch its row entered in, with its level and its change from the mix before |
| this mix is Prime 2, XX, Phoenix or Phoenix 2 and its row entered in a patch after the mix's release | Removed, on this mix, at its release and with no level; then Revived on this mix, at its row's patch, with its level and its change |
| its level differs from the mix before | Rerated, at the patch its row entered in, with its level and its change |
| its level is the one on the mix before | nothing |

#### Scenario: out at the release and back in a patch
- **GIVEN** Conflict D18 is on XX and on Phoenix, and its Phoenix row entered at v2.00.0 while Phoenix's release is v1.00.0
- **WHEN** its life is read
- **THEN** it reads Debuted on XX, Removed on Phoenix at v1.00.0, then Revived on Phoenix at v2.00.0

#### Scenario: a gap in an older mix
- **GIVEN** a chart is on Exceed and on Zero but not on Exceed 2, with one level throughout
- **WHEN** its life is read
- **THEN** it reads Debuted on Exceed and nothing more

### Requirement: CSTATS-018 The Stats tab's History
The dialog's `Stats` tab MUST start with a History listing the chart's life as events (see CSTATS-017), and a chart
without a life across mixes MUST read one Debuted event, on its debut mix, at its debut patch, with its level on the mix
shown. Its events MUST stand under one naming of their mix, and each MUST read the day its patch shipped where known,
the patch as `v` and its number where the patch is numbered, the event as a tag - `Debuted`, `Rerated`, `Removed` or
`Revived` - its level as a difficulty bubble where it has one, and "▲ 1" or "▼ 1" where its level moved.

#### Scenario: a revival
- **GIVEN** a chart's life reads Removed on Phoenix at v1.00.0, shipped 4 Jul 2023, then Revived on Phoenix at v2.00.0, shipped 27 May 2024, at D18, one level below the mix before
- **WHEN** a visitor opens its `Stats` tab in English
- **THEN** under Phoenix the first line reads 4 Jul 2023, v1.00.0 and `Removed`, with no level
- **AND** the next reads 27 May 2024, v2.00.0, `Revived`, D18 and "▼ 1"

### Requirement: CSTATS-019 What the Stats tab holds
The dialog's `Stats` tab MUST hold what the table says, in its order, each piece only where there's something to say,
and under it "View full chart on PIU Center", opening in a new tab the chart's page on PIU Center - by the key its
banked PIU Center analysis names, and otherwise by a key built from the song's name and artist, the chart's type
letters and level and the song's type.

| Piece | |
|---|---|
| History | the chart's life across the mixes (see CSTATS-018) |
| Channel | the song's channel (see CHANNEL-013) |
| Played | its official popularity places (see POPULAR-017) |
| Pass difficulty, Score difficulty | its tiers (see CSTATS-020) |
| Pass rate | "{rate}% of {scores}" (see CSTATS-001), from 1% on |
| Notes per second | the chart's notes over its song's length, to one decimal |
| Length | the song's, in minutes and seconds |
| Core Skills and Features | every skill chip the chart wears on the mix, with its Speed band (see SKILLS-001, SKILLS-021) |
| PUMBILITY top 50s by title | its place in them (see PRESENCE-001) |
| Grades | how many players' bests passed with each grade, from five passes on, with the viewer's own marked |
| Charts like this | the charts like it (see SIMILAR-015) |

#### Scenario: a chart PIU Center has not analysed
- **GIVEN** a chart with no banked PIU Center analysis
- **WHEN** a visitor picks "View full chart on PIU Center" on its `Stats` tab
- **THEN** PIU Center opens in a new tab at a chart key built from the chart's song, artist, type, level and song type

#### Scenario: a chart three players passed
- **GIVEN** a chart with 4 tracked scores, 3 of them passes
- **WHEN** a visitor opens its `Stats` tab
- **THEN** it reads "75% of 4", and there are no Grades

### Requirement: CSTATS-020 The tab's tiers
The `Stats` tab MUST show the chart's tier beside "Pass difficulty" and beside "Score difficulty", as a chip in its
tier's color (see THEME-009), read from the mix's stored Pass list and Scores list (see CTIER-001), each where the
chart holds a tier other than Not Rated on that list, Medium included, the tiers named as TIERS-006 names them. On
Phoenix 2, a list with no Phoenix 2 entries at all MUST be read from Phoenix's (see CTIER-005).

#### Scenario: Medium is shown
- **GIVEN** a chart is Medium on both the stored Pass list and the stored Scores list on Phoenix
- **WHEN** a visitor opens its `Stats` tab
- **THEN** the tab shows Medium beside "Pass difficulty" and beside "Score difficulty"
