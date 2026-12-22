---
prefix: SUGGEST
---
# Suggested Charts - charts picked for you, by goal

## Purpose

Suggested Charts is a home page widget that picks charts for a signed-in player to play next, from their own records
on Phoenix, Phoenix 2, Rise or Rise Arcade. Each widget follows one goal - Title Hunt, Score Push, Fill Gaps,
Pumbility Push, Hot Streak or To Do, the charts the player marked themselves - and each goal is a bundle of categories,
each category its own way of picking charts. A
player can narrow a widget to singles or doubles, to a band of levels and to the week's Hardmode charts, and can tell
it a chart is not a good suggestion so the category stops offering it. This spec owns which charts each goal picks;
`/piu suggest` makes its picks the same way and has its own spec (see BOT-016), as do the home page that holds the
widget - its sizes, its mixes and when it reloads (see HOME-009, HOME-019) - the chart details dialog a row opens (see
DETAILS-001) and every rule a pick reads, each cited where it is used.

## Requirements

### Requirement: SUGGEST-001 One widget type, six goal presets
Suggested Charts MUST be one widget type, offered in the Add Widgets panel as one card per goal (see HOME-008, and
HOME-009 for its mixes and sizes), each card adding the widget with its goal set and every other setting at its
default except where the table says. A widget MUST be titled after its goal, "Suggested · {goal}", or "To Do" alone for To
Do, whatever goal its settings hold, until the player renames it (see HOME-013).

| Card | Its description | Set besides the goal |
|---|---|---|
| Suggested · Title Hunt | "Charts toward your next title, plus skill titles one SSS away." | nothing |
| Suggested · Score Push | "Closest PGs, top-50 picks, and old scores due a revisit." | nothing |
| Suggested · Fill Gaps | "Approachable unpassed charts around your level." | Levels "Around my level", 3 levels below and 0 above |
| Suggested · Pumbility Push | "The biggest Pumbility gains available to you right now." | nothing |
| Suggested · Hot Streak | "More charts like the recent plays you crushed against your Peers." | nothing |
| To Do | "Charts from your To Do list." | nothing |

#### Scenario: two presets added back to back
- **GIVEN** PlayerOne's home page holds a widget added from the Suggested · Score Push card
- **WHEN** they add Suggested · Fill Gaps
- **THEN** the two widgets are titled "Suggested · Score Push" and "Suggested · Fill Gaps"

### Requirement: SUGGEST-002 The settings and their defaults
A widget's settings MUST be the controls in the table, each shown only for the goals it names and saved with the
widget, except that Title Hunt MUST be saved with Levels "Any level", every goal but Fill Gaps with Tier list
difficulty None and Personalized off, every goal but Hot Streak with Hot Streak's four settings at their defaults, every
goal but To Do with "Include passed" off, and "Hardmode charts only" off while Mix is pinned to a mix other than Phoenix 2. Switching the Goal MUST switch every
category of the new goal back on. A goal's last category switched on MUST NOT be switched off, and a saved setting
that switches every category off MUST be read as all of them on.

| Control | Choices | Default | Shown for |
|---|---|---|---|
| Goal | Title Hunt, Score Push, Fill Gaps, Pumbility Push, Hot Streak, To Do | Title Hunt | every goal |
| one checkbox per category (see SUGGEST-003) | on, off | on | a goal of more than one category: Title Hunt, Score Push |
| Chart Type | All, Singles, Doubles | All | every goal |
| Levels | Any level, Around my level, Pinned range | Any level | Score Push, Fill Gaps, Pumbility Push, To Do |
| Levels below, Levels above | 0 to 5 each | 2 and 2 | Around my level |
| Min, Max | 1 to 29 each | 1 and 29 | Pinned range |
| Level basis | Chart level ("The level printed on the chart."), Scoring level ("Community-calibrated difficulty — a chart that scores like a 21 counts as a 21.") | Chart level | Around my level, Pinned range |
| Standout bar | 0 to 99 | 80 | Hot Streak |
| Look back | Last 30 days, Last 90 days, Last year, All time | Last 30 days | Hot Streak |
| Treat very old scores as unplayed | on, off | off | Hot Streak |
| Group by seed chart | on, off | on | Hot Streak |
| Tier list difficulty | None, Pass Difficulty, Score Difficulty | None | Fill Gaps |
| Personalized | on, off | off | Fill Gaps, with a Tier list difficulty picked |
| Include passed | on, off | off | To Do |
| Hardmode charts only | on, off | off | every goal; greyed with "Hardmode is Phoenix 2 only." while Mix is pinned to a mix other than Phoenix 2 |
| Mix | Follow current mix, Phoenix, Phoenix 2, Rise, Rise Arcade | Follow current mix | every goal |

