---
prefix: TITLE
claims:
  routes: [/Titles]
  events: [PlayerTitlesChangedEvent, NewTitlesAcquiredEvent]
---
# Titles - every title a mix awards, how it is earned and who holds it

## Purpose

Pump It Up awards titles: folder titles for rating earned on a level, PUMBILITY ladders, skill tracks on named charts,
boss breakers, plates, play counts and one-off badges. PIU Scores keeps each mix's list of titles, works out from a
player's records which of them they have earned and how far they are toward the rest, and keeps what the official import
reports for the titles no score can show. `/Titles` draws a mix's titles as ladders, one rail per ladder, for anyone,
with or without an account; a signed-in player also sees their own standing, and every title shows how rare it is and
who holds it. Other pages read a player's progress toward a title and their highest difficulty title from here, and a
community's Discord title roles (see ROLES-014) and titles card (see CARD-019) follow its announcements. The official
PIU site is where most titles are awarded; its behavior is not described here.

## Requirements

### Requirement: TITLE-001 Which mixes have titles
A mix MUST have the title list the table gives it, and MUST NOT borrow another mix's list. A mix with no list MUST
show the notice in place of `/Titles` (see CURMIX-009), and the menus offer Titles only on a mix with a list (see
NAV-004).

| Mix | Its titles | Folder titles to hunt | Kept for each player |
|---|---|---|---|
| Phoenix | 213: folder titles, CO-OP, skill tracks, boss breakers, plates, step artists, play counts and one-offs | yes | yes |
| Phoenix 2 | 272: the [S], [D] and [P.B] PUMBILITY ladders, [CO-OP], skill tracks, boss breakers, step artists, play counts and one-offs | no | yes |
| Rise | 206: the [S], [D] and [P.B] PUMBILITY ladders and the Skill Up tracks (see TITLE-023) | no | yes |
| Rise Arcade | 70: the [S], [D] and [P.B] PUMBILITY ladders and nothing else | no | yes |
| XX | 166: folder titles, skill tracks, co-op, step artists, artists, play counts, events and one-offs | no | no: worked out each time it is read |
| Prime 2 | none: titles PIU Scores has not built | no | no |
| Every older mix | none: the mix never awarded titles | no | no |

#### Scenario: Rise Arcade keeps the ladders alone
- **GIVEN** a visitor's mix in view is Rise Arcade
- **WHEN** they open `/Titles`
- **THEN** the page holds the [S], [D] and [P.B] rails and no boss breaker, skill or folder title

### Requirement: TITLE-002 How each kind of title is earned
A title MUST be earned from the player's records on its own mix as the table says, and a title the table gives no
rule to - every title with no requirement - MUST be held only when the official import has reported it (see
TITLE-012). A record that is broken MUST count only where the table says so. A title that names one chart MUST match
that chart by its song's name in the mix's catalog, regardless of letter case, and by its exact type and level; a
title whose song is not in the catalog MUST stay unearned and unmatched.

