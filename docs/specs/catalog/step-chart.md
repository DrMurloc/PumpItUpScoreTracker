---
prefix: STEPS
claims:
  api: [GET Charts/StepChart/{chartId:guid}, GET Charts/StepChart/{chartId:guid}/Breaks]
---
# Step chart - a chart's arrows, sections and where runs ended

## Purpose

A Phoenix or Phoenix 2 chart can carry a step chart: its arrows drawn top to bottom as time runs, colored by panel or
by foot, at a scroll speed the player can set, with chips that jump to its notable sections and a whole-chart map
beside it. When the step file agrees with the number of notes the game judges on that mix, markers beside the arrows
show where runs on the chart ended and how. The step chart is a section of the chart page and the Steps tab of the
Chart Details dialog; anyone can read it, and a signed-in player also sees their own runs marked. It is built from the
PIU Center snapshot the maintainer uploads, with the simfiles inside it, and the maintainer can rebuild every step
chart from the archived simfiles with Reprocess step files. PIU Center's own behavior is not described here, nor are
the comments that can sit on a second of the step chart (see STEPCMT-001).

## Requirements

### Requirement: STEPS-001 A chart has a step chart on Phoenix and Phoenix 2 only, where one was banked
A chart MUST show a step chart on a mix only when the mix is Phoenix or Phoenix 2, a step chart has been banked for the
chart, and the step file earned that mix one (see STEPS-002); on every other mix, and for every other chart, the chart
page MUST show no Step chart section and the Chart Details dialog MUST show no Steps tab. The chart page MUST read the
mix it shows the chart on, and the dialog the mix it was opened on; where the section sits on the page, and what heads
it, is CPAGE-007's. A step chart that cannot be read when the browser asks for it, or that has no arrows and no holds,
MUST hide the chart page's section.

#### Scenario: a Rise chart page
- **GIVEN** Altale S21 has a banked step chart, Rise's catalog carries it, and a visitor's mix in view is Rise
- **WHEN** they open Altale S21's chart page
- **THEN** the page has no Step chart section

#### Scenario: the dialog on Phoenix 2
- **GIVEN** Altale S21 has a banked step chart that earned Phoenix 2 the step chart with markers
- **WHEN** a visitor opens Altale S21's Chart Details dialog on Phoenix 2
- **THEN** the dialog has a Steps tab

### Requirement: STEPS-002 What the step file earns on each mix
Every banking MUST judge a chart's step file separately for Phoenix and for Phoenix 2, against that mix's judged note
count, Phoenix 2 using Phoenix's count when it has none of its own (see CATALOG-011), and the first row of the table
that applies MUST decide. The file's tap rows are its moments with at least one arrow, its hold rows its distinct hold
start times, and its implied total its tap rows plus its hold ticks.

| The step file against the mix's judged note count | What the mix shows |
|---|---|
| no judged note count | the step chart without markers |
| more tap rows than the judged count, or fewer judged notes left over after the tap rows than it has hold rows | no step chart |
| no holds, while more than 5% of the judged count is left over after the tap rows | no step chart |
| the implied total off the judged count by more than 50% | no step chart |
| the implied total within 2% of the judged count | the step chart with markers |
| anything else | the step chart without markers |

#### Scenario: within the gate
- **GIVEN** Altale S21's step file has 700 tap rows, 250 hold rows and 290 hold ticks, and Phoenix judges 1,000 notes on it
- **WHEN** the snapshot is banked
- **THEN** Phoenix shows Altale S21's step chart with markers

#### Scenario: outside the gate
- **GIVEN** a step file has 700 tap rows, 250 hold rows and 340 hold ticks, and Phoenix 2 judges 1,000 notes on it
- **WHEN** the snapshot is banked
- **THEN** Phoenix 2 shows that chart's step chart without markers

### Requirement: STEPS-003 The snapshot upload banks each chart's arrows from its PIU Center page
A PIU Center snapshot upload (see PIUC-017, PIUC-018) MUST bank a step chart for every chart it resolves whose chart
page carries at least one tap or hold, read from the page as the table says, and MUST leave every other chart's banked
step chart as it was.

