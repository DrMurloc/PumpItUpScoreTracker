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

### Requirement: LIB-003 Words can be read in every mix
Text in a component MUST have a contrast of at least 4.5 to 1 against what it stands on, in each of the five palettes.

#### Scenario: quiet words on a panel
- **GIVEN** a panel with a muted line under its heading
- **WHEN** it is shown in each of the five mixes
- **THEN** the muted line has at least 4.5 to 1 in all of them

### Requirement: LIB-004 What is loading keeps its room, and what was there stays
A component that waits for its content MUST hold the room the content will take, so nothing moves when it comes. It MUST
say more the longer it takes, as the table says, and MUST NOT empty what was already on the screen.

| The wait | What shows |
|---|---|
| under a second | nothing |
| a second or more, the first time | grey shapes, the size of what is coming |
| any time, with something there already | what was there, a little dimmer |
| what was there is not what was asked for | what was there, dimmer, and it takes no press |

#### Scenario: another folder
- **GIVEN** a list shows the charts of S21
- **WHEN** the reader picks S22, and its charts take two seconds
- **THEN** the charts of S21 stay, dimmer, and can't be pressed
- **AND** those of S22 take their place when they come

### Requirement: LIB-005 A help mark opens on a press
A "?" beside a word or a number MUST open its explanation on a press and MUST NOT open it on hover. Another press, a
press beside it and Escape MUST close it.

#### Scenario: a mouse passes over
- **GIVEN** a heading with a "?" after it
- **WHEN** a mouse rests on the "?" without pressing
- **THEN** nothing opens

### Requirement: LIB-006 A dialog opens at once, and stays through whatever the page does
A dialog MUST open on the press itself, without waiting for the server and also while the connection is down. It MUST
stay open, with what was typed in it, while the page behind it changes.

#### Scenario: the page behind is updated
- **GIVEN** PlayerThree has typed half a comment in a dialog
- **WHEN** the list behind it gets a new row
- **THEN** the dialog is still open and the half comment is still there

### Requirement: LIB-007 A dialog lets you out, and asks when words would be lost
A dialog MUST close by its X, by Escape, by a press beside it and by the browser's Back, which MUST leave the reader on
the page, and on a phone by pulling it down. When something typed in it isn't saved, each of these MUST ask first, in
the dialog's own foot.

#### Scenario: nothing typed
- **GIVEN** a dialog with an empty box
- **WHEN** the reader presses Escape
- **THEN** the dialog closes

#### Scenario: a stray press
- **GIVEN** a dialog with a typed word that isn't saved
- **WHEN** the reader presses beside it
- **THEN** the dialog stays and asks at its foot
- **AND** another Escape goes back to writing

### Requirement: LIB-008 A menu answers the keyboard, and a link in it is a link
A menu MUST open under its button on one press, one at a time, and MUST answer the keys in the table. An entry that goes
somewhere MUST be a real link, so it works before the live connection is up and opens a new tab when asked to.

| Key | What it does |
|---|---|
| Down, Enter or Space, on the button | opens it, with the focus on the first entry or on the picked one |
| Up and Down | the next entry, around the ends |
| Home and End | the first and the last entry |
| a letter | the next entry that starts with it |
| Escape | closes it, with the focus back on the button |

#### Scenario: a menu by keyboard
- **GIVEN** a menu with Edit, Copy and Delete, closed, and its button has the focus
- **WHEN** someone presses Down and then D
- **THEN** the menu is open and Delete has the focus

### Requirement: LIB-009 A moment is written the reader's way
A date or a time MUST be written in the reader's language and time zone. One that says how long ago something was MUST
say so in minutes, hours or days for a week and be a date after that, with the year when it isn't this year.

#### Scenario: two readers of one moment
- **GIVEN** a comment was written at 23:30 UTC on 20 October
- **WHEN** a reader in Seoul and one in San Francisco look at its date in December
- **THEN** the first reads 21 October and the second 20 October, each in their own language

### Requirement: LIB-010 Nothing there and nothing loaded are two different things
A list with nothing in it MUST say why it is empty. One that couldn't be loaded MUST say that instead, with a way to try
again, and MUST NOT look empty.

#### Scenario: the scores don't load
- **GIVEN** PlayerOne has 1,204 scores
- **WHEN** a list of them fails to load
- **THEN** it says that it couldn't load them and offers Try again
- **AND** it doesn't say that there are none

### Requirement: LIB-018 What is typed is never overwritten
A text box MUST keep what the reader types, in the order they typed it, however slowly the server answers.

#### Scenario: a slow line
- **GIVEN** a search box, and a server that answers after 300 milliseconds
- **WHEN** someone types sixteen letters at twelve letters a second
- **THEN** the box holds the sixteen letters, in order