| Mix | Kind | Earned when |
|---|---|---|
| Phoenix | Folder title (`Intermediate Lv. 1` … `The Master`) | the player's Phoenix rating on that level reaches the title's requirement: for each record on a chart of that level that is not broken, the level's base rating × the record's letter grade modifier (TITLE-003), summed |
| Phoenix | CO-OP (`[CO-OP] Lv.1` … `[CO-OP] MASTER`, 30,000 to 390,000) | the sum over the co-op records that are not broken of 2,000 × the letter grade modifier reaches the requirement |
| Phoenix | Skill rung (`[BRACKET] Lv.1` and the rest) | the record on the one named chart reaches 990,000, broken or not |
| Phoenix | Boss breaker | a record on the one named chart that is not broken |
| Phoenix | `[X] EXPERT`, `SPECIALIST`, plates, step artists, play counts, events, staff, one-offs | the official import only |
| Phoenix 2, Rise, Rise Arcade | [S], [D] and [P.B] rungs | the pool the rung gates on reaches its threshold (see TITLE-004) |
| Phoenix 2 | [CO-OP] (`[CO-OP] LV.1` at 1,000 … `[CO-OP] MASTER` at 16,000) | the player's CO-OP Rating on Phoenix 2 (see RATING-006), worked out from their records as they stand, reaches the requirement |
| Phoenix 2 | Skill rung and the two chart badges (`PUMP IS A SENSE`, `NO SKILLS NO PUMP`) | a record on the one named chart that is not broken and reaches the grade it names: SSS for every skill rung, SSS+ for the two badges |
| Phoenix 2 | Boss breaker | a record on the one named chart that is not broken; the Phoenix double boss is 1948 D29 alone |
| Phoenix 2 | A skill track's `EXPERT` | ten titles of its track held; `SPECIALIST` is all ninety skill rungs held, those the official import reported included |
| Phoenix 2 | Step artists, play counts, CO-OP play counts, the other one-offs | the official import only |
| Rise | Skill rung (`[RUN & STAIR S] LV.1` and the rest) | a record on the one ghost chart it names (see GHOST-001) that is not broken, at any score |
| Rise | A skill track's `EXPERT` | every rung of its track held: fifteen on an S track, ten on an HD track; `SPECIALIST` is all 125 rungs held |
| XX | Folder title (`Intermediate LV.1` … `The Master`) | that many stage passes - records that are not broken - on charts in the title's level range |
| XX | Co-op (`Co-Op Beginner` … `Co-Op Master`) | that many co-op records at the letter grades its requirement names |
| XX | Skill rungs, `Twist Expert` and the other track capstones, `Specialist` and every other XX title | none: XX keeps no import's titles, so none of these is ever shown as earned |

#### Scenario: a Phoenix 2 skill rung needs the clear
- **GIVEN** PlayerOne's Phoenix 2 record on Uranium S22 is 992,000 and broken
- **WHEN** they open `/Titles` on Phoenix 2
- **THEN** `[TWIST S] LV.10` is not earned

#### Scenario: any pass earns a Rise skill rung
- **GIVEN** PlayerThree's Rise record on Guitar Reverie S13 is 720,000 and not broken
- **WHEN** they open `/Titles` on Rise
- **THEN** `[DRILL & JACK S] LV.1` is earned

#### Scenario: a mix that shares its name with a song
- **GIVEN** Rise holds the song Galactic Terminus at S18 and S20, and the Skill Up mix Galactic Terminus at S19
- **WHEN** PlayerFour passes the song's S18
- **THEN** `[RUN & STAIR S] LV.7`, which names Galactic Terminus S19, is not earned

#### Scenario: a Phoenix skill rung takes the score as it stands
- **GIVEN** PlayerTwo's Phoenix record on Imprinting D24 is 991,000 and broken
- **WHEN** they open `/Titles` on Phoenix
- **THEN** `[HALF] Lv.10` is earned

### Requirement: TITLE-003 The letter grade modifiers a Phoenix rating title uses
A Phoenix folder title and a Phoenix CO-OP title MUST price a record by its letter grade on its own mix (see
PSCALC-002) with the modifier below, and a level's base rating MUST be 100 + 5 × (level − 10) × (level − 9) from
level 10 up and 0 below it; each such title's requirement text MUST name the base it prices at, such as "Get 13000
Rating on 20s (650 per AA)".

| Grade | F | D | C | B | A | A+ | AA | AA+ | AAA | AAA+ | S | S+ | SS | SS+ | SSS | SSS+ |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Modifier | 0.4 | 0.5 | 0.6 | 0.7 | 0.8 | 0.9 | 1 | 1.05 | 1.10 | 1.15 | 1.20 | 1.26 | 1.32 | 1.38 | 1.44 | 1.50 |

#### Scenario: three SSS+ passes on the 20s
- **GIVEN** PlayerThree holds three SSS+ records on level-20 charts on Phoenix, none broken, and nothing else on the 20s
- **WHEN** they open `Advanced Lv. 1` on `/Titles`
- **THEN** "Your progress" reads "2,925 / 13,000"

