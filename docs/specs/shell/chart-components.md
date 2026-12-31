---
prefix: CHARTKIT
---
# Chart components - the parts one chart's details are made of

## Purpose

The component library's parts for everything about one chart: its video, the whole song in one line, the way to the
next grade, the form a score is typed in where it will stand, what a save brought, and the comments. Chart Details is
made of them (see DETAILS-003), and each has its page in the storybook. What every component of the library does is
stated in its own spec (see LIB-001), as are the other parts for scores and charts (see GAMELIB-001).

## Requirements

### Requirement: CHARTKIT-001 A video loads when it's asked for
Nothing of a chart's video MUST load from outside before the reader presses play, except where the page has it start by
itself, as the board of `/Tournament/{TournamentId:guid}/Qualifiers` does. It MUST play where the picture was, from the
second the page names, and a video two charts share MUST say under it which half is whose. A chart without a video MUST
show its picture and no play button.

#### Scenario: a page with a video
- **GIVEN** a page about Odin D23, which has a video
- **WHEN** someone opens it and doesn't press play
- **THEN** nothing was asked of the site the video is on

#### Scenario: from the middle
- **GIVEN** a page that asks for Odin D23's video from second 73
- **WHEN** the reader presses play
- **THEN** the video starts at second 73

### Requirement: CHARTKIT-002 A song's line can be played from anywhere it's pressed
A song's line MUST draw the whole song as bars, the hard parts and the hardest apart from the rest, with a mark where
each run ended. Where the page has a video to play, a press on it MUST ask for that second, the arrow keys MUST move
along it five seconds at a time, and it MUST show where the video is while it plays. Where it hasn't, the line MUST
show the same and answer nothing.

#### Scenario: a press in the middle
- **GIVEN** the line of a song of 2:00, on a page with its video
- **WHEN** the reader presses its middle
- **THEN** the page is asked to play from 1:00

#### Scenario: no video
- **GIVEN** the same line on a page without a video
- **WHEN** the reader presses it
- **THEN** nothing happens, and it isn't a stop for the Tab key

### Requirement: CHARTKIT-003 The way to a grade has one goal picked
The way to a grade MUST offer up to four goals in a row, a grade, a Perfect Game or a player, with one lit, and under
them what the lit one takes and brings. Pressing one MUST pick it, the one that's lit already as well. Between two goals
it MUST draw a dash for each step, or for 2, 5, 10, 20, 25, 50, 100, 200 or 500 of them so that no more than about 34
are drawn, and the words MUST say how many a dash stands for when it's more than one.

#### Scenario: another goal
- **GIVEN** SSS, SSS+ and a Perfect Game to pick from, with SSS picked at 4 Greats
- **WHEN** the reader presses SSS+
- **THEN** SSS+ is picked, and the words under the row are SSS+'s

### Requirement: CHARTKIT-004 A score is typed where it will stand
The form that stands in the place of a score MUST take the number at the score's own size, with its grade beside it as
soon as there is one, and the plates of the mix in one row to tap, one or none. A second tap on the same plate MUST take
it off. With none tapped the entry MUST be broken, the grade MUST turn grey and the button MUST say so before it's
pressed. 1,000,000 MUST be a Perfect Game by itself, and no other number can be one. On Rise "Passed" MUST stand before
its three marks. A mix scored by letter grade MUST have its letters in place of the plates, and nothing can be saved
there until one is tapped.

#### Scenario: nothing tapped
- **GIVEN** the form for a Phoenix 2 chart holds 986,540
- **WHEN** no plate is tapped
- **THEN** the button reads "Save as broken", and pressed it hands over 986,540, broken

#### Scenario: a tap that's taken back
- **GIVEN** the form holds 991,204 with Superb Game tapped
- **WHEN** the reader taps Superb Game again
- **THEN** no plate is tapped, and the entry is broken

#### Scenario: a full score
- **GIVEN** the form holds nothing
- **WHEN** 1,000,000 is typed
- **THEN** Perfect Game is tapped, and the other plates can't be

### Requirement: CHARTKIT-005 A saved score says what it brought
What stands in a score's place after a save MUST show the new score beside the one before, and of what it's worth,
what it added and what is next only what the page hands it. A broken run MUST NOT be congratulated.

#### Scenario: a better score
- **GIVEN** 988,643 was the best and 991,204 is saved
- **WHEN** the page hands over both, with a gain of 2.4 PUMBILITY
- **THEN** both scores stand there, with +2.4 PUMBILITY

### Requirement: CHARTKIT-006 A comment is never lost
A comment MUST keep its words when it can't be sent, when the reader cancels a question and when the rules open first.
One that is too long MUST be kept whole and say by how much, and MUST NOT be sent until it fits. Once it's sent, the box
MUST be empty and stay empty. Who will read it MUST be said beside the box.

#### Scenario: it doesn't send
- **GIVEN** PlayerThree has written a comment of 400 letters
- **WHEN** they press Comment and it fails
- **THEN** the words are still in the box, with the reason under them

#### Scenario: it's sent
- **GIVEN** PlayerThree has pressed Comment and then somewhere else on the page
- **WHEN** the comment is saved
- **THEN** it stands among the others, and the box is empty
