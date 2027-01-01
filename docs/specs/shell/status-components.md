---
prefix: STATLIB
---
# Status components - what holds for a map, a wall or a clock that shows how work is going

## Purpose

Some of the site's own components show how things are going: a map of parts and what hangs on what, a wall with a month
of every job, bars for each hour of a day, a piece of work with a clock on it, steps that tick off, and a line that
opens on its last two weeks. This spec says what a reader can count on from them on every page that is drawn with them.
What holds for every component is in a spec of its own (see LIB-001), what each looks like is on its page in the
storybook (see STORY-002), and what a page shows with them is in that page's spec.

## Requirements

### Requirement: STATLIB-001 A state is never told by color alone
Every state one of these components shows MUST be told by a sign or a shape besides its color, and by a word a screen
reader can say, as the table says.

| State | Its sign | Its word |
|---|---|---|
| broken | a filled round sign with an exclamation mark, and a stroke across the box on a wall | "crashed", or the words the page gives |
| wants a look | a triangle | the words the page gives |
| fine | a tick | the words the page gives |
| goes on, with what it has | a pause sign | the words the page gives |
| waits for a person | an arrow | the words the page gives |
| has to be up at a certain hour | an hourglass | the words the page gives |
| can't be told | a crossed-out cloud | the words the page gives |

#### Scenario: a wall without color
- **GIVEN** a wall of jobs on which one job crashed on 24 December
- **WHEN** it is seen in shades of gray
- **THEN** that day's box is the only one in its row with a stroke across it

### Requirement: STATLIB-002 A map says in words what its lines say
A map MUST hold its parts in the columns the page gives, each part one link with its name, its sign, what it holds and
up to three lines of news. It MUST draw a line between two parts where one hangs on the other from 1040 pixels wide,
only the lines that are lit from 640, and none below that. What a lit line says MUST also stand in words in the part it
leads to, so that nothing is lost where no line is drawn, and the lines MUST be hidden from a screen reader.

#### Scenario: a map on a phone
- **GIVEN** Official boards hang on PIUGAME, and PIUGAME has stopped
- **WHEN** the map is seen on a phone 390 pixels wide
- **THEN** no line is drawn
- **AND** the part Official boards says what the stop means for it

### Requirement: STATLIB-003 A cause lights what it takes with it, and the rest steps back
When the page names one cause, the map MUST mark the cause and every part it takes with it, each with its line of
news. On a phone the parts it takes MUST come first, under one sentence that names the cause, and the others after them
under "Not touched". When the page names what was found, the parts that have some of it MUST say how much, and every
other part MUST be dimmed and still work.

#### Scenario: the database is slow
- **GIVEN** the page names the database as the cause, with two parts it takes with it
- **WHEN** the map is seen on a phone
- **THEN** it says "The database takes this with it", then those two parts, then "Not touched" and the rest

### Requirement: STATLIB-004 A wall has a row for each thing and a box for each day
A wall MUST show thirty days, today last, with a row for each thing it is given, in the groups the page gives, and the
name of every seventh day above. A day on which the thing ran MUST be a box, a day on which it broke a box with a stroke
across it, and a day on which it didn't run a thin line; a day nothing is
known about MUST be left empty. A row of amounts MUST stand above the rows as bars on the same
days. A row MUST be one link, ending in when the thing last ran. A wall MUST fit the width of the page at every width,
without scrolling sideways.

#### Scenario: a weekly job
- **GIVEN** a job that runs on Sundays and has never broken
- **WHEN** its row is looked at
- **THEN** it has a box on each Sunday and a thin line on every other day

### Requirement: STATLIB-005 An hour of a graph can be read in words
Graphs of the same hours MUST stand under one another on one scale of time, with what happened at a moment - a restart,
a crash - as a mark on the same scale. Pressing an hour, or the left and right arrow keys while the graphs have the
focus, MUST pick that hour in all of them and write what it held in one line under them, which a screen reader is told.

#### Scenario: pressing the worst hour
- **GIVEN** a day's timeouts, response times and restarts stand under one another
- **WHEN** the hour from 6 to 7 AM is pressed on the timeouts
- **THEN** the line under them gives that hour's timeouts, its slowest pages and the restarts in it

### Requirement: STATLIB-006 Work that runs has a clock, and ends in words
A piece of work that is running MUST show how long it has been running, moving once a second without asking the server,
beside how long it usually takes when that is known. When it has ended it MUST say when and after how long, as finished
or as crashed; crashed work MUST be told to a screen reader at once, finished work when it is next silent.

#### Scenario: a press that crashes
- **GIVEN** a piece of work that began 29 seconds ago and usually takes 10 to 25 minutes
- **WHEN** it crashes a second later
- **THEN** its line stops counting and says "Crashed 9:57 AM, after 30 s"

### Requirement: STATLIB-007 Steps tick off one after another
A list of steps MUST show every step from the start, the ones to come grayed out, the one that is running with its
turning sign, and each that is done with a tick and what it found. A step that failed MUST be marked as broken with its
reason, and the ones after it MUST stay grayed out.

#### Scenario: the second of six
- **GIVEN** six steps, the first of them done
- **WHEN** the list is looked at while the second is running
- **THEN** the first has a tick and what it found, the second its turning sign, and four are grayed out

### Requirement: STATLIB-008 A line that opens stays as it was left
A line with fourteen small bars, one for each of the last two weeks, MUST open on a press to what is behind it, and MUST
stay open or closed when the page brings its figures up to date. Its bars MUST be scaled to their own highest day, a day
with nothing MUST have no bar, and a screen reader MUST hear on how many of the fourteen days there was something.

#### Scenario: new figures while it's open
- **GIVEN** a line is open and its raw text is being read
- **WHEN** the page gets new figures
- **THEN** the line is still open, with its bars redrawn