### Requirement: TITLE-004 The PUMBILITY title ladders
On a mix that plays by Phoenix 2's PUMBILITY rules, each [S] rung MUST gate on the player's Singles PUMBILITY on the
mix, each [D] rung on their Doubles PUMBILITY and each [P.B] rung on their combined PUMBILITY, each pool made as
RATING-003 makes it, worked out from their records as they stand and never rounded before the compare. The rungs MUST
stand at the thresholds below, a rung named once for every mix unless the Rise column raises it.

| Ladder | Rungs | Phoenix 2 and Rise Arcade | Rise, where it differs |
|---|---|---|---|
| [S] INTERMEDIATE | LV.1 … LV.10 | 5,000, then every 1,000 to 14,000 | |
| [S] ADVANCED | LV.1 … LV.10 | 15,000, then every 250 to 17,250 | |
| [S] EXPERT | LV.1 … LV.10 | 17,500 · 17,700 · 17,900 · 18,100 · 18,300 · 18,500 · 18,600 · 18,700 · 18,800 · 18,900 | LV.2 on: 17,750 · 18,000 · 18,250 · 18,500 · 18,650 · 18,750 · 18,900 · 19,000 · 19,150 |
| [S] | SINGLE MASTER | 19,000 | 19,250 |
| [D] INTERMEDIATE | LV.1 … LV.10 | 5,000, then every 1,000 to 14,000 | |
| [D] ADVANCED | LV.1 … LV.10 | 15,000, then every 300 to 17,700 | |
| [D] EXPERT | LV.1 … LV.10 | 18,000 · 18,200 · 18,400 · 18,600 · 18,800 · 19,000 · 19,100 · 19,200 · 19,300 · 19,400 | LV.2 on: 18,250 · 18,450 · 18,750 · 19,000 · 19,150 · 19,250 · 19,400 · 19,550 · 19,650 |
| [D] | DOUBLE MASTER | 19,500 | 19,800 |
| [P.B] | BRONZE · SILVER · GOLD · PLATINUM · DIAMOND · RED BERYL · ALEXANDRITE · ABYSS ABSOLUTE | 10,000 · 12,500 · 15,000 · 16,000 · 17,000 · 18,000 · 19,000 · 20,000 | ALEXANDRITE 19,200 · ABYSS ABSOLUTE 20,100 |

#### Scenario: a pool a hair under the line
- **GIVEN** PlayerFour's merged Phoenix 2 pool is 16,999.99
- **WHEN** they open `/Titles` on Phoenix 2
- **THEN** `[P.B] PLATINUM` is earned and `[P.B] DIAMOND` is not

#### Scenario: Rise's raised capstone
- **GIVEN** PlayerFive's Rise merged pool is 20,050
- **WHEN** they open `/Titles` on Rise
- **THEN** `[P.B] ALEXANDRITE` is earned and `ABYSS ABSOLUTE` is not

### Requirement: TITLE-005 The PUMBILITY level ladder
A merged [P.B] pool on a mix that plays by Phoenix 2's PUMBILITY rules MUST stand on one of 37 levels, numbered 0 to
36: level 0 below BRONZE, five levels inside each of the first seven gems, splitting the gem's span to the next gem
evenly, then ABYSS ABSOLUTE alone at 36. A pool MUST stand on the highest level whose start it reaches, never rounded
first, and a level's distance to the next MUST never read below zero.

| Gem | Levels | Phoenix 2 and Rise Arcade: starts, step | Rise: starts, step |
|---|---|---|---|
| (none, "Unranked") | 0 | 0 | 0 |
| BRONZE | 1-5 | 10,000, 500 | 10,000, 500 |
| SILVER | 6-10 | 12,500, 500 | 12,500, 500 |
| GOLD | 11-15 | 15,000, 200 | 15,000, 200 |
| PLATINUM | 16-20 | 16,000, 200 | 16,000, 200 |
| DIAMOND | 21-25 | 17,000, 200 | 17,000, 200 |
| RED BERYL | 26-30 | 18,000, 200 | 18,000, 240 |
| ALEXANDRITE | 31-35 | 19,000, 200 | 19,200, 180 |
| ABYSS ABSOLUTE | 36 | 20,000 | 20,100 |