#### Scenario: the last category stays on
- **GIVEN** PlayerOne's Score Push widget has Push PGs and Revisit Old Scores switched off
- **WHEN** they untick Improve Your Top 50
- **THEN** Improve Your Top 50 stays on

### Requirement: SUGGEST-003 Each goal and the categories it bundles
A widget MUST pick charts through its goal's categories in the order of the table, each under the caption the table
gives it, leaving out the categories the player switched off. On a mix with no difficulty titles (see TITLE-002), as
Phoenix 2, Rise and Rise Arcade are, Title Hunt MUST pick through Pumbility Push's category instead, while its
settings keep showing Title Hunt's own categories.

| Goal | Its categories, in order | Caption of each |
|---|---|---|
| Title Hunt | Pushing Title Charts (SUGGEST-007), Skill Title Charts (SUGGEST-008) | the pushing title's own name; "Skill Title Charts" |
| Score Push | Push PGs (SUGGEST-009), Improve Your Top 50 (SUGGEST-010), Revisit Old Scores (SUGGEST-011) | "Push PGs", "Improve Your Top 50", "Revisit Old Scores" |
| Fill Gaps | Fill Scores (SUGGEST-012) | "Fill Scores" |
| Pumbility Push | Pumbility Push (SUGGEST-013) | "Pumbility Push" |
| Hot Streak | Hot Streak (SUGGEST-014 to SUGGEST-016) | "Hot Streak", or one caption per seed (SUGGEST-019) |
| To Do | To Do (SUGGEST-025) | "To Do" |

#### Scenario: Title Hunt on Phoenix 2
- **GIVEN** PlayerTwo's Title Hunt widget follows the current mix
- **WHEN** their home page shows it on Phoenix 2
- **THEN** it lists the charts Pumbility Push would pick, under no Title Hunt category

### Requirement: SUGGEST-004 The mix a widget suggests for
A widget MUST suggest for the mix its Mix setting pins, or, following the current mix, for the mix its page shows
(see HOME-006), the page's mix still deciding whether it renders at all (see HOME-012).

#### Scenario: a pinned widget on a Phoenix page
- **GIVEN** PlayerThree's Pumbility Push widget is pinned to Phoenix 2, on a home page whose mix is Phoenix
- **WHEN** the page is shown
- **THEN** the widget lists the biggest Phoenix 2 PUMBILITY gains available to PlayerThree

### Requirement: SUGGEST-005 Chart Type narrows every category
With Chart Type Singles or Doubles, every category MUST pick charts of that type alone, with the counts its own
requirement gives a chosen type; with All, every category MUST pick from every type its own requirement reaches.
Doubles, here and in every category, MUST be the mix's own doubles type: half-doubles on Rise.

#### Scenario: Score Push on doubles only
- **GIVEN** PlayerOne's Score Push widget has Chart Type Doubles
- **WHEN** it loads
- **THEN** every chart it lists is a doubles chart

#### Scenario: doubles on Rise
- **GIVEN** PlayerOne's Score Push widget has Chart Type Doubles and their home page shows Rise
- **WHEN** it loads
- **THEN** every chart it lists is a half-double

