---
prefix: Y26OTHER
---
# The 2026 recap for everybody else - newcomers, one game alone, no 2026 at all, and visitors

## Purpose

Not everybody has a year on Phoenix 2 behind them. Somebody new to PIU Scores is welcomed with what their first import
brought, and somebody who only played Phoenix, or only Rise, has a deck made from that game alone. Whoever has no
recap reads one page that says why and what would change it, and whoever looks at somebody else's is invited to get
their own. This spec says who gets which of these, and what they say. The slides everybody shares are the recap's own
spec's (see Y26-001), and which kind of year each gets is the types' and years' (see Y26TYPE-009).

## Requirements

### Requirement: Y26OTHER-001 Who is new
A player MUST count as new when they were first seen on 1 July 2026 or later (see Y26TYPE-014) and imported Phoenix 2 on
two days or fewer before the year ends (see DECK-001). A new player MUST get the welcome of Y26OTHER-003 to Y26OTHER-005 in place of
the cover.

#### Scenario: an old player's first Phoenix 2 import
- **GIVEN** PlayerOne was first seen in 2024 and imports Phoenix 2 for the first time in January 2027
- **WHEN** they open their recap
- **THEN** it opens with the cover, not with a welcome

### Requirement: Y26OTHER-002 For a new player everything an import brings counts
Until the 2026 recap is final, a new player's MUST also take the plays and scores their imports bring from after the
time it covers (see DECK-001), as if they were of 2026.

#### Scenario: the first Saturday of January
- **GIVEN** PlayerTwo plays Pump for the first time on 9 January 2027 and imports 14 plays that evening
- **WHEN** their recap is worked out
- **THEN** all 14 plays are in it

### Requirement: Y26OTHER-003 Welcome to PIU Scores
The first slide of a new player MUST read "Welcome to PIU Scores" with their name, and "{0} player through the door.",
their place among everybody ever seen on the site by the day they were first seen.

#### Scenario: a number at the door
- **GIVEN** 812 players were first seen before PlayerThree
- **WHEN** they open their recap
- **THEN** it reads "813th player through the door."

### Requirement: Y26OTHER-004 Your name got here first
A new player whose name was on an official board, a chart's or a PUMBILITY one, before their first import MUST read
"Your name got here first.", with how many boards had it in the last finished week before that import (see SWEEP-011).
Their best place then or since MUST be added when it's 60th or better, with its chart when it's their place in the
world (see DECK-011). A row PIU Scores added itself MUST NOT count (see SUPPL-007).

#### Scenario: only a row we added
- **GIVEN** before PlayerFour's first import the only row with their name was a supplemented one
- **WHEN** they open their recap
- **THEN** it doesn't say that their name got here first

### Requirement: Y26OTHER-005 What you walked in with
A new player MUST read what they brought, as the table says, under "What you walked in with", or under "Undefeated."
when they have fewer than 20 plays on Phoenix 2 and every one was a pass.

| They played | It says |
|---|---|
| Phoenix 2 | their plays, and since when, from the first dated one; how many charts they've passed, by name when there are four or fewer, each with a score; and the charts they've passed on Rise, or else their titles when they hold five or more |
| Phoenix alone | how many charts they've passed there; and the same last line |
| Rise alone | how many charts they've passed there, by name when there are four or fewer, each with a score; and their Perfect Games when they have one |

#### Scenario: three songs
- **GIVEN** PlayerFive's first import brought three plays, all passes: Slam S5, Repentance S6 and Versailles S7
- **WHEN** they open their recap
- **THEN** the slide reads "Undefeated.", three plays, and the three charts by name

### Requirement: Y26OTHER-006 Ahead of this many people
A player on Phoenix 2 who is new or has fewer than 50 plays there, and one who only played Phoenix this year, MUST read
on how many people they're ahead of on one chart (see DECK-012), with that chart and their score, from ten people up.
The slide MUST be titled "Already ahead of {0} people." for a new player of Phoenix 2, and "Ahead of {0} people." for
everybody else.

#### Scenario: a first evening
- **GIVEN** new PlayerSix has three plays, and their 931,000 on Slam S5 beats 24 players'
- **WHEN** they open their recap
- **THEN** it reads "Already ahead of 24 people."

### Requirement: Y26OTHER-007 A year on Phoenix alone
A player with a score on Phoenix this year and none on Phoenix 2 MUST have a deck without a type, a badge, an
achievement or The Whole Set, because best scores don't show how somebody plays. Beside their kind of year "You scored
{0} charts this year." MUST be said only from ten charts up, when the last day in their Phoenix rating history before
2026 falls from October to December 2025, and never to a new player or for The Debut or The Crossover. More from your
year MUST have two doors for them and take both: "Who's Got Player 2?" from five co-ops passed on Phoenix, and "Third
Cabinet's the Charm" from five charts passed on XX and Phoenix.