#### Scenario: one pool, two mixes
- **GIVEN** a merged pool of 19,100
- **WHEN** its level is read on Phoenix 2 and on Rise
- **THEN** it is ALEXANDRITE LV.1 (level 31) on Phoenix 2
- **AND** it is RED BERYL LV.5 (level 30) on Rise

### Requirement: TITLE-006 A player's progress toward a title
A title's progress MUST be how far the player has climbed from the title's floor to its requirement, from 0 to 100%,
an earned title reading 100% and a title with no requirement having no progress at all. A rung of a ladder MUST be
floored at the requirement of the rung below it on the same ladder, so a rung above the one being climbed reads 0%;
the first rung of a ladder MUST be floored at 0, and a Phoenix skill rung at 900,000.

| Titles that form one ladder for progress | Mix |
|---|---|
| The folder titles of one level (the 20s, the 21s, …) | Phoenix |
| The folder titles of one level range | XX |
| Every CO-OP rung | Phoenix, Phoenix 2 |
| Every rung of one pool, its bands included: [S], [D] or [P.B] | Phoenix 2, Rise, Rise Arcade |

#### Scenario: just past a rung
- **GIVEN** PlayerSix's Phoenix 2 singles pool is 15,000
- **WHEN** they open `[S] ADVANCED LV.2` on `/Titles`
- **THEN** its progress is 0%, measured from 15,000 to 15,250

### Requirement: TITLE-007 A Phoenix folder title's paragon level
Each Phoenix folder title MUST carry a paragon level: the title's AA count is its requirement over its level's base
rating, rounded up, and the paragon level is the highest of the ladder Paragon, D, C, B, A, A+, AA, AA+, AAA, AAA+, S,
S+, SS, SS+, SSS, SSS+ and PG at which the player holds that many records on the level that are not broken, at that
grade or better, PG counting only a 1,000,000. Every other title MUST carry none, and `/Titles` MUST show none.

#### Scenario: twenty AAs at the 20s
- **GIVEN** `Advanced Lv. 1` asks 13,000 on the 20s, whose base rating is 650
- **AND** PlayerSeven holds 20 records on level-20 charts at AAA, none broken
- **WHEN** their paragon level for that title is read
- **THEN** it is AAA

### Requirement: TITLE-008 `/Titles` is open to everyone
`/Titles` MUST show the mix in view's whole list to anyone, signed in or not, with every title's requirement, rarity
and holders. A visitor who is not signed in MUST see, in place of the standing bar, "{0} titles, and the game shows you
none of your progress." with the list's count and a `Log In` button to `/Login`, and every title unearned with no
progress.

#### Scenario: a visitor on Phoenix 2
- **GIVEN** a visitor who is not signed in, whose mix in view is Phoenix 2
- **WHEN** they open `/Titles`
- **THEN** the page says "272 titles, and the game shows you none of your progress."
- **AND** it offers `Log In`

### Requirement: TITLE-009 The standing bar
A signed-in player MUST see "Your title" with the title they wear, or "No title yet", and how many of the list's titles
they hold as "{earned} / {total}" "titles earned", a bar filled to that share, and "{0} tracked here, {1} from the
official import", counting the titles with a requirement and those without. The title they wear MUST be the furthest
title they have earned on a Progression rail (TITLE-010), as the table says.

| Mix | The title worn |
|---|---|
| Phoenix | the earned folder title of the highest level, and of those the highest requirement |
| Phoenix 2, Rise, Rise Arcade | the highest earned [P.B] rung; with none, the highest earned [S] or [D] rung by threshold |
| XX | none: no XX title is on a rail, so the bar reads "No title yet" |

#### Scenario: the furthest folder, not the biggest number
- **GIVEN** PlayerEight holds `Expert Lv. 2` (80,000 on the 23s) and `Expert Lv. 5` (20,000 on the 25s) on Phoenix
- **WHEN** they open `/Titles`
- **THEN** "Your title" reads `Expert Lv. 5`

