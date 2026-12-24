---
prefix: Y26
---
# The 2026 recap - its slides, in order, and what decides the words on each

## Purpose

The 2026 recap tells a player their own year of Pump It Up, on every mix, in a deck of slides and one card to share:
what kind of year it was and what type of player they are, the chart that beat them, the older mixes, their co-ops,
their flag and their community. A slide is there only for the players it's true for. The words are fun and exaggerate
on purpose; the numbers in them are right. This spec says which slides there are and what decides what each says. What
every recap shares, from when it's worked out to who may open it, is the recaps spec's (see DECK-001).

## Requirements

### Requirement: Y26-001 The slides keep one order, and each is there only for whom it's true
The deck MUST hold the slides below in this order, each only for the players the table gives, and MUST NOT leave a gap
or a word where one is missing. Plays, unless a rule says otherwise, are those on Phoenix 2 (see DECK-002). Where a
rule picks one of several songs, charts, artists or types and two fit it alike, it MUST be the first by name.

| Slide, in this order | Who gets it |
|---|---|
| the cover (see Y26-002) | everybody |
| "Goodbye, Phoenix" (see Y26-003) | a player who has moved on from Phoenix |
| their kind of year (see Y26-004) | everybody |
| their type (see Y26-005) | a player with 50 plays or more |
| "Too early to call." (see Y26-006) | a player with 1 to 49 plays |
| "The chart that would not die" (see Y26-008) | a player with five fails or more on one single or double |
| on Rise (see Y26-011) | a player with five charts or more passed on Rise |
| the older mixes (see Y26-009) | a player whose songs come from enough of them |
| their co-ops (see Y26-010) | a player with a [CO-OP] title, or five co-ops passed |
| their flag, and who's under it (see Y26FLAG-001 to Y26FLAG-003) | a player with a country on their account; who's under it when enough others are |
| their community (see Y26FLAG-004) | a player in a community players made where somebody else plays Phoenix 2 |
| "Pick a flag, find your people." (see Y26FLAG-006) | a player with no flag, no such community, or neither |
| the card (see Y26-007) | everybody |

#### Scenario: fifty plays and no more
- **GIVEN** PlayerOne has 50 plays on Phoenix 2, has passed 12 charts on Phoenix, and has no fail on any chart
- **WHEN** they open their recap
- **THEN** it has the cover, their kind of year, their type and the card
- **AND** neither "Goodbye, Phoenix" nor "Too early to call."

### Requirement: Y26-002 The cover names the player and every game of their year
The cover MUST read "PIU Scores presents", "2026" and the player's name, then every mix they have a score on this
year, older ones included, the one with the most charts first, and a button that leads on: "Step on", on a dance pad.
For a player who only played Rise this year, and for one whose year is The Crossover, it MUST be a keyboard with
"Press on".

#### Scenario: two games
- **GIVEN** PlayerTwo has scores on 210 charts on Phoenix 2 and 64 on Phoenix this year
- **WHEN** they open their recap
- **THEN** the cover reads "Phoenix 2. Phoenix."

### Requirement: Y26-003 Goodbye, Phoenix
The slide MUST be shown to a player of Phoenix 2 with 50 or more charts passed on Phoenix who has moved on: ten or
more dated plays on Phoenix 2 since their last one on Phoenix. Where one of the two games has no dated play of theirs,
the passes MUST be enough. It MUST say how many passed charts they left behind and "Phoenix 2 started you at zero.",
and MUST name the day and the chart of their last dated play on Phoenix when there is one and Phoenix 2 still has the
chart, with the year when it wasn't 2026.

#### Scenario: a last song that's gone
- **GIVEN** PlayerThree has passed 415 charts on Phoenix, and their last dated play there was on a chart Phoenix 2 doesn't have
- **WHEN** they open their recap, 40 dated plays on Phoenix 2 later
- **THEN** the slide reads "415 passed charts left behind."
- **AND** names no song

#### Scenario: somebody who went back
- **GIVEN** PlayerFour played Phoenix 2 in August and has played only Phoenix since
- **WHEN** they open their recap
- **THEN** there is no "Goodbye, Phoenix"

### Requirement: Y26-004 The kind of year, and what happened in it
The slide MUST name the player's kind of year, one of the thirteen in the table, with its lines in the player's own
numbers. It MUST say how rare it was, as "One in {0} players had this kind of year.", "Only {0} players had this kind
of year." when fewer than 20 had, or "Nobody else had this kind of year.", and MUST open a page with what the kind
means, how many players had it, who the player knows that had it too (see DECK-014), and all thirteen with how many
had each.