#### Scenario: scores nobody can date
- **GIVEN** PlayerSeven's Phoenix rating history ends in June 2025 and goes on with an import in April 2026 that saved 210 scores without a date
- **WHEN** they open their recap
- **THEN** it doesn't say how many charts they scored this year

### Requirement: Y26OTHER-008 A year on Rise alone
A player with a score on Rise or Rise Arcade this year and none on Phoenix or Phoenix 2 MUST have a deck made from Rise:
the cover or the welcome over a keyboard, their kind of year, their hardest pass, the slide of Y26-011 when one of its
first two forms fits them, the older mixes from ten up, their flag, who's under it and their community, the card and
what comes next, and no type, badge, achievement, More from your year or Whole Set. The Debut MUST add "You're the {0}
player to bring Rise scores.", the slide of the older mixes how many Rise has songs from, and their community how many
of its players are on Rise.

#### Scenario: a keyboard and nothing else
- **GIVEN** PlayerEight has never had a pad score and has passed 40 charts on Rise since October, the 31st player here to bring Rise scores
- **WHEN** they open their recap
- **THEN** their year is The Debut, with "You're the 31st player to bring Rise scores."
- **AND** nothing in it speaks of a pad

### Requirement: Y26OTHER-009 A Rise song list counts for the year it came in
What the PIU Scores Watcher read off Rise's song list, which carries the day it was sent and not the day a chart was
played, MUST count for 2026 when it was sent before the recap is final, whatever its date says. What a recap says
about it MUST NOT say that it was played this year.

#### Scenario: a list sent in January
- **GIVEN** PlayerNine opens the PIU Scores Watcher for the first time on 12 January 2027, and it sends 60 bests off the song list
- **WHEN** their recap is worked out
- **THEN** the 60 charts are in it

### Requirement: Y26OTHER-010 Your hardest pass
A player who only played Phoenix, or only Rise, this year MUST read their hardest pass there: the highest level, then
the best score, over everything on record and co-ops aside.

#### Scenario: from an older year
- **GIVEN** PlayerTen passed Napalm S19 on Phoenix in 2023 and nothing harder since
- **WHEN** they open their recap
- **THEN** "Your hardest pass" names Napalm S19 and its score

### Requirement: Y26OTHER-011 The card of a year on one game
The card of a player who only played Phoenix, or only Rise, this year MUST lead with their kind of year and be backed
up by the first three of its column that they have, no song twice, read from everything on record.

| Order | Phoenix alone | Rise alone |
|---|---|---|
| 1 | their hardest pass | their top scores here (see Y26-011) |
| 2 | the people they're ahead of on one chart, from ten up | their hardest pass |
| 3 | their Perfect Games on singles and doubles, or their best score when they have none | their Perfect Games, from two up |
| 4 | how many charts they've passed | the chart with the most notes they passed with one Miss and no Bad |
| 5 | | how many charts they've passed |

#### Scenario: no Perfect Game yet
- **GIVEN** PlayerEleven only played Phoenix this year, is ahead of 40 people on one chart and has no Perfect Game
- **WHEN** they reach the card
- **THEN** it's backed up by their hardest pass, the 40 people and their best score

### Requirement: Y26OTHER-012 What comes next
A player who only played Phoenix, or only Rise, this year MUST end on what comes next, as the table says. It MUST NOT
be shown to anybody else looking.

| The player | It reads | It leads to |
|---|---|---|
| is new, on Phoenix alone | "From here on, every play counts." and "Import after every session and you keep them all." | Import Scores |
| is new, on Rise alone and with no pad score on record | "From here on, every play counts." and "With the PIU Scores Watcher open, each one comes in by itself." | their player page, because Rise has nothing to import |
| anybody else | "Phoenix 2 is waiting." and "Play it 50 times and this can tell you what kind of player you are." | Import Scores, with Phoenix 2 made the mix in view |

#### Scenario: an old hand
- **GIVEN** PlayerTwelve has played Phoenix since 2023 and no Phoenix 2
- **WHEN** they reach the last slide
- **THEN** it reads "Phoenix 2 is waiting."

### Requirement: Y26OTHER-013 "The pad's all yours." for an account with nothing on record
Until the recap is final, a player with no score at all, or not one passed chart on any mix, MUST find one page in place
of a recap: "The pad's all yours.", "One import fills this in. It takes about a minute." and what a first import usually
brings, which is what the player in the middle has of those who have imported Phoenix 2 on a single day, with "Import my
scores", which opens Import Scores with Phoenix 2 made the mix in view, and "I play RISE", which opens it with Rise made
the mix in view, where the PIU Scores Watcher is offered (see IMPORT-004).