| Chart page field | On the step chart |
|---|---|
| the first note array, each `[panel, time, limb]` | the arrows; arrows at the same time are one row; limb `l` is the left foot, any other limb the right; an entry of another shape is skipped |
| the second note array, each `[panel, start, end, limb]` | the holds, the limb read the same way; an entry of another shape is skipped |
| `Hold ticks`, each `[start, end, count]` | the hold ticks: their count is part of the implied total (see STEPS-002), and their times are spread evenly from each span's start to its end, a span of one tick at its middle, unless the step file supplies them (see STEPS-004) |
| `Segments`, each `[start, end]` | the sections; an entry of another shape is skipped |
| `Segment metadata`, the entry at the same position: `eNPS`, `Skill badges`, `level` | each section's eNPS, skills and level; a section with no entry has none |
| `eNPS ranges of interest`, each `[start, end]` | kept and sent with the step chart, not drawn |
| `ssc_file` | where the chart's simfile sits (see STEPS-004) |
| `STEPSTYPE` | ten columns, or five when it names a single and every arrow and hold sits in the first five panels; also which simfile chart is read and the sections' pace folder |
| `METER`, written as text or a number | the listed level the sections are measured against (see STEPS-012); also which simfile chart is read and the pace folder |
| a page that is not JSON, has no metadata object, or has no taps and no holds | nothing banked for that chart |

#### Scenario: a jump
- **GIVEN** a chart page lists a left-foot tap on panel 0 and a right-foot tap on panel 4, both at 12.5 seconds
- **WHEN** the snapshot is banked
- **THEN** the step chart has one row at 12.5 seconds with both arrows
- **AND** in Feet the panel 0 arrow wears the left foot's color and the panel 4 arrow the right foot's

### Requirement: STEPS-004 The simfile adds the authored hold ticks when it matches
A banking MUST look for each chart's simfile in the snapshot's `stepfiles/` folder at the path `ssc_file` names after
its last `simfiles/`, letter case aside, and MUST read the first chart in it whose `STEPSTYPE` matches, letter case
aside, and whose `METER` is the page's, with chart-level timing tags overriding the song's. When that chart's rows match
the page's rows in number and each within 0.02 seconds, the step chart MUST be marked aligned and its beats banked, and
when the simfile's `TICKCOUNTS` grid then yields exactly the page's number of hold ticks, those tick times MUST replace
the evenly spread ones. A missing path, file or chart, or a mismatch, MUST leave the step chart in seconds only, with
the spread ticks. A timing the simfile reader does not follow - no `BPMS`, a BPM at or below zero, or a negative stop,
delay or warp - counts as a mismatch.

#### Scenario: a simfile that drifted
- **GIVEN** a chart page names its simfile, and that simfile's rows sit 0.05 seconds later than the page's from the chorus on
- **WHEN** the snapshot is banked
- **THEN** the chart's step chart is not aligned
- **AND** its hold ticks stay spread evenly across each span

### Requirement: STEPS-005 Each section's pace is measured against its folder
A banking MUST give each section a pace word by its burst rate - the fastest eight consecutive rows inside it, in rows
per second, or across all its rows when it has eight or fewer - against every section banked in the same run from
charts of the same `STEPSTYPE` and `METER`, as the table says, by nearest rank. A section with fewer than two rows, a
chart with no `STEPSTYPE` or `METER`, and a folder with fewer than 12 measured sections MUST get no pace word.

| Burst rate against the folder | Pace |
|---|---|
| above the 90th percentile | Very Fast |
| above the 75th | Fast |
| below the 10th | Very Slow |
| below the 25th | Slow |
| anything else | none |

#### Scenario: a drill burst
- **GIVEN** an S21 section's eight fastest rows run at 16 rows per second, above the 90th percentile of the banked S21 sections
- **WHEN** the snapshot is banked
- **THEN** that section's pace is Very Fast

### Requirement: STEPS-006 The archive keeps every upload's simfiles
Where the step-file store is configured (`AzureBlob:ConnectionString`), a banking MUST copy every non-empty file in the
snapshot's `stepfiles/` folder to the archive under the snapshot's release, after banking; a file that fails to copy
MUST be skipped without stopping the rest or undoing the banking.

#### Scenario: an upload with simfiles
- **GIVEN** the step-file store is configured
- **WHEN** the maintainer uploads a snapshot whose `stepfiles/` folder holds 4,000 simfiles
- **THEN** the archive holds those simfiles under that snapshot's release

