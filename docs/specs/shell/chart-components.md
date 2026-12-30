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
Nothing of a chart's video MUST load from outside before the reader presses play. It MUST play where the picture was,
from the second the page names, and a video two charts share MUST say under it which half is whose. A chart without a
video MUST show its picture and no play button.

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
The way to a grade MUST offer up to four goals in a row, a grade, a Perfect Game or a player, with one picked, and
under them what the picked one takes and brings. Between two goals it MUST draw a dash for each step, or for 2, 5, 10,
20, 25, 50, 100, 200 or 500 of them so that no more than about 34 are drawn, and the words MUST say how many a dash
stands for when it's more than one.

#### Scenario: another goal
- **GIVEN** SSS, SSS+ and a Perfect Game to pick from, with SSS picked at 4 Greats
- **WHEN** the reader presses SSS+
- **THEN** SSS+ is picked, and the words under the row are SSS+'s