### Requirement: SUGGEST-006 Levels replace a category's own band
With Levels "Any level" no window MUST apply: Revisit Old Scores and Fill Scores keep their own bands (SUGGEST-011,
SUGGEST-012) and every other category picks at every level its own requirement reaches. With "Around my level" or "Pinned range", Push PGs, Improve Your Top 50, Revisit
Old Scores, Fill Scores, Pumbility Push and To Do MUST pick only charts whose level lies in the window the table gives,
both ends included, in place of any band of their own; Pushing Title Charts, Skill Title Charts and Hot Streak MUST
NOT take a window. Under Level basis "Scoring level" a chart's level MUST be its scoring level as the scoring-level
read gives it, its listed level standing in (see SCLVL-008), rounded to the nearest level. Every rounding to a level
here MUST take a half to the even level.

| Levels | The window |
|---|---|
| Around my level | from the player's level less Levels below to the player's level plus Levels above, the player's level being their competitive level on the mix (see RATING-008) rounded to the nearest level, and 10 when that is below 10 |
| Pinned range | from Min to Max |

#### Scenario: around a competitive level of 21
- **GIVEN** PlayerFour's competitive level is 20.6, and their Score Push widget is set to Around my level, 1 below and 2 above
- **WHEN** it loads
- **THEN** every Push PGs chart it lists is a level 20, 21, 22 or 23 chart

### Requirement: SUGGEST-007 Pushing Title Charts
Pushing Title Charts MUST pick charts toward the player's pushing title - the first of the mix's difficulty titles, in
level order, that comes after the highest one the player has earned (see TITLE-002), or the first of them when they
have earned none - from the charts at that title's level that the player has no record on, or only a broken one,
taken most approachable first (SUGGEST-017) and leaving out a chart hidden under the title's name (SUGGEST-021). It
MUST pick at random three singles from the six most approachable and three doubles from the six most approachable,
a type with fewer than three to give lending its shortfall to the other; with one type chosen, six of that type
from its twelve most approachable.

#### Scenario: no doubles left at the level
- **GIVEN** PlayerFive's pushing title is "Intermediate Lv. 5", they have passed every D14 the tier lists rank, and at least six S14s they have not
- **WHEN** their Title Hunt widget loads
- **THEN** it lists six S14 charts they have not passed, under the caption "Intermediate Lv. 5"

### Requirement: SUGGEST-008 Skill Title Charts
Skill Title Charts MUST pick, for each of the mix's skill rungs (see TITLE-002) the player has not earned, the chart
it names, when the player's record on that chart, broken or not, is at or above the mix's S line (see PSCALC-002) and
below the 990,000 the rung asks for.

#### Scenario: one rung short
- **GIVEN** PlayerSix's Phoenix record on the chart a skill rung names is 982,000
- **WHEN** their Title Hunt widget loads on Phoenix
- **THEN** that chart is listed under "Skill Title Charts"

### Requirement: SUGGEST-009 Push PGs
Push PGs MUST pick up to six of the player's records, of any chart type, whose score holds the mix's highest letter
grade (see PSCALC-002) and is below 1,000,000, broken or not, highest level first, then closest to 1,000,000.

#### Scenario: a Perfect Game is not a push
- **GIVEN** PlayerOne holds an S22 at 1,000,000 and an S22 at 997,000, both SSS+
- **WHEN** their Score Push widget loads
- **THEN** Push PGs lists the 997,000 and not the 1,000,000

#### Scenario: a push on Rise
- **GIVEN** PlayerOne holds a Rise S20 at 991,500, an SSS, and a Rise S20 at 989,900, an SS
- **WHEN** their Score Push widget loads on Rise
- **THEN** Push PGs lists the 991,500 and not the 989,900

### Requirement: SUGGEST-010 Improve Your Top 50
Improve Your Top 50 MUST pick at random three charts from the 50 Single records the player's Singles competitive level
averages and three from the 50 records their Doubles competitive level averages (see RATING-008), six from the one
type when a type is chosen, leaving out a chart already at 1,000,000.

#### Scenario: a fresh draw
- **GIVEN** the records PlayerTwo's Singles and Doubles competitive levels average are 50 each, all below 1,000,000
- **WHEN** their Score Push widget loads
- **THEN** Improve Your Top 50 lists three singles and three doubles from those pools

