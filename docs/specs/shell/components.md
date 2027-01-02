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
is drawn. A bar of a graph that stands beside its neighbors MUST be as wide as its place and no wider (see MIXKIT-004,
MIXKIT-007).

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
the dialog's own foot, and so MUST a link in it that leaves the page and a button in it that would take the words away.
A link that opens beside the page MUST NOT ask, and words on their way to being saved MUST NOT be asked for. A question
MUST go away once there's nothing left to ask it for. What is discarded there MUST be as it was when the dialog opened,
on the page too.

#### Scenario: nothing typed
- **GIVEN** a dialog with an empty box
- **WHEN** the reader presses Escape
- **THEN** the dialog closes

#### Scenario: a stray press
- **GIVEN** a dialog with a typed word that isn't saved
- **WHEN** the reader presses beside it
- **THEN** the dialog stays and asks at its foot
- **AND** another Escape goes back to writing

#### Scenario: a link to another page
- **GIVEN** a dialog with half a comment in it, and a player's name that leads to their page
- **WHEN** the reader presses the name
- **THEN** the dialog asks, and the page stays until they discard the comment

#### Scenario: filters that are discarded
- **GIVEN** a dialog with a range that was 20 to 60 when it opened and is 5 to 10 now
- **WHEN** the reader closes it and discards the change
- **THEN** the range is 20 to 60 again, and so is the list behind it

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
say so in minutes, hours or days for a week and be a date after that, with the year when it isn't this year. On a
board whose days turn at an hour of their own it MUST say minutes or hours for twelve hours, and then "today",
"yesterday" or the name of the day, by the board's days. A day's name MUST be the one people say: in Portuguese
"segunda", not "segunda-feira". A sentence that ends in a date MUST end in one full stop, also in a language that
shortens the month with one.

#### Scenario: two readers of one moment
- **GIVEN** a comment was written at 23:30 UTC on 20 October
- **WHEN** a reader in Seoul and one in San Francisco look at its date in December
- **THEN** the first reads 21 October and the second 20 October, each in their own language

#### Scenario: a night before the board's day turns
- **GIVEN** a board's days turn at 05:00 UTC, and a score came in at 03:00 UTC on Thursday 2026-11-26
- **WHEN** somebody looks at it at 20:00 UTC on 2026-11-26
- **THEN** it reads "yesterday"

### Requirement: LIB-010 Nothing there and nothing loaded are two different things
A list with nothing in it MUST say why it is empty. One that couldn't be loaded MUST say that instead, with a way to try
again, and MUST NOT look empty.

#### Scenario: the scores don't load
- **GIVEN** PlayerOne has 1,204 scores
- **WHEN** a list of them fails to load
- **THEN** it says that it couldn't load them and offers Try again
- **AND** it doesn't say that there are none

### Requirement: LIB-011 A message can be read, and undone
A message about something that happened MUST stay for eight seconds, longer while a finger or a mouse is on it, and
one about a failure MUST stay until it is closed. At most three MUST show at once, the oldest making room. A message
MUST stand above an open dialog, where it can be pressed, and on a phone clear of the dialog's own buttons. Where what
happened can be taken back, the message MUST offer Undo, and the Tab key MUST reach it from where the reader was, also
when the row they pressed in is gone. A message can carry one button of its page instead, such as Redo or Save, and a
page can take its message away before that, once something else was done that the message no longer fits.

#### Scenario: three rivals, quickly
- **GIVEN** PlayerFour removes three rivals within five seconds
- **WHEN** they press Undo in the message, which says three were removed
- **THEN** all three are back

#### Scenario: a rival removed by keyboard
- **GIVEN** PlayerFour's rivals are a list, and the focus is on the button that removes PlayerFive
- **WHEN** they press Enter and the row goes
- **THEN** the focus is on the button of the next row
- **AND** one press of Tab is on Undo

