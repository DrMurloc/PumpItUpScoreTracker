---
prefix: CHOOSE
---
# Choosing charts - the level map

## Purpose

Where a page asks for several levels at once, a player picks them on a map of all of them: a bar for every folder of
the mix, and one stroke of a thumb says "S20 to S22". This spec says what a player can count on from that map, on
every page that has one, and how a set of levels is said in a line. What a page does with the levels, and which
filters it has beside them, is in that page's spec. What the map looks like and what can be set on it is on its page
in the storybook (see STORY-002). One folder alone is picked with the folder picker, which is not described here.

## Requirements

### Requirement: CHOOSE-001 Every folder is a bar as tall as its charts
The level map MUST have a bar for every folder of its mix that has a chart, as tall as the folder has charts, filled
as far as the filters leave them, with the number that is left. Singles MUST grow up from the level numbers, Doubles
MUST hang down from them, and Co-op MUST stand beside them by its number of players. A row the mix doesn't have MUST
NOT be there, nor a level above its highest.

#### Scenario: Arcade songs alone
- **GIVEN** D21 has 137 charts on Phoenix 2, and 121 of them have an Arcade song
- **WHEN** the page's filter asks for Arcade songs alone
- **THEN** the bar of D21 is as tall as before, is filled to 121 of 137, and says 121

#### Scenario: a mix of its own
- **GIVEN** RISE has Singles and Half-Doubles, no Co-op, and nothing above level 28
- **WHEN** a page shows the map of RISE
- **THEN** it ends at 28 and has two rows, the lower one called Half-Doubles

### Requirement: CHOOSE-002 A stroke picks from where it began to where it is
A finger or a mouse that moves sideways over a row MUST light every folder from where it came down to where it is, in
place of what was lit in that row, and MUST leave the other rows as they are. What is lit, the number of charts and
the levels in words MUST follow it without the server, and the page MUST hear of it once, when it lifts. Held past the
last level in view, it MUST bring more levels along. A finger that moves up or down MUST scroll the page and pick
nothing, and a stroke that is broken off MUST change nothing.

#### Scenario: 20 to 22
- **GIVEN** S15 to S18 and D21 are lit
- **WHEN** a player strokes from S20 to S22 and lifts their finger
- **THEN** S20, S21, S22 and D21 are lit
- **AND** the page heard of it once

#### Scenario: only scrolling
- **GIVEN** a finger comes down on the bar of S20
- **WHEN** it moves up by 200 pixels
- **THEN** the page scrolls, and what was lit is still lit

#### Scenario: broken off
- **GIVEN** S15 to S18 are lit, and a stroke from S20 has come as far as S23
- **WHEN** the player presses Escape before they let go
- **THEN** S15 to S18 are lit again, and the page heard of nothing

### Requirement: CHOOSE-003 A press changes one thing, and something is always lit
A press on the map MUST do what the table says, at once. The last folder that is lit MUST stay lit.

| A press on | What it does |
|---|---|
| a bar | turns its folder on or off |
| a bar, with Shift held | lights everything from the bar pressed before to this one |
| a level's number | turns that level on in every row in use, or off where all of them have it |
| the name of a row that isn't in use | lights it at the levels of the others, and for Co-op at any number of players |
| the name of a row in use | takes the row out |

#### Scenario: the same levels on both sides
- **GIVEN** S20 to S23 are lit and nothing else
- **WHEN** the player presses Doubles
- **THEN** D20 to D23 are lit as well

#### Scenario: the only one left
- **GIVEN** S20 is the only folder that is lit
- **WHEN** the player presses its bar
- **THEN** S20 is still lit

### Requirement: CHOOSE-004 Levels nobody chose make way
While the page only suggests levels, the first stroke or press on the map MUST take the place of all of them, in every
row. While the page asks for no level, every bar MUST be lit, and after the first stroke or press only what it picked.

#### Scenario: a suggestion
- **GIVEN** a page suggests S15 to S18, and nobody has touched its map
- **WHEN** a player strokes from D20 to D21
- **THEN** D20 and D21 are lit, and no Single is

### Requirement: CHOOSE-005 What is lit out of sight is marked
Where the whole map has more levels than room, it MUST open on the ones that are lit. An arrow at each end MUST lead
on, and MUST have a mark while something is lit that way. Where Co-op has no room beside the levels, its name MUST
turn the map over to its bars, and Singles or Doubles MUST turn it back. The name of a row that is lit on the side
turned away MUST have a mark.

