---
prefix: WIRE
---
# Lines between things - who is connected to what

## Purpose

Some pages draw lines: from a player to the tools that read their scores, or from a tool's players through PIU Scores to
the tool. This spec says what a reader can count on wherever a page draws them, with the switches at their ends, the
steps of a form down a line and the small bars on one. Which lines a page draws, and what a press on one opens, is in
that page's own spec.

## Requirements

### Requirement: WIRE-001 A line runs between what stands on the page
Each line MUST start and end at the things it connects, as they stand on the page, and MUST follow them when the width
changes, a row opens, comes or goes, or the words are longer in another language. A line MUST move by itself only after
something on the page was pressed: a new one draws itself, and one that ends runs back to where it came from. For a
reader who asked for less motion both MUST happen at once. The lines MUST be left out of what is read aloud, and without
them every name, switch and button MUST be there and work.

#### Scenario: a row opens
- **GIVEN** a page draws a line from PlayerOne to each of eight rows
- **WHEN** PlayerOne opens the third row
- **THEN** the lines to the rows under it end where those rows now stand

### Requirement: WIRE-002 What a line means is told without its color
What a line means MUST be told by its shape, as the table says, and by words beside it, never by its color alone.

| The line | Its shape |
|---|---|
| connects what the reader picked | thick |
| comes from one switch for many | thin |
| carries something more, to be careful with | double |
| was switched off just now | thin and faint |
| could be drawn | dotted |
| waits for somebody | dashed |
| is broken | cut, with a cross |

#### Scenario: a broken line without color
- **GIVEN** a page draws one line that works and one that is broken
- **WHEN** a reader who sees no colors looks at them
- **THEN** the broken one is cut and carries a cross
- **AND** the words beside it say what is wrong

### Requirement: WIRE-003 A pull over several switches is one action
Where switches stand under each other at the ends of their lines, a finger or a mouse that goes down on one and moves
over others before it is lifted MUST put each switch it passes in the state the first one went to, and each it leaves
again back in its own. Nothing MUST be sent before it is lifted, and then the page MUST hear of all of them at once. A
finger that starts anywhere else MUST scroll the page as always. The up and down keys MUST go from switch to switch.

#### Scenario: three in one pull
- **GIVEN** five switches stand under each other, all on
- **WHEN** PlayerOne puts a finger on the second, moves to the fourth and lifts it
- **THEN** the second, the third and the fourth are off
- **AND** the page hears of the three once

### Requirement: WIRE-004 A form drawn as steps says where each step stands
Each step of a form that is drawn down a line MUST show by its mark, in shape as well as color, whether it is done,
changed and not saved, still open, waiting for somebody, or optional, and the mark MUST follow what the reader types. A
step MUST NOT keep the reader from the steps after it.

#### Scenario: a description typed
- **GIVEN** the Description step of a form is still open
- **WHEN** PlayerOne types a description
- **THEN** the step's mark shows that it is changed and not saved

### Requirement: WIRE-005 Small bars stand beside a figure, never for it
A row of small bars, one a day, MUST stand beside words that say what they add up to, and MUST be left out of what is
read aloud. What failed MUST stand on top of what worked, in a color of its own, and a day whose numbers aren't known
MUST be fainter than a day with none.

#### Scenario: a day nobody counted
- **GIVEN** the numbers of the last three days are known, and those of the eleven before are not
- **WHEN** a page shows fourteen bars for them
- **THEN** the first eleven are fainter than the last three
- **AND** the words beside them speak of three days