#### Scenario: one of three can't be put back
- **GIVEN** PlayerFour removed three rivals, and PlayerFive can't be added again
- **WHEN** they press Undo
- **THEN** the other two are back
- **AND** a message names the one that isn't, with a way to try again

### Requirement: LIB-012 What can't be taken back asks where it was pressed
A button for something that can't be taken back MUST ask its question in its own place, naming what goes, and MUST have
the focus on the way out. A press within half a second of the last one MUST NOT answer it, so that no double press does.
Escape MUST close the question and nothing around it. An answer that was lost with the connection MUST be possible to
give again once it is back.

#### Scenario: a double press on Ban
- **GIVEN** a row for PlayerFive with a Ban button
- **WHEN** someone presses it twice, quickly
- **THEN** the row asks whether to ban PlayerFive
- **AND** nobody is banned

#### Scenario: a slow double press
- **GIVEN** a row has just asked whether to ban PlayerFive, and "Ban PlayerFive" stands where Ban stood
- **WHEN** the second press lands on it 0.45 seconds after the first
- **THEN** the row still asks, and nobody is banned

#### Scenario: the connection goes with the answer
- **GIVEN** a row asks whether to ban PlayerFive
- **WHEN** the answer is pressed as the connection drops, and it never arrives
- **THEN** the question can be answered again, or closed, once the connection is back

### Requirement: LIB-013 Copying never waits for the server
A button that copies MUST copy on the press itself, also while the connection is down, and MUST say on the button that
it did. When the browser doesn't allow it, the text MUST open under the button, already selected. A link the server has
yet to make - a new invite (see TOURN-005), or the link of a draw that isn't kept yet (see RAND-028) - MUST be copied
once it's made, and MUST be called copied only when it was.

#### Scenario: copied without a connection
- **GIVEN** the live connection is down
- **WHEN** someone presses Copy link
- **THEN** the link is on the clipboard and the button says so

### Requirement: LIB-014 A dropped connection turns off what needs it, and loses nothing
When the live connection drops, what needs the server MUST go quiet and everything the browser does alone MUST go on.
What was typed MUST stay, and when the page can't go on it MUST be offered for copying, without a password. A press made
while the connection is down MUST NOT be sent later by itself. What the server says meanwhile MUST show once it is back.
The card about it MUST wait two seconds, unless a press needs the server before that.

#### Scenario: a short drop
- **GIVEN** a page on which nobody presses anything
- **WHEN** its connection drops and is back after one second
- **THEN** no card has shown

#### Scenario: a press during the drop
- **GIVEN** the connection dropped half a second ago
- **WHEN** the reader presses Save
- **THEN** the card shows at once
- **AND** nothing is saved when the connection is back, until they press it again

#### Scenario: an import ends during the drop
- **GIVEN** the connection is down
- **WHEN** an import finishes on the server
- **THEN** the message about it shows once the connection is back

### Requirement: LIB-015 A long wait says what is happening
Something that takes ten seconds or more MUST say what it is doing. Where it can count, it MUST show how far it is, and
that MUST NOT go backwards. While the total isn't known it MUST NOT show how far it is. It MUST say that the page can be
left only when that is true.

#### Scenario: an import counts
- **GIVEN** an import has saved 60 of 120 charts
- **WHEN** the reader looks at its card
- **THEN** it says 60 of 120, with a bar half full

### Requirement: LIB-016 A choice shows at once, and goes back when it's refused
A switch, a checkbox, a segment, a chip or a list MUST show the reader's choice on the press, before the server has
answered. When the server refuses it, it MUST go back to what holds, and say so. Trying again MUST make the same choice
once more. When saving breaks in a way nobody expected, the page MUST say that something went wrong. What comes with a
choice, such as a note about it, MUST leave the focus where it is.

#### Scenario: a setting that doesn't save
- **GIVEN** a switch that is off
- **WHEN** the reader turns it on and the server can't save it
- **THEN** it was on at once
- **AND** it is off again, with a line that says it didn't save

