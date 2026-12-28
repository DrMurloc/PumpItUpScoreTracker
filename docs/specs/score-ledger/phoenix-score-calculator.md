---
prefix: PSCALC
claims:
  routes: [/PhoenixCalculator, "/PhoenixCalculator/{MixSlug}", /PhoenixToXXCalculator]
  api: [GET PhoenixCalculator/MyPlays]
  jobs: [measure-calculator-scores]
---
# Phoenix Score Calculator - the score formula, grades and awards, and what real scores look like

## Purpose

The Phoenix score is worked out from a play's five judgment counts and its max combo, by one formula on every mix
scored the Phoenix way. This spec owns that formula, the letter grades each mix hands out and where each starts, and
the awards a mix gives beside the grade - the eight plates, or Rise's three marks - with their shorthand and what earns
each. It also owns the two places that explain a score to a player: the Phoenix Score Calculator at
`/PhoenixCalculator/{mix}`, one page each for Phoenix 2 and Phoenix, which anyone can read without signing in and
where a signed-in player can load one of their own plays; and the Score Breakdown Dialog that a play opens on the
Sessions page, which answers "How close were you to the next letter?". The calculator page also shows measured facts
from the scores PIU Scores tracks - what a grade looks like, what personal bests look like, how many notes a level
has and how much of a chart is hold ticks - the last read from PIU Center's banked chart analysis.
`/PhoenixToXXCalculator` calculates nothing and sends its visitors to a video on YouTube; YouTube's behavior is not
described here. How the page loads, its head, the menus that lead to it and the mix it shows when its address names
none have their own specs.

## Requirements

### Requirement: PSCALC-001 The Phoenix score formula
Wherever PIU Scores works a score out from a play's judgments - the calculator, the Score Breakdown Dialog and the
bot's answers (see BOT-011) among them - the score MUST be
`floor((0.995 × (Perfects + 0.6 × Greats + 0.2 × Goods + 0.1 × Bads) + 0.005 × max combo) ÷ notes × 1,000,000)`,
where notes is the sum of the five counts and a Miss adds nothing above the line. The same formula MUST hold on every
mix scored the Phoenix way: Phoenix, Phoenix 2, Rise and Rise Arcade. A play MUST have no score - 0 where a number
is required, no score shown on the calculator - when it has no notes, 10,000 notes or more, or a max combo above its
notes.

| Perfects | Greats | Goods | Bads | Misses | Max combo | Score |
|---|---|---|---|---|---|---|
| 1,200 | 0 | 0 | 0 | 0 | 1,200 | 1,000,000 |
| 907 | 24 | 4 | 1 | 2 | 909 | 983,191 |
| 950 | 50 | 0 | 0 | 0 | 1,000 | 980,100 |
| 0 | 0 | 500 | 0 | 0 | 0 | 199,000 |
| 0 | 0 | 0 | 0 | 0 | 0 | no score |

#### Scenario: the machine rounds down
- **GIVEN** a result screen of 907 Perfects, 24 Greats, 4 Goods, 1 Bad, 2 Misses and a max combo of 909
- **WHEN** its score is worked out
- **THEN** the score is 983,191

### Requirement: PSCALC-002 Where each letter grade starts
A score MUST earn the highest letter grade on its mix's ladder whose floor it reaches, a grade's band running up to
one below the next grade's floor and the top grade's up to 1,000,000. The three ladders MUST start each grade as the
table says; a grade with no floor on a ladder is not on it.

| Grade | Phoenix ladder | Phoenix 2 ladder | Rise ladder |
|---|---|---|---|
| SSS+ | 995,000 | 995,000 | - |
| SSS | 990,000 | 990,000 | 990,000 |
| SS+ | 985,000 | 985,000 | - |
| SS | 980,000 | 980,000 | 970,000 |
| S+ | 975,000 | 975,000 | - |
| S | 970,000 | 970,000 | 950,000 |
| AAA+ | 960,000 | 960,000 | - |
| AAA | 950,000 | 950,000 | - |
| AA+ | 925,000 | 940,000 | - |
| AA | 900,000 | 920,000 | 900,000 |
| A+ | 825,000 | 900,000 | - |
| A | 750,000 | 800,000 | 750,000 |
| B | 650,000 | 700,000 | 650,000 |
| C | 550,000 | 600,000 | 550,000 |
| D | 450,000 | 500,000 | 500,000 |
| F | 0 | 0 | 0 |