#### Scenario: twelve fails
- **GIVEN** PlayerThirteen has twelve plays, every one a fail, and no pass anywhere
- **WHEN** they open their recap
- **THEN** they read "The pad's all yours.", not a deck

### Requirement: Y26OTHER-014 "Right where you left them." for a year with nothing in it
Until the recap is final, a player who has passed a chart and has no score of the time it covers MUST find one page:
"Right where you left them.", how many charts they've passed on Phoenix, their Perfect Games among them when there are
any, the hardest of those charts with its score, and "Import once, and your 2026 fills in.", with "Import my scores",
which opens Import Scores with Phoenix 2 made the mix in view. A player with nothing on Phoenix MUST read it without
the numbers. It MUST NOT link to an older recap.

#### Scenario: XX and nothing since
- **GIVEN** PlayerFourteen has 300 XX passes and nothing on any later mix
- **WHEN** they open their recap
- **THEN** they read "Right where you left them." and no number of Phoenix passes

### Requirement: Y26OTHER-015 "You're early for 2027." once 2026 is closed
Once the recap is final, every player without one MUST find one page, whatever they have on record: "You're early for
2027." and "The 2026 recap closed on January 31.", then, with plays from 2026, "Your {0} plays are here to stay, and
everything from now on counts for the next one.", with a single one "Your first play is here to stay, and everything
from now on counts for the next one.", and with none "Everything from now on counts for the next one.". It MUST lead
to their player page when they have such plays, and to Import Scores, with Phoenix 2 made the mix in view, when they
don't.

#### Scenario: a first import in February
- **GIVEN** PlayerFifteen imports for the first time on 6 February 2027, with 120 plays from 2026
- **WHEN** they open `/Recap/2026`
- **THEN** it reads "You're early for 2027." and that their 120 plays are here to stay

### Requirement: Y26OTHER-016 A page without a recap turns into one
A player whose scores make a recap that hasn't been worked out yet MUST find "The pad's all yours." with "Your scores
are in. Your recap shows up here by itself, usually within a minute." and "See my scores", which leads to their player
page. A player who has this page or one of those of Y26OTHER-013 and Y26OTHER-014 open when their first recap is worked
out MUST see the page turn into it by itself, without opening it again: within the minute DECK-021 gives, or after the
run it sets off for everybody.

#### Scenario: importing in another tab
- **GIVEN** PlayerSixteen has "The pad's all yours." open, and starts their first import in another tab
- **WHEN** the import is done and their recap has been worked out (see DECK-021)
- **THEN** the page they left open shows their recap

### Requirement: Y26OTHER-017 "Your turn." is the last slide for anybody else looking
Anybody looking at somebody else's recap MUST get "Your turn." as its last slide, with "What kind of player are you?"
and one thing to press: "Sign in", with "Sign in and import once. It takes about a minute.", for a visitor who isn't
signed in, leading to `/Login` and back to `/Recap/2026`; and "Open mine", with "Your own 2026 is one step away.", for
a signed-in player, leading to `/Recap/2026` (see DECK-022).

#### Scenario: a friend's link
- **GIVEN** PlayerSeventeen is signed in and opens public PlayerEighteen's recap
- **WHEN** they reach the last slide
- **THEN** it reads "Your turn." with "Open mine"

### Requirement: Y26OTHER-018 "{name} sat this one out."
Anybody who opens the address of a public player without a recap MUST read "{0} sat this one out." with the player's
name, then "No 2026 recap here yet." and "One import would change that.", or once the recap is final "No 2026 recap
here." alone, with a way to the player's page, and "Your turn." after it. It MUST NOT say whether the player has any
score.

#### Scenario: before the year is closed
- **GIVEN** public PlayerNineteen has no score at all
- **WHEN** a visitor opens their recap in January 2027
- **THEN** it reads "PlayerNineteen sat this one out.", "No 2026 recap here yet." and "One import would change that."

### Requirement: Y26OTHER-019 Without dates nothing is said about days
A player with no dated play MUST read nothing about days, times or sessions, and no slide MUST stand empty or hold a
line with its number missing because of it. For a player with a date on fewer than 70% of their plays "Where the time
went" MUST be left out, and the badges about days and sessions can't carry their type (see Y26TYPE-002); everything
else MUST use the dates there are.

#### Scenario: a year from a spreadsheet
- **GIVEN** PlayerTwenty uploaded 600 scores on Phoenix 2 from a spreadsheet and has never imported
- **WHEN** they open their recap
- **THEN** it has a kind of year, a type and a card
- **AND** nothing in it names a day, a time or a session