#### Scenario: trying a folder again
- **GIVEN** a folder picker that is back on S20 because S24 couldn't be saved
- **WHEN** the reader presses Try again
- **THEN** it is on S24 once more

### Requirement: LIB-017 A choice that belongs in the address is a link
Where a page keeps a choice in its address, each answer MUST be a real link: it works without the live connection, opens
a new tab when asked to, and Back undoes it.

#### Scenario: another board, in a new tab
- **GIVEN** a page with Daily, Weekly and Monthly in its address, on Daily
- **WHEN** someone opens Weekly with the middle button of the mouse
- **THEN** a new tab shows the page on Weekly
- **AND** the first tab is still on Daily

### Requirement: LIB-018 What is typed is never overwritten
A text box MUST keep what the reader types, in the order they typed it, however slowly the server answers. The field for
a filter alone writes in it too, and only what is finished (see CHOOSE-017).

#### Scenario: a slow line
- **GIVEN** a search box, and a server that answers after 300 milliseconds
- **WHEN** someone types sixteen letters at twelve letters a second
- **THEN** the box holds the sixteen letters, in order

### Requirement: LIB-019 A box says what is wrong and changes nothing
A box MUST say what is wrong when the reader leaves it, not while they type, and MUST keep what they typed. Only a
score over the most there is MUST be said at once, at its seventh digit (see GAMELIB-013). Nothing they paste MUST be
cut: a text that is too long says by how much. A number MUST be read with either a comma or a point for its decimals.

#### Scenario: sixty cards
- **GIVEN** a box for a number from 1 to 30
- **WHEN** someone types 60 and leaves it
- **THEN** it still says 60, and says what the most is

### Requirement: LIB-020 A search lists the closest first, and never jumps back
A search MUST list names that start with what was typed first, then names with a word that starts with it, then names
that hold it anywhere. Of a longer text it looks for the first 100 letters. An answer to earlier letters MUST NOT replace
one to later letters.

#### Scenario: answers out of order
- **GIVEN** someone typed "od" and then "odi"
- **WHEN** the answer to "odi" comes before the answer to "od"
- **THEN** the list stays the one for "odi"

### Requirement: LIB-021 What others will see waits for one Save
Changes that other people will see MUST wait for a single Save, which says how many there are. Leaving the page or the tab
with some unsaved MUST ask first, also right after a change that the server hasn't heard of yet. While something in the
form is wrong, Save MUST save nothing and lead to the first of it. When someone else saved in the meantime, the reader
MUST see both and pick before anything is saved.

#### Scenario: back to how it was
- **GIVEN** a form with one change
- **WHEN** the reader sets it back to what is saved
- **THEN** the Save bar goes away

#### Scenario: a name that was emptied
- **GIVEN** a form that needs a name, with a change waiting
- **WHEN** the reader empties the name and presses Enter
- **THEN** nothing is saved, and the cursor is in the name
- **AND** the bar says that there is 1 thing to fix

### Requirement: LIB-022 Deleting a lot takes more than one press
A form that deletes a lot MUST say what goes and what stays before it can be sent, and MUST take a tick, or a typed word
for the biggest. The button MUST name what goes. In the library's own form, picking something else MUST take the tick
back; what a page's own form does with its tick is that page's rule (see DELDATA-003).

#### Scenario: another mix
- **GIVEN** XX is picked in the library's own form, with 388 scores, and the tick is set
- **WHEN** the reader picks Phoenix as well
- **THEN** the tick is gone and the button is off

### Requirement: LIB-023 A table gives up columns, never digits
A table that has no room for all its columns MUST drop them in the order it was given and keep the one the page is about.
A number MUST NOT be cut. A press on a head MUST sort by it, a second one MUST turn it around, and a row without a value
MUST stay last both ways.

#### Scenario: a chart without a length
- **GIVEN** a table of ten charts, one of which has no length
- **WHEN** someone presses Length, and then presses it again
- **THEN** the longest is first after the first press, and the shortest after the second
- **AND** the one without a length is last both times