#### Scenario: one score, two ladders
- **GIVEN** PlayerOne scores 919,853 on a chart
- **WHEN** the score is graded on the Phoenix ladder and on the Phoenix 2 ladder
- **THEN** it is an AA on the Phoenix ladder
- **AND** an A+ on the Phoenix 2 ladder

#### Scenario: Rise has no plus grades
- **GIVEN** PlayerTwo scores 969,999 on a Rise chart
- **WHEN** the score is graded
- **THEN** it is an S

### Requirement: PSCALC-003 Which grades and awards each mix hands out
Each mix MUST grade and award as the table says. XX and the older mixes MUST NOT work a letter out from a score: their
letter is the one recorded with the play.

| Mix | Letter grades | Awards beside the grade |
|---|---|---|
| Phoenix | the Phoenix ladder, from the score | the eight plates (see PSCALC-004) |
| Phoenix 2 | the Phoenix 2 ladder, from the score | the eight plates |
| Rise Arcade | the Phoenix 2 ladder, from the score | the eight plates |
| Rise | the Rise ladder, from the score | the three marks (see PSCALC-005) |
| XX and every older mix | F, D, C, B, A, S, SS or SSS, as recorded, with broken or not | none |

#### Scenario: the Arcade Station plays by Phoenix 2's rules
- **GIVEN** PlayerThree scores 905,000 on Rise Arcade with 26 Misses
- **WHEN** the play is graded and awarded
- **THEN** it is an A+ Rough Game

### Requirement: PSCALC-004 The plates and what earns each
A play on a mix that hands out plates MUST earn the first plate in the table, strictest first, whose rule it
satisfies; the rules MUST read the judgments, never the score. Each plate MUST be written by its name and its
shorthand as the table says, and a shorthand a player or a tool writes MUST be read in any letter case and with the
spaces around it ignored.

| Plate | Shorthand | Earned when the play has |
|---|---|---|
| Perfect Game | PG | Perfects only |
| Ultimate Game | UG | no Good, Bad or Miss |
| Extreme Game | EG | no Bad or Miss |
| Superb Game | SG | no Miss |
| Marvelous Game | MG | 5 Misses or fewer |
| Talented Game | TG | 10 Misses or fewer |
| Fair Game | FG | 20 Misses or fewer |
| Rough Game | RG | more than 20 Misses |

#### Scenario: Goods but no Bads
- **GIVEN** PlayerFour's Phoenix 2 play has 30 Greats, 4 Goods and no Bads or Misses
- **WHEN** its plate is worked out
- **THEN** it earns an Extreme Game

### Requirement: PSCALC-005 Rise's marks and what earns each
A play on Rise MUST earn the strongest of the three marks its judgments earn, or none, and each mark MUST be kept as
the plate the table names. On Rise a kept mark MUST be written by the mark's own shorthand and drawn with Rise's own
picture of it, while the v2 score reads name the plate it is kept as (see SCOREAPI-002). A Rise shorthand MUST be read
in any letter case and with the spaces around it ignored, as the mark's own shorthand or as the shorthand of the plate
it is kept as; any other shorthand, on Rise or on a mix that hands out no awards, MUST be read as no award.

| Mark | Shorthand | Earned when the play has | Kept as |
|---|---|---|---|
| Perfect Game | PG | Perfects only | Perfect Game |
| Full Combo | FC | no Good, Bad or Miss | Ultimate Game |
| No Miss | NM | no Miss | Superb Game |