### Requirement: TITLE-010 Sections, rails and badges
The page MUST group the list into the sections below, in this order, leaving out a section with nothing in it, each
headed by its name and, for a signed-in player, "{0} of {1} earned", otherwise "{0} titles". Within a section a title
on a ladder MUST be drawn as a rung on its rail, rung order the ladder's own and never requirement order, with the
rail's earned count over its total at its end, and a title on no ladder MUST be drawn as a badge; on XX every title is
a badge. A rung MUST show its number on a rail of more than eight rungs, up to its tenth and past that where the number
is all its name adds (`[RUN & STAIR S] LV.12`), and otherwise its name with
the rail's name taken off ("Gold", "EXPERT"); a boss breaker rung MUST show its chart's jacket and difficulty, labelled
with which of its mix's two boss charts it is, as the title spells it (`SINGLE`, `Double`), or with the title's own
"BOSS BREAKER" for a mix with one.

| Section | Titles in it |
|---|---|
| `PUMBILITY` on Phoenix 2, Rise and Rise Arcade; `Progression` elsewhere | the folder titles; the [S] rails as INTERMEDIATE, ADVANCED and EXPERT bands of ten and the MASTER rung, the same for [D], and the [P.B] rail of eight gems |
| `Skill` | the skill tracks, each ending on its `EXPERT`, and `SPECIALIST` |
| `Co-Op` | the CO-OP rail and the co-op play-count titles |
| `Plates` | Phoenix's eight plate families, Bronze to Platinum |
| `Boss breakers` | one rail per mix the boss charts come from, the single ahead of the double, drawn as a grid |
| `Step artists` | one rail per step artist |
| `Play count` | the membership rail |
| `One-offs` | everything else |

#### Scenario: a plate family
- **GIVEN** PlayerNine is signed in on Phoenix and holds `PERFECT GAMER (Bronze)` and `PERFECT GAMER (Silver)`
- **WHEN** they open `/Titles`
- **THEN** the `PERFECT GAMER` rail reads Bronze, Silver, Gold, Platinum with "2 / 4" at its end

#### Scenario: a fifteen-rung track
- **GIVEN** a visitor's mix in view is Rise
- **WHEN** they open `/Titles`
- **THEN** the `RUN & STAIR S` rail reads 1 to 15 and then "EXPERT"

### Requirement: TITLE-011 How a rung shows where the player stands
Each title MUST show one of three states: earned; in progress, when it has a requirement, is not earned and its
progress is above 0%, filled to that progress and never less than 6%; or not yet. A title with no requirement
MUST never show in progress, and MUST carry a dashed edge marking it as one only the official import awards. A rung
and a badge MUST carry the title's rarity color (see TITLE-018).

#### Scenario: a plate title not yet reported
- **GIVEN** PlayerTen's import has never reported `ULTIMATE GAMER (Bronze)`
- **WHEN** they open `/Titles` on Phoenix
- **THEN** its rung shows not yet, with a dashed edge and no fill

### Requirement: TITLE-012 What the official import's titles mean
An official import MUST report the titles the official site showed on the account (see IMPMAP-004, BATCH-005,
BATCH-008), and
PIU Scores MUST take them onto the player's titles as the table says.

| What the import reports | What PIU Scores does |
|---|---|
| A title's name, matched to the mix's list ignoring letter case and surrounding spaces | the title is held, whatever the player's records say |
| A name that is blank | dropped |
| A name the mix's list does not hold, such as the official site's `[Legacy]` titles on Phoenix 2 | dropped |
| The same name twice | held once |
| A title the import does not report | unchanged: a title already held stays held |

#### Scenario: a play-count title
- **GIVEN** PlayerEleven holds no `GOLD MEMBER` on Phoenix 2
- **WHEN** their official import reports "Gold Member"
- **THEN** `GOLD MEMBER` is earned on `/Titles`