### Requirement: STEPS-007 Reprocess step files rebuilds every step chart from the newest archive
Where the step-file store is configured (`AzureBlob:ConnectionString`), Reprocess step files on the admin home MUST
rebuild every banked step chart from the archive's newest release, the highest by number, without an upload: each
chart's simfile is read again from that release by the path banked with it and matched as STEPS-004 says, its
verdicts are judged again against each mix's judged note count now (see STEPS-002), and every section's pace is
measured again across the whole bank (see STEPS-005); its arrows, holds, sections, skills and levels MUST be kept, a
chart whose simfile does not match MUST keep the hold-tick times it had, and each rebuilt step chart MUST carry that
release. With an empty archive it MUST change nothing.
Who may use the admin home, and what the button says, is the navigation spec's (see NAV-017, NAV-019).

#### Scenario: a note count corrected after the upload
- **GIVEN** a chart's Phoenix judged note count was missing at the last upload and is now 1,000, within 2% of its step file's implied total
- **WHEN** the maintainer chooses Reprocess step files
- **THEN** Phoenix shows that chart's step chart with markers

### Requirement: STEPS-008 Without the step-file store nothing is archived or reprocessed
Where the step-file store is not configured (`AzureBlob:ConnectionString`), a banking MUST still bank every step chart
from the uploaded snapshot as STEPS-003 and STEPS-004 say and archive nothing, and Reprocess step files MUST change
nothing.

#### Scenario: reprocess with no store
- **GIVEN** the step-file store is not configured
- **WHEN** the maintainer chooses Reprocess step files
- **THEN** every banked step chart is left as it was

### Requirement: STEPS-009 The strip draws the chart from its first note down
The strip MUST draw the chart's arrows and holds top to bottom as time runs, in five or ten columns, a doubles chart
split down its middle, starting one second before its first note and ending two seconds after its last, with a
minutes-and-seconds time every five seconds in the gutter and a dashed line at the start of each section that does not
start at 0:00. It MUST open at the top of the chart. It MUST NOT scroll sideways: where it does not fit, the times turn
sideways in a slimmer gutter, the markers move into that gutter and the rail gives its width to the arrows, and when it
still does not fit, everything shrinks together. The dialog's Steps tab MUST draw the same strip at a smaller scale.

#### Scenario: a long intro
- **GIVEN** a chart's first note falls at 0:14
- **WHEN** a visitor opens its chart page
- **THEN** the strip starts at 0:13, at the top of the chart

### Requirement: STEPS-010 Arrows or Feet, remembered by the browser
The strip MUST color its arrows and holds by panel under Arrows and by foot under Feet, in the colors THEME-019 gives,
with a legend under it naming them - Upper, Lower and Center under Arrows, Left foot and Right foot under Feet. Arrows
MUST be the choice until a viewer picks Feet, and the browser MUST remember the last choice (`stepchart-mode`) for
every step chart it shows.

#### Scenario: Feet stays picked
- **GIVEN** a visitor picked Feet on one chart's step chart
- **WHEN** they open another chart's step chart in the same browser
- **THEN** its arrows are colored by foot

### Requirement: STEPS-011 Scroll speed follows the level unless the viewer sets it
The strip MUST space its arrows by a scroll speed shown as "AV" and a number: under Auto, the speed for the chart's
level in the table; the − and + buttons MUST move it by 50 from the speed shown, between 200 and 900, and Auto MUST
return it to the level's speed. The browser MUST remember a set speed (`stepchart-av`) for every step chart it shows,
ignore a remembered speed outside 200 to 900, and forget it on Auto.

| Chart level | Auto speed |
|---|---|
| 1 or below | 300 |
| 2 to 10 | rising evenly by level to 450 at level 10 |
| 11 to 16 | rising evenly by level to 600 at level 16 |
| 17 to 23 | rising evenly by level to 700 at level 23 |
| above 23 | 700 |

#### Scenario: setting a speed
- **GIVEN** a visitor's browser remembers no speed, and they open a level 16 chart's step chart at AV 600
- **WHEN** they press + twice
- **THEN** the strip reads AV 700
- **AND** the next step chart they open in that browser reads AV 700

### Requirement: STEPS-012 Section chips mark the notable sections
A section MUST be notable when its level is no more than 1.5 below the lower of the chart's highest section level and
the listed level, or when its pace is Very Fast, and each notable section MUST get one chip, never merged with its
neighbor, in the sections' order, labeled as the table says and ending in the section's start time. Choosing a chip MUST
scroll the strip to just above that section, and a chip MUST light while the strip shows any of its section. A step
chart whose sections carry no levels MUST show no chips.

