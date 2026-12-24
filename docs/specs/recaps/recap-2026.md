---
prefix: Y26
---
# The 2026 recap - its slides, in order, and what decides the words on each

## Purpose

The 2026 recap tells a player their own year of Pump It Up, on every mix, in a deck of slides and one card to share:
what kind of year it was and what type of player they are. A slide is there only for the players it's true for. The
words are fun and exaggerate on purpose; the numbers in them are right. This spec says which slides there are and what
decides what each says. What every recap shares, from when it's worked out to who may open it, is the recaps spec's
(see DECK-001).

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