### Requirement: TITLE-013 When a player's titles are saved
On Phoenix, Phoenix 2, Rise and Rise Arcade the player's held titles MUST be worked out and saved each time a score
announcement is made for them on that mix (see BATCH-001) and each time an official import's titles are announced on
their own (see BATCH-008). The saved set MUST be every title of the mix's list that their records earn (TITLE-002),
every title already saved that the list still holds, and every title that announcement's import reported (TITLE-012);
a saved title absent from the list MUST be dropped. Deleting a player's best scores MUST NOT take a saved title away
(see BEST-013), and XX titles MUST never be saved. `/Titles` MUST work a signed-in player's progress out from their records as they stand when the page opens, together
with their saved titles, so a title their records earn shows as earned before it is saved.

#### Scenario: a title kept after the scores behind it go
- **GIVEN** PlayerTwelve holds `Advanced Lv. 1` on Phoenix, earned from scores
- **WHEN** they delete their Phoenix best scores
- **THEN** `Advanced Lv. 1` is still earned on `/Titles`

### Requirement: TITLE-014 A change to the saved titles is announced
Each save that changes a player's saved titles on a mix - a title added or dropped - MUST publish
`PlayerTitlesChangedEvent` once, and a save that changes nothing MUST NOT. A save made for an official import's titles
on their own MUST also publish `NewTitlesAcquiredEvent` when it adds at least one title with no requirement, naming
only those titles.

| `PlayerTitlesChangedEvent` field | Value |
|---|---|
| `UserId`, `Mix` | the player and the mix; the titles themselves are read, never carried |

| `NewTitlesAcquiredEvent` field | Value |
|---|---|
| `UserId`, `Mix` | the player and the mix |
| `NewTitles` | the newly held titles with no requirement, by name |
| `ParagonUpgrades` | always empty |
| `SessionId` | the import's stored session |

#### Scenario: a badge from an import that changed no score
- **GIVEN** every score on PlayerThirteen's Phoenix 2 account is already their record, and the site now shows `DIAMOND MEMBER`, which they did not hold
- **WHEN** their import's titles are announced
- **THEN** `PlayerTitlesChangedEvent` is published once
- **AND** `NewTitlesAcquiredEvent` names `DIAMOND MEMBER` alone

### Requirement: TITLE-015 A player's highest difficulty title
Each save of a player's titles MUST record, when they hold a folder title of the mix's list, the one of the highest
level and, of those, the highest requirement as their highest difficulty title, with its level; a save with no folder
title held MUST leave the recorded one as it was. Wherever a player's title level is read, a player with none recorded
MUST read as level 10, except where Phoenix's Pass Difficulty list and its PUMBILITY title groups count players, which
count only players with one recorded. Only Phoenix's list holds folder titles that are kept.

#### Scenario: a new folder
- **GIVEN** PlayerFourteen's highest difficulty title on Phoenix is `Advanced Lv. 10`
- **WHEN** a score announcement earns them `Expert Lv. 1`
- **THEN** their highest difficulty title is `Expert Lv. 1`, at level 23

### Requirement: TITLE-016 Search and the filter chips
The page MUST offer a search box, "Search a title, chart, or step artist", that matches a title whose name, requirement
text or rail name contains what is typed, ignoring letter case and surrounding spaces, and four chips, `All`,
`In progress`, `Earned` and `Not yet`, each with its count of titles, of which one is on at a time. A rung that does
not match MUST stay in place, dimmed; a rail with no matching rung and a badge that does not match MUST be hidden; and
when nothing matches the page MUST say "No titles match what you're looking for."

#### Scenario: searching by chart
- **GIVEN** a visitor on Phoenix 2
- **WHEN** they search "Uranium"
- **THEN** the `TWIST S` rail stays, with `[TWIST S] LV.10` lit and its other rungs dimmed

### Requirement: TITLE-017 A title's detail
Choosing a rung or a badge MUST open its detail at the side, showing the title's category and name, and the rest as the
table says; the detail MUST close from its close button, from Escape or from outside it, and stay closed.

