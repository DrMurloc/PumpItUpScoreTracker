---
prefix: LIB
---
# Components - what holds for a button, a dialog or a table wherever it stands

## Purpose

PIU Scores has components of its own, from a button to a whole board. This spec says what a reader can count on from
the plain ones, on every page that is drawn with them: how they open and close, how they answer, what they keep while a
page changes under them, and what they never do. The game's own have a spec beside this one. What each looks like and
what can be set on it is on its page in the storybook (see STORY-002), and what a page uses it for is in that page's
spec. A page that isn't drawn with them is not described here.

## Requirements

### Requirement: LIB-001 A component wears the palette of the mix
A component MUST take its colors from the palette of the mix it is shown in (see THEME-001) and MUST NOT differ between
mixes in anything else. Words on a mix's own color MUST be readable on it: on XX's pink they are dark.

#### Scenario: one button in two mixes
- **GIVEN** a primary button that says "Record a score"
- **WHEN** it is shown in Phoenix 2 and in XX
- **THEN** it is green in one and pink in the other, with dark words in both
- **AND** its size, its corners and its words are the same

### Requirement: LIB-002 What can be pressed can be reached, seen and hit
Everything that can be pressed MUST be reachable with the keyboard, MUST show the same ring while it has the focus,
MUST have a name a screen reader can say, and MUST take a finger's press on at least 44 by 44 pixels, however small it
is drawn.

#### Scenario: a small icon under a finger
- **GIVEN** an icon button drawn 32 pixels wide, on a phone
- **WHEN** a finger lands 5 pixels outside its edge
- **THEN** the button takes the press

#### Scenario: through a page by keyboard
- **GIVEN** a page with a link, a button and an icon button
- **WHEN** someone presses Tab three times
- **THEN** each had the ring in turn, and it looked the same on all three