| Kind of year | Its lines |
|---|---|
| The Rebuild | how many of their Phoenix passes they've passed again on Phoenix 2, and how many of those came out better, when any did |
| New Ground | "You left the old charts behind.", and how many of the charts they passed on Phoenix 2 they had never passed on Phoenix; for a year on Phoenix alone, how many they passed for the first time |
| The Upgrade | how many old charts they replayed, and on how many they beat their old score; for a year on Phoenix alone, how many old scores they beat |
| The Breakthrough | their hardest singles pass before and now, or their hardest doubles pass, whichever rose more and singles when they rose alike, with the first chart they passed at the new level; for a year on Phoenix alone, the two levels |
| The Grudge Match | "One chart took over.", and that chart with its fails and passes |
| The Comeback | how many days they were away from both Phoenixes, the day they were back, and their plays on both since |
| The Climb | the level they started at and the one they finished at; for a year on Phoenix alone, their competitive level then and now, to one decimal |
| The Marathon | "You were on a pad {0} days." |
| The Debut | "Your story here starts this year.", with their first dated play and its day when there is one; or "This is the year you really got going." |
| The Cameo | how many songs they stopped by Phoenix 2 for, in how many sessions when any is dated; and from 20 Phoenix passes on, how many of those say they know their way around |
| The Holdout | "Phoenix 2 came out. You stayed.", and their plays on Phoenix since and over how many days, or the day they were last seen there |
| The Last Dance | the month they were last seen on Phoenix, "before Phoenix 2 came out" for a day before 25 June 2026 and "just as Phoenix 2 came out" from then on; and from ten charts on, "{0} passed charts, right where you left them." |
| The Crossover | "You moved from the pad to the keyboard.", and their charts on Rise, either more than on both Phoenixes together or with none on a pad this year |

#### Scenario: nothing came out better
- **GIVEN** PlayerFive's year is The Rebuild, with 61 old charts passed again and none of them with a higher score
- **WHEN** they open their recap
- **THEN** the slide reads "You've won back 61 old passes." and says nothing of better ones

#### Scenario: an old pass on a chart that's gone
- **GIVEN** PlayerSix's hardest single on Phoenix was an S22 that Phoenix 2 doesn't have, and their hardest on Phoenix 2 is Iolite Sky S23, the first S23 they passed there
- **WHEN** their year is The Breakthrough
- **THEN** the slide reads "Your hardest singles pass on Phoenix was S22. Now it's S23: Iolite Sky."

### Requirement: Y26-005 The type, and why
The slide MUST name the player's type, one of sixteen, with one line for the habit it rests on, that habit in the
player's own numbers, and "{0} of {1} players are one.", counted among everybody who has a type. A Wild Card whose
type rests on no habit MUST read "No pattern anyone could name.", with how many songs they passed, by how many artists
they played, and the lowest and the highest level they passed, co-ops aside. The slide MUST open a page that says why:
each habit of the type the player has, with what it means, its number, and what share of the players it's measured for
they're ahead of, "Hardly anybody does this more than you." above 99%; who the player knows of the same type (see
DECK-014); and all sixteen with how many players each.

#### Scenario: a masher
- **GIVEN** PlayerSeven is a Pump Mashter with 1.6 times the usual Bads and 0.7 times the usual Misses on hard first passes, one of 12 among 230 players with a type
- **WHEN** they open their recap
- **THEN** the slide reads "When a chart gets too fast, you stomp through it.", "On hard first passes: 1.6 times the usual Bads, 0.7 times the usual Misses." and "12 of 230 players are one."

### Requirement: Y26-006 Too early to call
A player with 1 to 49 plays on Phoenix 2 MUST read "Too early to call." and "{0} more plays and you'll have one." in
place of a type, and MUST have a type the first time their recap is worked out with 50 plays or more.

#### Scenario: six to go
- **GIVEN** PlayerEight has 44 plays on Phoenix 2
- **WHEN** they open their recap
- **THEN** it reads "Six more plays and you'll have one."

### Requirement: Y26-007 The card
The card MUST lead with the player's type and its line, their kind of year under it, and MUST lead with the kind of
year when there is no type or the type is Wild Card. Below them it MUST show up to three lines that back it up, each
with a name and what the player did, a chart by name where there is one. It MUST carry the player's name and picture,
MUST NOT set a number of theirs beside a higher one of other people's, and MUST NOT show two things that contradict
each other. A line with a page behind it MUST open it.

#### Scenario: a Wild Card
- **GIVEN** PlayerNine's type is Wild Card and their year The Grudge Match
- **WHEN** they reach the card
- **THEN** it leads with The Grudge Match and "One chart took over."
- **AND** doesn't say Wild Card

### Requirement: Y26-008 The chart that would not die
The slide MUST be shown to a player with five fails or more on one single or double, except when their year is The
Grudge Match, which tells it already. It MUST name the chart with the most fails, how many there were and how many
times the player has passed it, and "It's still waiting." when they never have. Here and for The Grudge Match, a run
the player stopped on purpose MUST NOT count as a fail, and neither MUST one where 5% of the notes or fewer were a
Perfect, a Great or a Good.