### Requirement: SUGGEST-011 Revisit Old Scores
Revisit Old Scores MUST pick from the player's singles and doubles records set at least 30 days ago whose score reads Very Hard or 1+ Level
Harder on the player's own relative list for the chart's folder, as the table builds it: from the 30 oldest of them,
six at random. Without a window (SUGGEST-006), its band MUST be the charts two levels and one level below the
player's level, that level being as "Around my level" reads it, and with a window, the levels inside it.

| Step | The relative list |
|---|---|
| the player's tier | the player's score on the chart, placed at the cut points of TIERS-007's table - a zero placed like any other score - but against the mean and the sample standard deviation of their scores on the folder's charts, broken ones included |
| the folder's tier | the chart's tier on the stored Scores list, or, on Phoenix and Phoenix 2, on the Official Scores list at level 24 and above (see CTIER-001); a chart with no tier there is left off the relative list |
| Very Hard | the player's tier two tiers harder than the folder's |
| 1+ Level Harder | the player's tier three or more tiers harder than the folder's |

#### Scenario: a weak score from last year
- **GIVEN** PlayerThree's competitive level is 22, and their 2025 D20 score reads Medium against their own D20s while the Scores list holds the chart Very Easy
- **WHEN** their Score Push widget loads
- **THEN** that D20 can be listed under "Revisit Old Scores"

### Requirement: SUGGEST-012 Fill Scores
Fill Scores MUST pick from the charts the player has no record on, or only a broken one, taken most approachable
first (SUGGEST-017), folder by folder: in each folder, two at random from its six most approachable, four from its
twelve when a type is chosen, a chart the player hid taking up a place among those six or twelve. Without a window (SUGGEST-006), its band
MUST be the charts one, two and three levels below the player's level, that level being as "Around my level" reads it.

#### Scenario: a competitive 20
- **GIVEN** PlayerFour's competitive level is 20, and their Fill Gaps widget has Levels "Any level"
- **WHEN** it loads
- **THEN** every chart it lists is a level 17, 18 or 19 chart they have not passed

### Requirement: SUGGEST-013 Pumbility Push
Pumbility Push MUST pick from the charts whose projected PUMBILITY gain for the player (see PMBPLAY-020) is above zero:
twelve at random from the fifty biggest gains, listed biggest gain first, each row showing its gain as "+{gain}" cut
to a whole number, never rounded up.

#### Scenario: a gain that is not rounded up
- **GIVEN** one of PlayerFive's projected gains is 36.7
- **WHEN** it is listed by their Pumbility Push widget
- **THEN** its row reads "+36"

### Requirement: SUGGEST-014 Hot Streak's seeds
Hot Streak MUST seed from the player's newest plays flagged Raised competitive level (see HILITE-012) within the Look
back, each chart once from its newest flag, that pass the Standout bar (SUGGEST-015), newest first and, at the same
time, the higher standing first. When no flagged play gives a seed, it MUST seed instead from the charts of the
records the player's Singles and Doubles competitive levels average (see RATING-008), newest record first, whatever
the Look back, still through the Standout bar, and mark its picks as drawn from the player's all-time best
(SUGGEST-019).

| Look back | Flags read |
|---|---|
| Last 30 days, Last 90 days, Last year | those of the last 30, 90 or 365 days |
| All time | every one |

#### Scenario: no recent standout
- **GIVEN** PlayerSix has no play flagged Raised competitive level in the last 30 days
- **WHEN** their Hot Streak widget loads with Look back "Last 30 days"
- **THEN** its seeds are charts whose records their Singles and Doubles competitive levels average

### Requirement: SUGGEST-015 The Standout bar
With a Standout bar above 0, a seed MUST be kept only when the player's unbroken best on its chart stands at or above
that percent of their peers (see PEERS-007), a chart none of their peers has passed counting as a standing of 100%,
and a seed with no standing to read MUST drop out - unless no seed has one, which is always so while the player has
picked no peer source (see PEERS-003), and then every seed MUST be kept. A bar of 0 MUST keep every seed.