| Part | What it shows | Who sees it |
|---|---|---|
| The requirement | the chart card for a title that names a chart found in the catalog (TITLE-019), else the title's requirement text | everyone |
| For a title with no requirement | "Progress tracked by the official piugame import, not by piuscores data." | everyone |
| "Your progress" | the bar, "From {floor}" or "0", "{held} / {requirement}", and for a Phoenix folder, Phoenix CO-OP or Phoenix 2 [CO-OP] title not yet earned, "{fewest}-{most} Passes, assuming AA or higher" | a signed-in player, on a title with a requirement, except a chart title decided by one record |
| "Where you stand" | (TITLE-021) | a signed-in player, on a [P.B] rung, with a pool above 0 |
| "Suggested level" | (TITLE-020) | everyone, on a PUMBILITY rung |
| "How rare" | (TITLE-018) | everyone |
| "Who has it" | (TITLE-018) | everyone |

#### Scenario: a computed title's climb
- **GIVEN** PlayerFifteen's Phoenix rating on the 20s is 20,000
- **WHEN** they open `Advanced Lv. 2`
- **THEN** "Your progress" reads "From 13,000" and "20,000 / 26,000"

### Requirement: TITLE-018 How rare a title is, and who has it
A title's rarity MUST be its holders over the mix's tracked players: the accounts with a game tag (see IMPMAP-001) that
hold at least one title on that mix, a title's holders counted only among them. The detail MUST print it as a
percentage, whole from 10% up and to one decimal below, with "{0} of {1} tracked players", and its color MUST be the
rarity scale read at the share of tracked players who do not hold it (see THEME-006). The two counts MUST be at most an
hour old. "Who has it" MUST list, by name, the public holders (see VISIBLE-001) standing on the rung: holders of the
title who hold no higher rung of the same rail, so a holder who has climbed into the next band of a PUMBILITY ladder
still stands on the band they left. It MUST then say "{0} more keep their profile private." for private holders standing
there, who are counted and never named, and "+{0} others have climbed higher on this ladder." for those who hold a
higher rung. Public holders MUST be listed by name, and on a [P.B] rung of Phoenix 2 strongest pool first (TITLE-021).
With no public holder standing there it MUST say "Everyone who holds this keeps their profile private." when some are
private, and otherwise "Nobody here holds this title yet." The viewer's own row MUST be marked.

#### Scenario: the climbers are counted, not listed
- **GIVEN** on Phoenix PlayerOne holds `Intermediate Lv. 1` alone, and PlayerTwo holds it and `Intermediate Lv. 2`, both with public profiles
- **WHEN** a visitor opens `Intermediate Lv. 1`
- **THEN** "Who has it" lists PlayerOne
- **AND** it says "+1 others have climbed higher on this ladder."

### Requirement: TITLE-019 A chart title shows its chart
A title that names one chart MUST show, in its detail, the chart as the site's chart card, with a signed-in player's
record on it and its pass or break border, and as its last line "Needs" with the grade and "or better", or "Any clear"
for a title any record that is not broken earns. Tapping the card MUST open the chart's details over the detail (see
DETAILS-001), and closing them MUST return to the title. A title whose chart is not in the catalog, and a one-off that
names its chart only in its requirement text, MUST show its requirement text instead.

#### Scenario: a boss breaker
- **GIVEN** PlayerTwo has no record on 1948 D29 on Phoenix 2
- **WHEN** they open `[PHOENIX] DOUBLE BOSS BREAKER`
- **THEN** the detail shows the 1948 D29 card with "Needs" "Any clear"

### Requirement: TITLE-020 Suggested level for a PUMBILITY rung
On a PUMBILITY rung, "Suggested level" MUST name, for each of SSS+, SS and AAA, the lowest folder from level 10 up
whose fifty charts, every one at that grade on a Talented Game plate and priced by Phoenix 2's formula, reach the
rung's threshold: a singles folder for an [S] rung, a doubles folder for a [D] rung, and both for a [P.B] rung. Grades
that land on the same folders MUST read as one row, "at {grade} or better" with the lowest of them; a grade no folder
serves MUST name the top folder with "still isn't enough at {grade}"; and the block MUST end "Fifty charts, TG plate."
It MUST be the same for every viewer, and leave out a rung no folder reaches at any of the three grades.