#### Scenario: nobody on the pad
- **GIVEN** PlayerTen has four fails on Vector S22 and a fifth run on it where 12 of 1,050 notes were hit
- **WHEN** their recap is worked out
- **THEN** that run isn't a fail, and there is no "The chart that would not die" for it

### Requirement: Y26-009 The older mixes, in one of three forms
The slide MUST take the first form in the table that fits. The older mixes are those before Phoenix that Phoenix 2
still has a song from, The 1st Dance Floor to XX, and a song MUST count for the mix it first appeared in. The pair of
songs MUST come from one UTC day on Phoenix 2: the day's first song from the oldest mix and its first from the newest,
on the day where those lie most years apart, then where they were played closest together. The first and the last form
MUST tell such a pair too, from eight years apart; how many minutes lay between MUST be told when it was 90 or fewer.

| Form | When | It says |
|---|---|---|
| "Every Pump Since 1999" | songs played this year on Phoenix or Phoenix 2 come from all the older mixes but three at most, The 1st Dance Floor's among them | how many of how many, and which ones are missing |
| "Time Machine" | two songs 15 years or more apart, played on one day | the two songs and their years |
| "Songs from {0} older Pumps" | the songs come from ten older mixes or more | how many older mixes are still in the game |

#### Scenario: three missing
- **GIVEN** PlayerEleven played songs from 19 of the 22 older mixes this year, all but The Rebirth, Exceed 2 and Zero
- **WHEN** they open their recap
- **THEN** the slide is "Every Pump Since 1999" and reads "The Rebirth, Exceed 2 and Zero would finish the set."

#### Scenario: a year without dates
- **GIVEN** PlayerTwelve's scores have no dates, and their songs come from 14 older mixes
- **WHEN** they open their recap
- **THEN** the slide is "Songs from 14 older Pumps", with no pair of songs

### Requirement: Y26-010 Their co-ops
The slide MUST be shown to a player who holds a [CO-OP] title on Phoenix 2 (see TITLE-002) or has passed five co-ops
or more there. With a title it MUST name the highest, how many of the mix's co-ops they've passed, and how many of the
players with a [CO-OP] title got that far, or how many there are when it's the first. Without one it MUST say how many
co-ops they've passed, how many there are, and how many points of CO-OP Rating the first title is away (see
RATING-006). It MUST show every rung of the ladder with how many players reached it, and how many co-ops for two,
three, four and five people the player has passed.

#### Scenario: before the first title
- **GIVEN** PlayerThirteen has passed five co-ops on Phoenix 2, holds no [CO-OP] title, and their CO-OP Rating is 640
- **WHEN** they open their recap
- **THEN** the slide reads "Five co-ops passed" and "The first [CO-OP] title is 360 points away."

### Requirement: Y26-011 On Rise, in one of three forms
The slide MUST be shown to a player with five charts or more passed on Rise or Rise Arcade, both counting together, in
the first form of the table that fits. A chart played both ways is one they've passed on a pad, on Phoenix or Phoenix
2, and on Rise, the better score of each side against the other's. A top score is one on a Rise chart, each of the two
modes apart, that nobody here has beaten, ties included, where three people or more have a score. In the first two
forms how many charts they've passed on Rise MUST be left out for a player whose year is The Crossover or who only
played Rise this year: another slide says it.

| Form | When | It says |
|---|---|---|
| "Your hands won.", "Your feet won." or "Too close to call." | five charts or more played both ways | how many each side won, on how many charts, with how many ties; the chart won by the most, among those where both scores are 800,000 or more when there are any; and on how many charts nobody here beats them, or how many they've passed on Rise when there are none |
| "Top score here on {0} charts.", or on the one, by its name | a top score | that nobody on PIU Scores has a better one, and how many charts they've passed on Rise |
| "Shoes off." | otherwise | how many charts they've passed on Rise, and the hardest of them with its score |

#### Scenario: four each
- **GIVEN** of PlayerFourteen's eight charts played both ways the feet win four and the hands four
- **WHEN** they open their recap
- **THEN** the slide reads "Too close to call." and names no chart

### Requirement: Y26-012 The page behind the Rise slide
"You on Rise" MUST list the charts played both ways with both scores, the winning side's first and its widest win on
top; the player's top scores, with how many others have a score on each; and how far they got: the charts passed, the
Perfect Games and the hardest chart. Each list MUST show up to 24 charts and say how many more there are.

#### Scenario: a long list
- **GIVEN** PlayerFifteen's hands won 130 charts and their feet two
- **WHEN** they open "You on Rise"
- **THEN** 24 of the hands' charts are listed, with "and 106 more"
