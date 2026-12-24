---
prefix: Y26
---
# The 2026 recap - its slides, in order, and what decides the words on each

## Purpose

The 2026 recap tells a player their own year of Pump It Up, on every mix, in a deck of slides. A slide is there only
for the players it's true for. The words are fun and exaggerate on purpose; the numbers in them are right. This spec
says which slides there are and what decides what each says. What every recap shares, from when it's worked out to who
may open it, is the recaps spec's (see DECK-001).

## Requirements

### Requirement: Y26-001 The slides keep one order, and each is there only for whom it's true
The deck MUST hold the slides below in this order, each only for the players the table gives, and MUST NOT leave a gap
or a word where one is missing. Plays, unless a rule says otherwise, are those on Phoenix 2 (see DECK-002).

| Slide, in this order | Who gets it |
|---|---|
| the cover (see Y26-002) | everybody |
| "Goodbye, Phoenix" (see Y26-003) | a player who has moved on from Phoenix |

#### Scenario: fifty plays and no more
- **GIVEN** PlayerOne has 50 plays on Phoenix 2, has passed 12 charts on Phoenix, and has no fail on any chart
- **WHEN** they open their recap
- **THEN** it has the cover
- **AND** not "Goodbye, Phoenix"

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