#### Scenario: an easy rung
- **GIVEN** a visitor on Phoenix 2
- **WHEN** they open `[S] INTERMEDIATE LV.1`
- **THEN** "Suggested level" reads one row, S10 "at AAA or better"

### Requirement: TITLE-021 A gem rung's levels
On a [P.B] rung of Phoenix 2, Rise or Rise Arcade, a signed-in player with a pool above 0 MUST see "Where you stand": the
level their merged pool stands on (TITLE-005), named by its gem without "[P.B]" and then "LV.n", or
"Unranked", its range, and "{0} to next level", the distance written the way a PUMBILITY gain is (see RATING-015), below the capstone; their bar MUST
mark the gem's level starts. "Who has it" MUST group the holders standing on the gem by the level their merged pool
stands on, strongest level first, each group with its badge, "LV.n", its start and its count, or "—" when empty, each
holder printed with their pool, whole; a holder whose pool stands outside the gem MUST be shown in the gem's nearest
level, and a holder with no pool in a list after the groups. Holders carry their pool on Phoenix 2 only, so on Rise and
Rise Arcade every holder is in that list.

#### Scenario: two holders on DIAMOND
- **GIVEN** on Phoenix 2 PlayerThree's merged pool is 17,450 and PlayerFour's is 17,050, both holding `[P.B] DIAMOND` and no higher gem
- **WHEN** a visitor opens `[P.B] DIAMOND`
- **THEN** PlayerThree is listed under LV.3 and PlayerFour under LV.1

### Requirement: TITLE-022 Titles are written as the game writes them
A title's name, category and requirement text MUST read as the mix's list writes them, in English, in every language;
the page's own words around them MUST follow the page's language.

#### Scenario: a Korean reader
- **GIVEN** a visitor reading in Korean, on Phoenix 2
- **WHEN** they open `/Titles`
- **THEN** `[S] INTERMEDIATE LV.1` reads in English, in a section headed in Korean

### Requirement: TITLE-023 Rise's skill tracks follow Skill Up
Rise's list MUST hold the ten skill tracks in the table, one for each of RISE's Skill Up skills on each chart type. A
track MUST have one rung per Skill Up stage, in the game's stage order, each naming the mix its stage unlocks, and end
on its `EXPERT`. A rung MUST be named for its track and its place on it, and `SPECIALIST` MUST stand on no track.

| Track | Rungs | First | Last |
|---|---|---|---|
| `RUN & STAIR S` | 15 | Pumpnia: Final Approach S13 | Gamma Spectrum S24 |
| `DRILL & JACK S` | 15 | Guitar Reverie S13 | Aragami's Puppet Theater S25 |
| `BRACKET & JUMP S` | 15 | Supernova Gambit S14 | Severed Strings S25 |
| `LONGNOTE S` | 15 | Siege of the Moon Palace S14 | Gamma Dynamo S24 |
| `MIX S` | 15 | Release S13 | Return to 1948 S26 |
| `RUN & STAIR HD` | 10 | Alice's Waypoint HD14 | Godchaser HD26 |
| `DRILL & JACK HD` | 10 | Watchers of the Moon Palace HD14 | Puppet Myth HD26 |
| `BRACKET & JUMP HD` | 10 | Frequency of Misfortune HD15 | Reborn in A HD26 |
| `LONGNOTE HD` | 10 | Baroque Halloween HD14 | Origin of Gamma HD26 |
| `MIX HD` | 10 | Heart of April HD15 | Curtain Fall: 1948 HD28 |

#### Scenario: the first stage of a track
- **GIVEN** Guitar Reverie S13 is the mix the first Drill & Jack stage on 5K unlocks
- **WHEN** a visitor whose mix in view is Rise opens `[DRILL & JACK S] LV.1` on `/Titles`
- **THEN** its detail shows the Guitar Reverie S13 card with "Needs" "Any clear"
