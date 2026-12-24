---
prefix: Y26FLAG
---
# The 2026 recap's flags and communities - what a group is best at, and who is in it

## Purpose

The 2026 recap puts a player among other people: everybody under the flag of their country, and the members of a
community they belong to. It says what each group is best at, shows its people by name wherever the viewer may see
them, and asks once for what is missing. Behind the slides are every board, everybody by name, and a page for each
person. This spec says what those slides and pages show. Who may be named is the recaps spec's (see DECK-014), and
communities themselves have their own (see CMTY-001).

## Requirements

### Requirement: Y26FLAG-001 The flag, and what it's best at
The slide MUST name the country on the player's account over its flag. For a flag with five players or more it MUST
say, by name, up to three boards the flag is first at among all such flags; when it's first at none, up to three it's
in the top three at; and when there are none of those either, that it's one of how many. Each board named MUST show
the flags around it with their figures. It MUST add "{0} of the world's boards carry your name." for a player whose
own tag is on three official chart boards or more in the latest finished week (see SWEEP-011).

#### Scenario: first at one thing, second at two
- **GIVEN** PlayerOne's flag is first of 18 at K-Pop and second at two other boards
- **WHEN** they open their recap
- **THEN** the slide names K-Pop alone

### Requirement: Y26FLAG-002 A flag with a few players
A flag with fewer than five players on Phoenix 2 MUST have no place on any board. The slide MUST say no more than how
many there are, the player being one of them, or "You're the only one here under this flag. So far.".

#### Scenario: the first of a country
- **GIVEN** nobody else with PlayerTwo's country on their account plays Phoenix 2
- **WHEN** they open their recap
- **THEN** the slide reads "You're the only one here under this flag. So far."

### Requirement: Y26FLAG-003 Who's under the flag
A slide about its people MUST follow when ten or more players under the flag have a type that isn't the player's. It
MUST name the three most common of those types with how many players each, and read "You know {0} of them." when the
player shares a community players made with three or more of the others, and "You're one of {0}." otherwise. For
anybody else looking it MUST read the second (see DECK-015).

#### Scenario: a big flag, few acquaintances
- **GIVEN** 40 players are under PlayerThree's flag, 25 with a type other than theirs, and PlayerThree shares a community with two of them
- **WHEN** they open their recap
- **THEN** the slide reads "You're one of 40."

### Requirement: Y26FLAG-004 The community, with everybody in it
The slide MUST be shown to a player who belongs to a community players made, never World or a country's, where
somebody else plays Phoenix 2. It MUST show its name, how many of its players play Phoenix 2, and its people around
the player, those the viewer may see by name and picture (see DECK-014). It MUST say up to two boards the community is
first at among communities, or in the top three at when it's first at none, leaving out what the slide of the flag has
said; and with neither, the most common type other than the player's, when three or more there have it.

#### Scenario: what the flag has said
- **GIVEN** the slide of PlayerFour's flag names K-Pop, and their community is first at K-Pop and at Title charts
- **WHEN** they open their recap
- **THEN** the slide of their community names Title charts alone

### Requirement: Y26FLAG-005 A private community's name is for its members
A Private community (see CMTY-006) MUST be named to its members alone. Anybody else MUST read "Your community" where a
recap would name it, and on a board, where the player reads "A private community" for one they aren't in, anybody else
MUST read "A community".

#### Scenario: a visitor
- **GIVEN** public PlayerFive's recap shows Example Crew, a Private community
- **WHEN** a visitor who isn't in it opens the recap
- **THEN** the slide reads "Your community"
- **AND** the name Example Crew is nowhere in the page

### Requirement: Y26FLAG-006 Pick a flag, find your people
A player with no country on their account, in no community Y26FLAG-004 shows, or neither, MUST see one slide that asks
for what is missing, once, as the table says. It MUST NOT be shown to anybody else looking.

| Missing | Its title | It leads to |
|---|---|---|
| both | "Pick a flag, find your people." | `/Account` |
| the flag | "Pick a flag." | `/Account` |
| the community | "Find your people." | `/Communities` |

#### Scenario: a flag and no community
- **GIVEN** PlayerSix has a country on their account and belongs to World and that country's community alone
- **WHEN** they open their recap
- **THEN** the slide reads "Find your people." and leads to `/Communities`

### Requirement: Y26FLAG-007 Every board
The page behind both slides MUST list every board of the flags and of the communities, the one where the player's own
stands best first, each with its first five and always the player's own flag or community, wherever it stands, its
place and figure included, and what the board counts. A player whose flag or community isn't ranked MUST see the other
kind alone.

#### Scenario: twelfth at Hardmode
- **GIVEN** PlayerSeven's flag is 12th at Hardmode
- **WHEN** they open Hardmode among the boards of the flags
- **THEN** it shows the first five and, under them, their flag as 12th

### Requirement: Y26FLAG-008 Everybody, by the way they play
Behind the community, and behind the people under the flag, MUST be a page with everybody in it by type: how many of
each, and those the viewer may see by name and picture, each opening their page (see Y26FLAG-009); the others MUST be
counted under their type.

#### Scenario: five Grinders, two of them in sight
- **GIVEN** Example Crew has five Grinders, and a visitor may see two of them
- **WHEN** the visitor opens everybody in Example Crew
- **THEN** two are named under "5 Grinders", with "and 3 more"

### Requirement: Y26FLAG-009 One person's page
Wherever a recap names somebody, choosing them MUST open a page with their name and picture, the flag and the
community they share with the player, their type and kind of year, the badges and achievements both have, and what
else they have, the rarest first; and one story, a chart and what happened on it, when they have one. It MUST show
nothing else of their recap.

#### Scenario: something to ask about
- **GIVEN** PlayerEight has played Conflict D21 14 times with a best of 996,020
- **WHEN** PlayerNine, who shares Example Crew with them, opens PlayerEight's page in their own recap
- **THEN** it asks about Conflict D21, with the 14 plays and the 996,020