#### Scenario: a seed below the bar
- **GIVEN** PlayerOne's bar is 80 and their best on a flagged S21 beats 75% of their peers
- **WHEN** their Hot Streak widget loads
- **THEN** the S21 seeds nothing

### Requirement: SUGGEST-016 Hot Streak's targets
From each seed in turn, Hot Streak MUST pick the seed's similar charts that are matches (see SIMILAR-004), in their
order, that are singles or doubles at or above the push floor of their type, that the player has no record on, only
a broken one or one with no score - or, with "Treat very old scores as unplayed", a record older than both 30 days and the mean plus one
population standard deviation of the ages of their unbroken records with a score - and that are neither a seed nor already picked from a newer seed,
nor hidden: at most four from a seed and from at most six seeds. A type's push floor MUST be the level a quarter of
the way up, nearest rank, of the charts of that type that their competitive level of that type averages (see
RATING-008) or that their PUMBILITY top 50 holds, each chart once, and level 1 when there are none.

#### Scenario: a target already passed
- **GIVEN** PlayerTwo's seed D22's closest match is a D22 they passed a week ago
- **WHEN** their Hot Streak widget loads
- **THEN** that match is not picked

### Requirement: SUGGEST-017 How approachable a chart is
Where a category takes charts most approachable first, a chart MUST be ranked by the sum of points its places earn on
three stored lists - Popularity (see POPULAR-006), the Pass list and the Scores list (see CTIER-001), the Scores list
read only for charts below level 20 - highest first, each tier earning the points in the table, a Popularity tier
half of them. Phoenix 2 MUST read Phoenix's list of a name where it holds none of its own (see CTIER-005), and a chart
on none of the three MUST NOT be picked.

| Tier (see TIERS-006) | Points |
|---|---|
| 1+ Level Easier | 7 |
| Very Easy | 5 |
| Easy | 6 |
| Medium | 4 |
| Hard | 3 |
| Very Hard | 2 |
| 1+ Level Harder | 1 |
| Not Rated | 0 |

#### Scenario: an easy chart outranks a very easy one
- **GIVEN** two unpassed S18s are Easy and Very Easy on the Pass list and on no other list
- **WHEN** Fill Scores ranks them
- **THEN** the Easy S18 is the more approachable

### Requirement: SUGGEST-018 Hardmode charts only narrows the goal
With "Hardmode charts only" on, every category MUST list only charts on the mix's Hardmode list for the week (see
HMLIST-004): Push PGs, Improve Your Top 50, Revisit Old Scores, Fill Scores, Pumbility Push and To Do MUST pick from those
charts alone, keeping their own bands and windows, while Pushing Title Charts, Skill Title Charts and Hot Streak MUST
pick as they would without it and then drop every chart not on the list. On a mix with no Hardmode list the widget
MUST pick nothing.
The player's Hardmode switch MUST NOT change what the filter picks (see HARDMODE-015).

#### Scenario: a Fill Gaps widget on Phoenix 2
- **GIVEN** PlayerThree's Fill Gaps widget has "Hardmode charts only" on and follows Phoenix 2
- **WHEN** it loads
- **THEN** every chart it lists is on this week's Hardmode list and inside their Fill Scores band

### Requirement: SUGGEST-019 What a row shows
Each row MUST show the chart's jacket, its difficulty bubble and its song's name - left out of a text row while the
widget is narrower than 210 pixels - then the column the table gives its category. Hot Streak rows MUST be grouped one
section per seed, newest seed first, captioned "Like {song} {difficulty}" with "You beat {percent}% of Peers on this."
as the caption's tooltip when the Standout bar read the seed's standing, the standing as a whole percent; each
section's rows MUST run best PUMBILITY tier first, a row with no tier - every scored row among them - last. With
"Group by seed chart" off they MUST be one uncaptioned list, each row's detail opening "≈ {song} {difficulty}". A
caption of a seed drawn from the player's all-time best MUST carry "One of your all-time best — you beat {percent}% of
Peers." as its tooltip instead (or "One of your all-time best." when no standing was read), and such picks MUST put a
warning mark in the widget's title bar, outside edit mode (see HOME-007), whose tooltip reads "You don't have any
matching recent highlights — suggesting charts similar to your all-time best instead."