#### Scenario: Co-op on a phone
- **GIVEN** S20 to S22 are lit on a screen 390 pixels wide
- **WHEN** the player presses Co-op
- **THEN** the bars for 2 to 5 players stand in place of the levels, and nothing new is lit
- **AND** the name of Singles has a mark

### Requirement: CHOOSE-006 One row of bars where there is little room
Where a page has little room, the map MUST be one row of bars over the level numbers, for the rows in use alone and
without their numbers of charts. A stroke on it, the level numbers included, MUST pick as it does on the whole map,
and what it lights MUST stand over the thumb in words, with the number of charts. Where there is a desk's room, the
whole map MUST show.

#### Scenario: under a thumb
- **GIVEN** the row of bars on a phone shows Singles 12 to 21
- **WHEN** a player strokes from 16 to 18 and holds still
- **THEN** "S16 to S18" stands over the thumb, with the number of charts in them

### Requirement: CHOOSE-007 One card from each level, or odds
Where the page deals cards, the map MUST offer "1 each" and "Odds", one of them on at most, while 2 to 30 folders are
lit. "1 each" MUST put a 1 on every lit bar. "Odds" MUST make each lit bar as tall as its share of the odds, MUST say
the share, and MUST have a button for more and one for fewer on it. One part fewer than one MUST turn the level off.

#### Scenario: a level that comes more often
- **GIVEN** S20, S21 and S22 are lit with the same odds
- **WHEN** the player presses more on S22 twice
- **THEN** S20 and S21 say 20%, and S22 says 60%

### Requirement: CHOOSE-008 Levels another group asks for are dashed
Where the page has several groups of charts, the folders that only another group asks for MUST have a dashed outline,
with that group's number of cards once, over the middle of them. They MUST take a stroke or a press like any other.

#### Scenario: two groups
- **GIVEN** a page takes 2 cards from D21 to D23 and 4 cards from S18 to S22
- **WHEN** the map shows the first group
- **THEN** D21 to D23 are lit, S18 to S22 are dashed, and one 4 stands over S20

### Requirement: CHOOSE-009 The map answers the keyboard
The bars MUST be one stop of the Tab key, on the first one that is lit, and MUST answer the keys in the table.

| Key | What it does |
|---|---|
| Left and Right | the folder beside it |
| Up and Down | the row above or below, at the nearest level |
| Home and End | the first and the last folder of the row |
| Space | a press on the bar |
| Shift with an arrow, Home or End | a stroke from where Shift was first held, which ends when Shift is let go |
| Escape | breaks the stroke off |

#### Scenario: a span without a mouse
- **GIVEN** S15 to S18 are lit, and the bar of S20 has the focus
- **WHEN** a player holds Shift, presses Right twice and lets go of Shift
- **THEN** S20, S21 and S22 are lit
- **AND** the page heard of it once

### Requirement: CHOOSE-010 A bar says what it holds and what was left out
A screen reader MUST hear of every bar its folder, how many charts are in it and whether it is lit. On a desk a mouse
that rests on a bar, and the focus on it, MUST show how many charts it holds, how many the filters left out and which
filters those are. On a phone nothing MUST open over the bars.

#### Scenario: sixteen charts are missing
- **GIVEN** D21 has 137 charts, and the filter "Arcade only" leaves 121 of them
- **WHEN** a mouse rests on its bar
- **THEN** a box says 121 charts, and that 16 of 137 are left out by "Arcade only"

### Requirement: CHOOSE-011 A set of levels is said as short as it can be
A set of levels in a line MUST show each stretch without a gap as its first and its last bubble with a line between
them, one that reaches the mix's highest level as its first bubble with a plus, and a whole row as its name. Of more
than four stretches it MUST show three and say how many more levels there are, and of no level it MUST say "any
level". A screen reader MUST hear the same in words, with every level in it.

#### Scenario: two stretches
- **GIVEN** the levels S18, S19 and S20, and every Double from D24 to Phoenix 2's highest
- **WHEN** they are said in a line
- **THEN** it shows S18, a line and S20, then D24 with a plus
- **AND** a screen reader hears "S18–S20 and D24+"