### Requirement: LIB-024 A graph has its answer in words and its numbers in a table
A graph MUST say in one sentence what it shows, unless a number beside it already does, and MUST offer the same numbers as
a table. Where a number is missing, the line MUST have a gap. With too few numbers it MUST say what is missing in place of
a drawing.

#### Scenario: three weeks nobody read
- **GIVEN** a graph of PlayerSix's PUMBILITY by week, with three weeks missing
- **WHEN** it is drawn
- **THEN** the line stops before them and starts again after them

### Requirement: LIB-025 A filter says what it would leave
A list's bar MUST say how many entries there are, how they are sorted and every filter that is on, each with a way to
take it off. A choice in a filter MUST say how many it would leave. When nothing is left, the list MUST name the filter
that brings back the most.

#### Scenario: nothing left
- **GIVEN** no chart matches Not passed and Remix together, and 12 match Remix alone
- **WHEN** the list shows that it is empty
- **THEN** it says that there are 12 without Not passed, and one press takes it off

### Requirement: LIB-027 The ways to sign in come in one order and bring you back
The ways to sign in MUST stand in the order Discord, Google, PIUGAME, with an old Facebook sign-in after Discord while
an account still holds one, and MUST be links that work without a script. Each MUST bring the reader back to the page
they came from; an address that isn't a path on this site MUST be left out. Asked to prove another account, they MUST be
the ways the page hands them and no other. With the player's connected ways, each row MUST say whether it is connected,
and the last one that is MUST NOT offer to disconnect it.

#### Scenario: proving another account
- **GIVEN** a page asks PlayerNine to prove another account, and hands over Google alone
- **WHEN** the ways to prove it are shown
- **THEN** Google is offered, and neither Discord nor PIUGAME

#### Scenario: an address from outside
- **GIVEN** a link hands over `https://example.com/` as the page to come back to
- **WHEN** the reader signs in from there
- **THEN** they stay on this site

### Requirement: LIB-028 A line that is picked can hold a box
A choice drawn as lines MUST have one line picked at most and MUST answer the arrow keys. Where a line holds a box
among its words, a press in the box or typing in it MUST pick that line, and picking another line MUST leave what was
typed as it is.

#### Scenario: a number in a line
- **GIVEN** "Nothing glows" is picked, and the line "Top 10 %" holds a box for the number
- **WHEN** the reader types 5 into that box
- **THEN** "Top 5 %" is the line that is picked

### Requirement: LIB-029 A row of figures to pick from has one picked
A row of figures to pick from MUST show each as a number and a word, MUST have at most one picked, and MUST keep the
place it was swiped to while its numbers change. A figure without a number MUST keep its place and say so to nobody
but the eye: it MUST still be reachable and named.

#### Scenario: the numbers change under a finger
- **GIVEN** a row of six figures is swiped to its fifth, which is picked
- **WHEN** the page hands it new numbers
- **THEN** the fifth is still in sight and still picked

### Requirement: LIB-030 Four weeks of days, dragged or played
A strip of days MUST show 28 bars, one a day, the last one today, and MUST say which day it stands on in words.
Dragging it, pressing a bar and the arrow keys MUST move it, "Back to now" MUST bring it back, and playing MUST move
it a day at a time until now. The thumb MUST follow the finger without the server. For a reader who asked for less
motion nothing MUST play by itself.

#### Scenario: a day two weeks ago
- **GIVEN** a strip of days on which nothing is picked
- **WHEN** the reader drags it to the bar fourteen days before the last
- **THEN** it names that day, and "Back to now" is there

### Requirement: LIB-031 A question at the top of a page can be put off
A question the page asks its reader MUST show one line and one button that answers it, and, where the page lets it be
put off, "Not now", which MUST take it away at once. A question that can't be put off MUST show no "Not now".

#### Scenario: not now
- **GIVEN** a page asks "Where in the United States?" and lets it be put off
- **WHEN** the reader presses "Not now"
- **THEN** the question is gone and the page tells whoever drew it