| Category | The column |
|---|---|
| Push PGs | the letter grade and score, and "{points} to PG" |
| Revisit Old Scores | the letter grade and score, and "{days} days old" |
| Pumbility Push | the letter grade and score, or "—", and "+{gain}" (SUGGEST-013) |
| Pushing Title Charts, Skill Title Charts, Improve Your Top 50, To Do | the letter grade and score, or "—" with no record |
| Fill Scores | the chart's tier under Tier list difficulty (SUGGEST-020), or nothing |
| Hot Streak, a chart with a passing record | the letter grade and score, and "{days} days old" |
| Hot Streak, any other chart | the chart's tier on the player's personalized PUMBILITY list (see PMBTL-010), named and colored as that list's tiers are (see PMBTL-004, THEME-010) |

#### Scenario: a PG push
- **GIVEN** PlayerFour's record on a listed Push PGs chart is 998,344
- **WHEN** their Score Push widget shows it
- **THEN** its row reads 998,344 beside "1,656 to PG"

### Requirement: SUGGEST-020 Tier list difficulty on Fill Gaps
With a Tier list difficulty picked, each Fill Scores row MUST show the chart's tier on the list the table names for its
folder, a chart with no tier there showing nothing; the Pass Difficulty and Score Difficulty lists' tiers MUST be
named and colored as the tier scale's (see TIERS-006, THEME-009), and the personalized PUMBILITY list's as its own
(see PMBTL-004, THEME-010).

| Tier list difficulty | Personalized off | Personalized on |
|---|---|---|
| Pass Difficulty | the community Pass Difficulty list | the player's personalized PUMBILITY list (see PMBTL-010) |
| Score Difficulty | the community Score Difficulty list | the player's personalized Score Difficulty list (see PERSTL-003) |

#### Scenario: a personalized pass lens
- **GIVEN** PlayerFive's Fill Gaps widget has Pass Difficulty and Personalized on
- **WHEN** it shows an S19 their PUMBILITY peers hold most of all
- **THEN** the row reads "Staple"

### Requirement: SUGGEST-021 Not a good suggestion?
While the home page is being edited, every row but To Do's MUST carry a ✕, "Not a good suggestion?", that opens a dialog of that
title showing the chart, with a Reason - "Doesn't Match My Personal Skills" (the default), "I Don't Like The Chart",
"Not Relevant to Category", "I Just Want to Hide The Chart", "The Category Isn't Interesting to Me" or "Other" -,
Additional Comments of up to 250 characters and "Hide Chart for this Category", ticked by default. Submit MUST keep
the answer, say "Feedback Submitted, Thank You!" and, with the box ticked, take the row off the widget at once.
A hidden chart MUST NOT be picked again under the same category for that player, on any mix, by any widget or by
`/piu suggest`, from the next load on; a category's key MUST be its caption's English name, the pushing title's name
for Pushing Title Charts and "Hot Streak" for every Hot Streak section. An answer with the box unticked MUST change no
pick.

#### Scenario: hiding a chart from Push PGs
- **GIVEN** PlayerOne hides an S23 from Push PGs on one widget
- **WHEN** another of their widgets loads Score Push
- **THEN** Push PGs does not list the S23
- **AND** Improve Your Top 50 can still list it

### Requirement: SUGGEST-022 Answers are kept with the account
A player's answers to "Not a good suggestion?" MUST be kept until the account is purged (see PURGE-004), a merge
leaving them with the account not kept (see MERGE-010), and Your Data: Delete MUST offer no item for them.

#### Scenario: deleting scores keeps the hides
- **GIVEN** PlayerTwo hid three charts from Fill Scores
- **WHEN** they delete their Phoenix 2 scores on Your Data: Delete
- **THEN** the three charts stay hidden from Fill Scores

