---
prefix: GAMELIB
---
# Game components - what holds for a score, a chart or a board wherever it stands

## Purpose

The components that show the game: scores, charts, players, boards, graphs of them, and the form a score is typed in.
This spec says what a reader can count on from them on every page that is drawn with them. What each looks like and what
can be set on it is on its page in the storybook (see STORY-002), and which scores, charts or players a page shows is in
that page's spec. What a score is worth, and the grades and plates a mix has, come from the mix (see THEME-011 for their
colors). A page that isn't drawn with them is not described here.

## Requirements

### Requirement: GAMELIB-001 A broken score has no plate
A score MUST show its number, its grade and its plate, with the pictures of the mix it was played in, and MUST leave out
what isn't known. A broken one MUST say Broken, MUST NOT show a plate, and MUST be muted, not red.

#### Scenario: a broken run
- **GIVEN** a score of 897,482 on Phoenix 2 that broke
- **WHEN** it is shown
- **THEN** it says A, 897,482 and Broken
- **AND** there is no plate

### Requirement: GAMELIB-002 A picture that doesn't load is said in words
Where a grade, a plate, a difficulty bubble, a jacket or a player's picture doesn't load, or the mix has none, its words
MUST stand in the same room.

#### Scenario: a bubble that doesn't load
- **GIVEN** the picture of the S21 bubble can't be loaded
- **WHEN** a chart card shows it
- **THEN** "S21" stands where the bubble would be, and nothing around it moved

### Requirement: GAMELIB-003 A player's mark says who they are to you
A player's name MUST lead to their page, unless they are private, when it is only a name and nothing says why. The reader
MUST be marked with the word "You", which MUST NOT stand for anyone else, and a rival and someone from the reader's
communities each with a sign of their own.

#### Scenario: a private player on a board
- **GIVEN** PlayerEight is private
- **WHEN** someone else sees their name on a board
- **THEN** the name is there, and it isn't a link
- **AND** nothing says that they are private