| Section | Chip label |
|---|---|
| the first notable section at the chart's highest section level | "Difficulty Spike: " then its label, or "Difficulty Spike" when it has none |
| any other notable section | its first skill's English name (see SKILLS-022) and its pace word, joined by " · "; no chip when it has neither |

#### Scenario: the spike and a drill
- **GIVEN** an S21 lists sections at levels 21.4 with the skill Brackets and no pace, 16.6 with the skill Drills at Very Fast, and 18.0 with neither
- **WHEN** a visitor opens its step chart
- **THEN** it shows the chips "Difficulty Spike: Brackets" and "Drills · Very Fast"
- **AND** no chip for the 18.0 section

### Requirement: STEPS-013 The whole-chart map shows density and difficulty, and moves the strip
Beside the strip a map MUST draw the whole chart's arrow density second by second and, when its sections carry levels,
color each second by its section: the Difficulty Spike red, a section at or above the notable level's yellow, a section
within 3 levels below it green, and any other uncolored. It MUST outline the part the strip shows, follow the strip as
it scrolls, and choosing a point on it MUST center the strip there. In the Chart Details dialog on a phone held on its
side, the song's line beside the strip MUST take the map's place where the video can be played from it (see
DETAILS-003).

#### Scenario: jumping down the chart
- **GIVEN** a visitor is at the top of a chart's step chart
- **WHEN** they choose the map's bottom quarter
- **THEN** the strip centers on that part of the chart

### Requirement: STEPS-014 Markers only where the step file earned them
A step chart with markers (see STEPS-002) MUST draw a marker wherever runs on the chart ended, as STEPS-015 and
STEPS-016 say, and draw none where no run ended; a step chart without markers MUST draw none and MUST say "Where runs
end isn't shown — this step file disagrees with the game's judged note count."

#### Scenario: a chart without markers
- **GIVEN** a Phoenix 2 chart shows its step chart without markers, and runs on it have ended mid-chart
- **WHEN** a visitor opens it
- **THEN** no markers are drawn
- **AND** the strip says "Where runs end isn't shown — this step file disagrees with the game's judged note count."

### Requirement: STEPS-015 A marker sits on the note where the run ended
A run that ended mid-chart with its judgments recorded MUST be placed on one of the chart's judged moments - its tap
rows and hold ticks, in time order - by its judged count rescaled through the ratio of those moments to the mix's
judged note count, rounded half away from zero and kept between the first moment and the last. A walk-off MUST be
placed at its judged count less 51, never below 1. Runs placed at the same time with the same ending MUST share one
marker that counts them, and runs placed at different times MUST NOT. A run with no judgments recorded MUST NOT be
placed. What ended a run - its lifebar, a walk-off or a Stage Pass - is the stage break's own ending (see HISTORY-007).

#### Scenario: rescaled onto the timeline
- **GIVEN** a chart's step file has 1,000 judged moments, the mix judges 1,010 notes, and a run broke with 505 notes judged
- **WHEN** a visitor opens its step chart
- **THEN** the run's marker sits at the 500th judged moment

#### Scenario: two runs on one note
- **GIVEN** two runs broke on the same judged moment of a chart, both losing their life
- **WHEN** a visitor opens its step chart
- **THEN** one marker reads ×2 there

### Requirement: STEPS-016 Each kind of ending has its own marker and legend entry
The rail beside the strip MUST draw each kind of ending as the table says, a marker that counts more than one run
reading ×N, and the map MUST tick its right edge at each marker in that marker's color, thicker the more runs it
counts; on a strip too narrow for the rail, every marker sits in the time gutter (see STEPS-009). The legend MUST add an
entry for each kind the rail drew. A signed-in viewer's own placed runs MUST also be
marked as theirs on the rail and on the map, with the legend entry "Your runs".

| Ending | Where its marker sits on a strip that fits | Legend entry |
|---|---|---|
| the lifebar ran out | the near column | the Pass G command art on Phoenix 2, "Life Bar Break" on Phoenix |
| a walk-off | the near column | "Walk off" |
| a Stage Pass | the far column | "Stage Pass" |
| broken runs that reached the end of the chart | just past the last note, in muted ink | none |