### Requirement: SUGGEST-023 Sections, the card strip and the empty widget
A widget MUST list its categories' rows in sections in its goal's order, captioned only while more than one section
has rows (Hot Streak as SUGGEST-019 says), as text rows in a scrolling list, or, in the sizes one row tall and more
than one column wide (2x1, 3x1, 4x1), as one strip of chart cards with "Scroll left" and "Scroll right" arrows, a slim
label opening each section while captions show. A widget with no row MUST say "No matching standouts yet, go push
yourself to start getting suggestions!" on Hot Streak, "Nothing here yet." on To Do, over the bookmark's icon and "Add to
ToDo List" and a link, "Charts", to `/Charts`, and on every other goal "Nothing to suggest yet — play and
import some scores first." with a link, "Import Scores", to `/UploadPhoenixScores`.

#### Scenario: nothing to fill
- **GIVEN** PlayerThree has passed every chart their Fill Gaps widget could pick
- **WHEN** it loads
- **THEN** it reads "Nothing to suggest yet — play and import some scores first." with the "Import Scores" link

### Requirement: SUGGEST-024 Shuffle and picking again
A widget MUST offer "Shuffle suggestions" in its title bar on every goal but Hot Streak, in and outside edit mode - on To
Do only outside it, and only while more charts compete for its twelve places than it can list - and shuffling MUST pick the widget's charts again, a shuffle cancelling any reload waiting to happen. Every load MUST pick
afresh - after a shuffle, after the reloads HOME-019 gives the widget once an official import finishes saving or the
player's ratings are worked out again (see RATING-002), and when its settings change - so the categories that draw at
random draw a new hand each time. A row's chart opens as HOME-007 says.

#### Scenario: a shuffle on Pumbility Push
- **GIVEN** PlayerFour's Pumbility Push widget lists twelve charts
- **WHEN** they press "Shuffle suggestions"
- **THEN** a fresh twelve, drawn from the same fifty biggest gains, replace them

### Requirement: SUGGEST-025 To Do lists what the player marked
To Do MUST pick from the charts on the player's To Do list (see CHARTS-021) that the mix holds, its ghost charts left out
(see GHOST-002), and only those the player has not passed on the mix - no record there, or a broken one - unless "Include
passed" is on. It MUST list all of them when there are twelve or fewer, and twelve at random when there are more, a chart
not passed always taken before a passed one; first the charts not passed and then the passed ones, each from the highest
level down and then by song name.

#### Scenario: more than fit
- **GIVEN** PlayerSix's To Do list holds forty Phoenix 2 charts, ten of which they have passed there
- **WHEN** their To Do widget loads on Phoenix 2
- **THEN** it lists twelve of the thirty they have not passed

#### Scenario: with the passed ones
- **GIVEN** PlayerSix's To Do list holds an S21, an S22 and a D20 on Phoenix 2, they have passed the S22 at 981,770, and "Include passed" is on
- **WHEN** their To Do widget loads
- **THEN** it lists the S21, the D20 and then the S22, with 981,770 beside it

### Requirement: SUGGEST-026 To Do follows the bookmark at once
When the bookmark in a chart details dialog on the home page (see DETAILS-006) takes a chart off the player's To Do list, a
To Do widget MUST drop its row at once and keep every other row where it is, and putting that chart back on the list MUST
return it to its place. A chart marked there that the widget does not hold MUST make the widget pick again, and so MUST
taking off the last row of a hand drawn from more charts than it lists.

#### Scenario: one off a full hand
- **GIVEN** PlayerSix's To Do widget lists twelve of forty charts
- **WHEN** they open the fourth and take its bookmark off
- **THEN** its row is gone and the other eleven stay as they were

### Requirement: SUGGEST-027 Charts that need a linked RISE account
For a player who does not count as linked (see CHANNEL-015), every category but To Do MUST pick as if the charts that need
a linked RISE account and that the player has no score on were not there, others taking their places. To Do MUST keep them:
the player marked those charts themselves.

#### Scenario: filling gaps without the link
- **GIVEN** PlayerFour does not count as linked, and an R!SE Vol.1 S18 they have not played is the most approachable chart of its folder
- **WHEN** their Fill Gaps widget loads on Phoenix 2
- **THEN** the S18 is not among its picks