#### Scenario: Goods but no Misses on Rise
- **GIVEN** PlayerFive's Rise play has 12 Greats, 3 Goods and no Bads or Misses
- **WHEN** its award is worked out
- **THEN** it earns No Miss, kept as a Superb Game

#### Scenario: a plate Rise does not hand out
- **GIVEN** a Rise score is written with the shorthand "TG"
- **WHEN** the shorthand is read
- **THEN** it reads as no award

### Requirement: PSCALC-006 One calculator page per Phoenix mix
The calculator MUST have one page each for Phoenix 2 at `/PhoenixCalculator/phoenix-2` and for Phoenix at
`/PhoenixCalculator/phoenix`, the mix part read in any letter case; any other mix part, Rise's and Rise Arcade's
included, MUST answer as not found with the 404 page (see PAGE-012). `/PhoenixCalculator` MUST show the page of the
mix CURMIX-007 names. Each page MUST open with the eyebrow "Scoring / {mix}" and links to the other mix's page and to
the PUMBILITY Calculator for the same mix, the heading "Phoenix Score Calculator" and its lede, then the sections in
the table's order, the same for every visitor apart from the plays dialog (see PSCALC-012).

| Section | Its heading | Stated by |
|---|---|---|
| the live calculator | "The calculator" | PSCALC-007 to PSCALC-012 |
| the formula | "The formula" | PSCALC-013 |
| the judgment costs | "What each judgement costs" | PSCALC-014 |
| the ladder and the plates | "Letter grades on {mix}" | PSCALC-015 |
| the grade spreads | "What a grade looks like" | PSCALC-016 |
| the personal bests | "What personal bests look like" | PSCALC-017 |
| the note counts | "How many notes is a level?" | PSCALC-018 |
| the hold ticks | "Half the chart is holds" | PSCALC-019 |

| Page | The lede's middle sentence |
|---|---|
| Phoenix 2 | "Phoenix and Phoenix 2 score a play identically; Phoenix 2 changed what the letters below AAA demand." |
| Phoenix | "Phoenix and Phoenix 2 score a play identically; this page reads the original letter table." |

#### Scenario: a mix with no calculator page
- **GIVEN** a visitor holds a link naming Rise's calculator page
- **WHEN** they open `/PhoenixCalculator/rise`
- **THEN** the answer is not found
- **AND** the 404 page shows

### Requirement: PSCALC-007 The calculator scores what is typed
The calculator MUST take Perfects, Greats, Goods, Bads, Misses and Max combo, and optional Calories, and MUST update
as each is typed. Each count MUST read as the whole number it starts with, its minus sign dropped, and as 0 when it
starts with no digit. While the counts give no score (see PSCALC-001) the result MUST read "—" with "Fill out the
judgements to see results."; once they give one it MUST show the score, its letter on the page's mix (see PSCALC-002)
and its plate (see PSCALC-004) as the site's letter and plate pictures, the line "On {other mix} this is {grade}."
when the other Phoenix mix grades the score differently, the next letter (see PSCALC-008), the two bars (see
PSCALC-009) and, from Calories above 0, the arrows pressed (see PSCALC-010).

#### Scenario: a score the two mixes grade apart
- **GIVEN** a visitor on `/PhoenixCalculator/phoenix-2`
- **WHEN** they type counts that score 910,000
- **THEN** the result shows 910,000 with the A+ letter
- **AND** the line reads "On Phoenix this is AA."

### Requirement: PSCALC-008 How close the play was to the next letter
Below a score short of the mix's highest letter grade (see PSCALC-002), the calculator and the Score Breakdown Dialog
MUST say "How close were you to the next letter? · {n} points", n being the next grade's floor on the mix less the
score, followed by one way to get there. The way MUST be found by turning one non-Perfect into a Perfect at a time
until the play's grade changes, each step picking a Great, Good, Bad or Miss in proportion to how many of each are
left - a Great turned Perfect leaving the max combo as it was, a Good, Bad or Miss turned Perfect adding one to it -
and the same play MUST always be given the same way. With nothing left to turn, each step MUST add one to the max
combo instead, and when the max combo cannot rise far enough, or no way is found within 200,000 steps, only the first
line MUST show. The way MUST read "Get a {grade} with" and the parts that apply, in the table's order, joined by
commas and ending "!", where {grade} is the grade the walk reached. At the mix's highest letter grade the line MUST
read "This is the best grade there is."