#### Scenario: a viewer's own run
- **GIVEN** PlayerOne is signed in and broke on Altale S21 on Phoenix 2 when their lifebar ran out
- **WHEN** they open Altale S21's step chart on Phoenix 2
- **THEN** their run is marked as theirs on the rail
- **AND** the legend shows the Pass G command art and "Your runs"

### Requirement: STEPS-017 Pointing at a marker explains it
Pointing at a marker MUST show its time, and after it what the table says, followed by ×N when the marker counts more
than one run, except for the marker at the end of the chart.

| Marker | Shows |
|---|---|
| the lifebar ran out, on Phoenix 2 | the Pass G command art |
| the lifebar ran out, on Phoenix | "Life Bar Break" |
| a walk-off | "Walk off" |
| a Stage Pass whose plate or grade was named | the command art for each plate and grade named among its runs, at most three |
| a Stage Pass with nothing named | "Unknown Break" |
| broken runs that reached the end | "1 broken run made it to the end" or "{0} broken runs made it to the end" |

#### Scenario: an unnamed Stage Pass
- **GIVEN** three runs on a Phoenix 2 chart ended on the same note by a Stage Pass, none of them named
- **WHEN** a visitor points at that marker
- **THEN** it shows the marker's time and "Unknown Break ×3"

### Requirement: STEPS-018 `GET Charts/StepChart/{chartId}` answers a chart's step chart on a mix
`GET Charts/StepChart/{chartId}` MUST take the mix as `mix`, its name in any letter case, and answer Not Found when
`mix` is missing or names no mix, and when the chart has no step chart on that mix (see STEPS-001). Otherwise it MUST
answer the fields below, marked with a version tag that changes with every banking, kept by browsers and shared caches
for up to an hour before they check again, and answer Not Modified to a request that already holds the current tag. A
new banking MUST show from the next read on the server.

| Field | What it holds |
|---|---|
| `vintage` | the snapshot release the step chart was banked from |
| `panels` | 5 or 10 |
| `aligned` | whether the simfile matched (see STEPS-004) |
| `visibility` | `Full` for the step chart with markers, `StepsOnly` without |
| `noteCount`, `implied` | the mix's judged note count it was judged against, and the file's implied total |
| `meter` | the listed level, or null |
| `rows` | each `[time, panel mask, left-foot mask, quantization, beat or null]` |
| `holds` | each `[panel, start, end, 1 for the left foot or 0]` |
| `segments` | each `[start, end, eNPS or null, level or null, skill names, pace or null]`, pace `vf`, `f`, `s` or `vs` |
| `ranges` | each `[start, end]` |

#### Scenario: a chart with no step chart on Rise
- **GIVEN** Altale S21 has a banked step chart
- **WHEN** a browser asks for `GET Charts/StepChart/{chartId}?mix=rise` for Altale S21
- **THEN** the answer is Not Found

### Requirement: STEPS-019 `GET Charts/StepChart/{chartId}/Breaks` answers where runs ended
`GET Charts/StepChart/{chartId}/Breaks` MUST take `mix` as STEPS-018 does and answer Not Found when it is missing or
names no mix. For a chart without a step chart with markers on that mix, or with no stage break and no broken run
recorded on it, it MUST answer the
fields below with every count 0 and both lists empty; otherwise it MUST answer them as STEPS-015 places the runs, the
markers in time order and `yours` filled only for a signed-in viewer. Each answer MUST be kept only by the asking
browser, for up to five minutes, and a newly saved run MUST show on the server within five minutes.

| Field | What it holds |
|---|---|
| `total`, `life`, `walk`, `pass` | how many placed runs there are in all and of each kind |
| `unplaced` | how many stage breaks had no judgments recorded |
| `finished` | how many broken runs reached the end of the chart |
| `yours` | the times of the viewer's own placed runs |
| `pins` | each marker: `t` its time, `n` how many runs, `from` and `to` both its time, `cause` (`life`, `walk` or `pass`), `cmds` the command art it shows |

#### Scenario: a chart where nobody broke
- **GIVEN** a Phoenix chart shows its step chart with markers, and no run on it has ended mid-chart or broken
- **WHEN** a browser asks for its breaks on Phoenix
- **THEN** every count is 0 and `yours` and `pins` are empty