| Part | Shown when the walk |
|---|---|
| "{n} more Perfects" | made any Perfects |
| "{n} fewer Misses" | turned any Misses |
| "{n} fewer Bads" | turned any Bads |
| "{n} fewer Goods" | turned any Goods |
| "{n} fewer Greats" | turned any Greats |
| "{n} more Combo" | turned any Misses, Bads or Goods, n being how many |

#### Scenario: an SS of Greats only
- **GIVEN** a visitor on `/PhoenixCalculator/phoenix` types 950 Perfects, 50 Greats and a max combo of 1,000
- **WHEN** the result shows 980,100, an SS
- **THEN** the next letter reads "How close were you to the next letter? · 4,900 points"
- **AND** the way reads "Get a SS+ with 13 more Perfects, 13 fewer Greats!"

### Requirement: PSCALC-009 Where the score came from, and where the loss went
With a score, the calculator and the Score Breakdown Dialog MUST draw the two bars in the table, each segment sized by
its points and carrying a tip with its judgment, its count and its points, and each bar's legend listing every
segment worth half a point or more with its points. A judgment's points MUST be `0.995 × weight × count ÷ notes ×
1,000,000`, and combo's `0.005 × max combo ÷ notes × 1,000,000`.

| Bar | Its range | Its segments, in order | Also |
|---|---|---|---|
| "Where your score came from" | from the score's hundred thousand, at most 900,000, to 1,000,000 | Perfects (weight 1), Greats (0.6), Goods (0.2), Bads (0.1), Max combo | a segment that starts below the range is cut at its edge, its tip adding "the bar starts mid-segment"; the legend adds "not earned" with 1,000,000 less the score, when that is above 0 |
| "Where your loss came from" | from 0 to the total lost | Greats (weight 0.4), Goods (0.8), Bads (0.9), Misses (1), "Broken combo" (0.005 × the notes outside the max combo) | each tip adds the total lost and its share of it as a percentage; with nothing lost the legend reads "nothing lost — a perfect 1,000,000" |

#### Scenario: the window over a 983,191
- **GIVEN** a play of 907 Perfects, 24 Greats, 4 Goods, 1 Bad, 2 Misses and a max combo of 909
- **WHEN** its bars are drawn
- **THEN** "Where your score came from" runs from 900,000 to 1,000,000
- **AND** its legend ends "not earned 16,809"

### Requirement: PSCALC-010 Calories read as arrows pressed
From Calories above 0, the calculator MUST say "Calories say about {n} arrows pressed.", n being the calories over the
calories per arrow and rounded to a whole number: 0.0621 when the play has more than 700 notes, and otherwise
`0.035 + 0.0023 × step`, the step taken from the first row whose notes reach the play's.

| Notes up to | Step |
|---|---|
| 57 | 1 |
| 123 | 2 |
| 174 | 3 |
| 236 | 4 |
| 309 | 5 |
| 372 | 6 |
| 468 | 7 |
| 524 | 8 |
| 555 | 9 |
| 572 | 10 |
| 597 | 11 |
| 700 | 12 |

#### Scenario: a long chart
- **GIVEN** a visitor's counts add up to 1,000 notes
- **WHEN** they type 62.1 Calories
- **THEN** the calculator says "Calories say about 1,000 arrows pressed."

### Requirement: PSCALC-011 A link can fill the calculator
A calculator page opened with any of the address parameters `perfects`, `greats`, `goods`, `bads`, `misses` and
`combo` MUST fill each count whose value is digits only, ignore any other value, and show the result as if the counts
had been typed; typing over them MUST work as typing does.

#### Scenario: opened from a play
- **GIVEN** a link to `/PhoenixCalculator/phoenix-2?perfects=731&greats=74&goods=11&bads=4&misses=18&combo=214`
- **WHEN** a visitor opens it
- **THEN** the six counts are filled in
- **AND** the result shows the score 925,035

### Requirement: PSCALC-012 Load one of your plays
A signed-in player MUST find "Load one of your plays" on the calculator, and a visitor who is not signed in MUST NOT.
It MUST open a dialog listing the player's own plays on the page's mix that carry all five judgment counts, from `GET
PhoenixCalculator/MyPlays` (see PSCALC-020), read once per page load, as the table says. "Filter by song…" MUST keep
the rows whose song name, a space and difficulty, read together, contain what is typed, the spaces around it ignored
and in any letter case. Choosing a row MUST fill the six
counts with it, close the dialog and show the result; the dialog MUST also close from its ×, from a click outside it
and from Escape. Under the list it MUST say "Plays that carry judgement counts — imported from your recent plays.
Stage breaks are excluded; finished fails are listed."

| Case | The list shows |
|---|---|
| while the plays are read | "Loading your plays…" |
| no plays, or the read failed | "No plays with judgement counts yet — they arrive with recent-plays imports." |
| no row matches the filter | "No plays match." |
| each play, newest first | its jacket, its difficulty bubble (its difficulty in words where no bubble exists), its song name, its counts as Perfects/Greats/Goods/Bads/Misses · max combo, and its score worked out by PSCALC-001 with its letter and plate pictures, a finished fail wearing the broken letter |

#### Scenario: picking a play
- **GIVEN** PlayerSix is signed in on `/PhoenixCalculator/phoenix-2` and has a judged play on Conflict S20
- **WHEN** they choose that row in the dialog
- **THEN** the dialog closes
- **AND** the calculator shows that play's counts and its score

### Requirement: PSCALC-013 The formula section
"The formula" MUST state the formula of PSCALC-001 and the notes in the table, and on Phoenix's page only MUST end
with a line crediting who reverse-engineered the formula and who pinned the letter-grade ranges.

| Note |
|---|
| "A miss weighs zero — it simply removes the note from the top of the fraction." |
| "The machine rounds down.", hand math lands one point high, and the formula is exact to ±1 point against real result screens |
| combo counts Perfects and Greats only, inside the longest unbroken run: a Good keeps the run without adding to it, a Bad or a Miss breaks it, and a mid-song break costs up to 2,500 points |
| notes is the chart's full judgment count, taps and hold ticks alike, with a link to the hold-tick section |
| XX and earlier had optional notes; Phoenix removed them |

#### Scenario: the credit line
- **GIVEN** a visitor opens `/PhoenixCalculator/phoenix-2`
- **WHEN** they read "The formula"
- **THEN** no credit line follows the notes

### Requirement: PSCALC-014 What each judgment costs
"What each judgement costs" MUST offer the chart sizes 500, 1,000, 1,500 and 2,000 notes, 1,000 picked when the page
opens, and picking one MUST reprice everything in the section for that many notes. Each cost MUST be 1,000,000 less
the score of a play with one such judgment and every other note Perfect, with the max combo the table names. The
greats-allowed table MUST list every grade of the page's mix whose floor is 900,000 or more, with its floor and the
most Greats a play of that size can hold, every other note Perfect and the max combo unbroken, and still reach the
floor.

| Card | Its max combo | Its line | On 1,000 notes |
|---|---|---|---|
| Great | every note | "combo keeps running" | −398 |
| Good | one short of every note | "holds the combo, doesn't extend it" | −801 |
| Bad | one short of every note | "and it breaks the combo" | −901 |
| Miss | one short of every note | "up to −{n} mid-combo", n being a Miss whose max combo is half the other notes, rounded down | −1,000, up to −3,500 mid-combo |

#### Scenario: the greats an SSS+ allows
- **GIVEN** a visitor on `/PhoenixCalculator/phoenix` with 1,000 notes picked
- **WHEN** they read the greats-allowed table
- **THEN** SSS+ allows 12 Greats and SSS allows 25

### Requirement: PSCALC-015 The ladder and the plates on the page
"Letter grades on {mix}" MUST list every grade of the page's mix, best first, with its floor, its "up to" and, under
"vs {other mix}", "same" where the other Phoenix mix's floor is the same, or "{other floor} → {floor}" where it
differs (see PSCALC-002). Phoenix 2's page MUST add a strip of every grade whose floor moved, its Phoenix floor struck
through beside its Phoenix 2 floor; Phoenix's page MUST instead link to "the Phoenix 2 page has its table". Under
"Plates" it MUST list the eight plates with their rules (see PSCALC-004), under "Plates read misses and worse, not
score — the same rules on every mix."

#### Scenario: Phoenix 2's moved letters
- **GIVEN** a visitor opens `/PhoenixCalculator/phoenix-2`
- **WHEN** they read "Letter grades on Phoenix 2"
- **THEN** the strip shows AA+ 925,000 → 940,000, AA 900,000 → 920,000, A+ 825,000 → 900,000, A 750,000 → 800,000, B 650,000 → 700,000, C 550,000 → 600,000 and D 450,000 → 500,000

### Requirement: PSCALC-016 What a grade looks like
"What a grade looks like" MUST be measured from the personal bests on the page's mix that are passes with all five
judgment counts, of every chart type, each graded on the mix's ladder by its score. It MUST show one row per grade
held by at least 50 such bests, best grade first, giving the mean of each best's own Perfects, Greats, Goods, Bads and
Misses per 1,000 notes to one decimal, and the mean max combo per 1,000 notes, whole, over the bests that carry one.
It MUST say "Measured from {n} real plays with full judgement counts, scaled to 1,000 notes.", n counting the bests
in the rows shown, and the row of the calculator's current grade MUST be lit. With no row to show it MUST say "Not enough judged
plays on this mix yet — the table fills as recent-plays imports arrive."

#### Scenario: a thin grade
- **GIVEN** 120 judged Phoenix 2 bests grade S and 12 grade AA
- **WHEN** a visitor opens `/PhoenixCalculator/phoenix-2`
- **THEN** the table shows the S row
- **AND** no AA row

### Requirement: PSCALC-017 What personal bests look like
"What personal bests look like" MUST stack, for each level on the page's mix with 20 or more, the shares of that
level's Singles and Doubles personal bests that are passes in each band of the table, by the chart's level on that
mix, levels low to high, each level's tip giving its count and each band's share. Its legend MUST name each band with
the grades whose floor falls in it on the page's mix, and its source line MUST read "{n} personal bests of players
tracked on PIU Scores, {mix}, Singles + Doubles.", n counting every level's bests, the hidden levels' included. With no
level to draw it MUST say "Not enough recorded bests on this mix yet."

| Band | Scores |
|---|---|
| "below 900k · {top grade below 900,000} and under" | below 900,000 |
| "900–950k" | 900,000 to 949,999 |
| "950–970k" | 950,000 to 969,999 |
| "970–990k" | 970,000 to 989,999 |
| "990k+" | 990,000 and above |

#### Scenario: the bottom band on each mix
- **GIVEN** the two calculator pages each have levels to draw
- **WHEN** a visitor reads each legend
- **THEN** Phoenix's bottom band reads "below 900k · A+ and under"
- **AND** Phoenix 2's reads "below 900k · A and under", its 900–950k band naming AA+ · AA · A+

### Requirement: PSCALC-018 How many notes is a level
"How many notes is a level?" MUST draw, for Singles and for Doubles on the page's mix, each level's charts whose note
count is above 0, a Phoenix 2 chart with no note count taking its Phoenix one (see CATALOG-011): the band from the 10th to the 90th
percentile, the median as a line and the shortest and longest charts as dots, a percentile being the chart at that
fraction of the sorted list, rounded to the nearest. Singles MUST show when the page opens and Singles and Doubles
MUST switch between the two. Each level's tip MUST give the chart type and level, the number of charts, the median,
the middle 80% and the extremes. With no note count on either type it MUST say "No note counts observed on this mix
yet."

#### Scenario: the toggle
- **GIVEN** a visitor on `/PhoenixCalculator/phoenix-2` sees the Singles chart
- **WHEN** they press Doubles
- **THEN** the Doubles chart shows in its place

### Requirement: PSCALC-019 Half the chart is holds
"Half the chart is holds" MUST read each Singles and Doubles chart's hold ticks from its note count on the page's mix
and its banked PIU Center analysis (see PIUC-010), as the table says. It MUST draw, for each level with 5 or more
charts read, the median share of a chart's judgments that are hold ticks and the band from the 10th to the 90th
percentile, with a line at 37.6% labelled "passing-F ceiling · 37.6%", above which a passing F is impossible. "Most
hold-tick heavy" MUST list the 6 charts with the highest share, more ticks first on a tie, and "Least, level 15+" the 5
charts of level 15 and up with the lowest, fewer ticks first, each as its song, difficulty, "{ticks} / {notes}" and
share, the lists drawing on every chart read whatever its level. The section MUST say its numbers are estimates.
With no level to draw it MUST say "Hold-tick data hasn't been computed for this mix yet — it fills from the chart
analysis crawl."

| Input | How it is read |
|---|---|
| the chart's note count on the mix | the judgment total; a Phoenix 2 chart with none takes its Phoenix one; a chart with none above 0 is left out |
| `tap_rows` | the chart's taps: its hold ticks are the note count less `tap_rows`; a chart with no `tap_rows` banked is left out |
| `hold_ticks` | a check only: a chart whose hold ticks come to more than 1.5 times its `hold_ticks` is left out; with none banked, no check |
| hold ticks below 0 | the chart is left out |
| the rest of the analysis | not used |

#### Scenario: a chart re-stepped since its simfile
- **GIVEN** a D20 with 1,000 notes, 475 `tap_rows` and 123 `hold_ticks` banked
- **WHEN** the section is read
- **THEN** the D20 is left out of the chart and both lists

### Requirement: PSCALC-020 `GET PhoenixCalculator/MyPlays`
`GET PhoenixCalculator/MyPlays` MUST answer a signed-in player with their own plays on the mix its `mix` parameter
names, and MUST NOT answer anyone who is not signed in with plays: such a request is redirected to a sign-in address
that no page answers, so it ends on the 404 page (see PAGE-009). `mix` MUST take `Phoenix` or `Phoenix2` by name, in
any letter case, or by number; anything else, or no `mix`, MUST be refused with 400 and no body. The answer MUST hold the
player's plays on that mix with all five judgment counts, stage breaks left out and finished fails kept, newest play
first, at most 300, leaving out a play whose chart is not in the mix's catalog, each as the table says.

| Field | Value |
|---|---|
| `song` | the song's name |
| `type` | the chart type |
| `difficulty` | the chart's difficulty as written |
| `bubble` | the address of the chart's difficulty bubble picture; null where none exists |
| `glow` | `rare` or `held` where the bubble glows red or mint for the player (see HMLIST-010, HMLIST-011), else null |
| `why` | the hover text that goes with the glow, in the player's language, else null |
| `jacket` | the address of the song's jacket |
| `perfects`, `greats`, `goods`, `bads`, `misses` | the play's counts |
| `combo` | the play's max combo; 0 when it has none |
| `isBroken` | whether the play is a finished fail |

#### Scenario: a mix with no calculator
- **GIVEN** PlayerSix is signed in
- **WHEN** they request `GET PhoenixCalculator/MyPlays?mix=Rise`
- **THEN** the answer is 400 with no body

### Requirement: PSCALC-021 How fresh the measured sections are
The measured sections MUST be read as the table says, so a new score can take that long to show in them.

| Section | Read |
|---|---|
| "What a grade looks like", "What personal bests look like" | as `measure-calculator-scores` last measured them (see PSCALC-024) |
| "Half the chart is holds" | at most every 24 hours per mix once any chart has been read; while none has, on every page load |
| "How many notes is a level?" | from the mix's charts as the catalog keeps them (see CATALOG-012) |

#### Scenario: a banked analysis arriving
- **GIVEN** no Phoenix 2 chart has PIU Center analysis banked, and the analysis is then banked
- **WHEN** a visitor next opens the page
- **THEN** the hold section is drawn from the banked analysis

### Requirement: PSCALC-022 The Score Breakdown Dialog
On the Sessions page (see SESSION-019), a play's judgment strip MUST open the Score Breakdown Dialog when the play has
a score and is not a stage break. The dialog MUST show the chart's difficulty bubble and song name, a line of the
play's source and when it was played, the play's recorded score with its letter and plate, its judgment strip, the two
bars of PSCALC-009 and the next letter of PSCALC-008, both worked from the recorded score on the session's mix. It
MUST offer "Close", which Escape does too, and, where the session's mix has a calculator page (see PSCALC-006), "Open
in the Score Calculator", a link to `/PhoenixCalculator/{mix}` for that mix carrying the play's counts (see
PSCALC-011).

#### Scenario: from a session to the calculator
- **GIVEN** PlayerSeven's Phoenix 2 session holds a pass of 731 Perfects, 74 Greats, 11 Goods, 4 Bads, 18 Misses and a max combo of 214
- **WHEN** they open its breakdown and press "Open in the Score Calculator"
- **THEN** `/PhoenixCalculator/phoenix-2` opens with those six counts filled in

#### Scenario: a Rise play
- **GIVEN** PlayerSeven's Rise session holds a pass at 962,400, an S, with its judgments
- **WHEN** they open its breakdown
- **THEN** the next letter, an SS, reads "How close were you to the next letter? · 7,600 points"
- **AND** no "Open in the Score Calculator" is offered

### Requirement: PSCALC-023 `/PhoenixToXXCalculator` calculates nothing
`/PhoenixToXXCalculator` MUST work nothing out, and once its live connection is up MUST send every visitor to a video
on YouTube.

#### Scenario: a visitor follows an old link
- **GIVEN** a visitor opens `/PhoenixToXXCalculator`
- **WHEN** the page's live connection is up
- **THEN** the visitor is sent to the video on YouTube

### Requirement: PSCALC-024 `measure-calculator-scores` measures the bests, never a visitor
Where recurring jobs are not parked (`PreventRecurringJobs`), `measure-calculator-scores` MUST run at 03:10 UTC every day
and measure, for Phoenix 2 and for Phoenix, what "What a grade looks like" (see PSCALC-016) and "What personal bests look
like" (see PSCALC-017) show. It MUST keep both for the page, replacing a mix's figures before them in one step. A request
for the calculator MUST NOT measure either: it shows the last figures, however old, and while a mix has never been
measured its page leaves both sections out. The job MUST read a small part of the scores at a time and rest after each as
long as the part took, so that other work gets through, and one that fails or that a restart cuts off MUST leave the last
figures of each mix it did not finish as they were.

#### Scenario: a site that has never measured
- **GIVEN** `measure-calculator-scores` has never run
- **WHEN** a visitor opens `/PhoenixCalculator/phoenix`
- **THEN** the page opens with the calculator, the formula and the letter grades
- **AND** it shows neither "What a grade looks like" nor "What personal bests look like"

#### Scenario: a run cut off between the mixes
- **GIVEN** both mixes were measured yesterday, and a restart cuts today's run off after Phoenix 2 and before Phoenix
- **WHEN** a visitor opens `/PhoenixCalculator/phoenix`
- **THEN** both sections show yesterday's figures
