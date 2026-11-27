---
prefix: SPEED
---
# Speed - a folder banded by notes per second

## Purpose

The Speed tier list says how fast a chart is for its folder: each folder's charts are banded Very Slow, Slow, Mid
Tempo, Fast or Very Fast by how far their notes per second sit from the rest of the folder, so "Fast" means fast next
to the other charts of that type and level rather than against a fixed number. The bands are a measurement, not a
difficulty judgement. They are built from the notes per second banked from PIU Center (see PIUC-010), rebuilt after
each PIU Center run or when the maintainer asks, and kept per mix. The Speed view on `/TierLists` sections a folder
by them, its picture is named as DLIMG-013 says, and the chart page and Chart Details name a chart's band among its
skills (see SKILLS-021). PIU Center's own analysis is not described here.

## Requirements

### Requirement: SPEED-001 A rebuild starts when PIU Center data lands or the maintainer asks
A mix's Speed tier list MUST be rebuilt only in the ways the table gives, one rebuild for each mix named, each apart
from the others so that one mix's rebuild failing leaves the others to run. It MUST have no recurring job of its own:
it follows every PIU Center run (see PIUC-001), the Monday crawl (see PIUC-002) among them.

| A rebuild starts from | Mixes rebuilt | Who |
|---|---|---|
| `PiuCenterDataIngestedEvent`, at the end of a PIU Center run (see PIUC-016) | every mix the event names | nobody: it follows the run |
| "Rebuild {mix} Speed tier list" on the admin home, confirmed as NAV-019 says, which is for the maintainer (see NAV-017) | the mix on the button: Phoenix or Phoenix 2 | the maintainer |

#### Scenario: a crawl lands
- **GIVEN** a PIU Center run has rebuilt the folder baselines for Phoenix and Phoenix 2
- **WHEN** it publishes `PiuCenterDataIngestedEvent` naming both
- **THEN** a Speed tier list rebuild runs for Phoenix
- **AND** another runs for Phoenix 2

### Requirement: SPEED-002 Each folder is banded among its own measured charts
A rebuild for a mix MUST band every chart the mix holds that has notes per second banked, a banked zero included,
within its folder: the charts of its chart type at its level on that mix, so where a mix's tier list folder holds two
chart types each type is banded apart. A chart MUST NOT be banded in the cases the table gives.

| A chart on the mix | Banded |
|---|---|
| with notes per second banked, in a folder of two or more such charts that do not all share one value | yes, among those charts |
| with no notes per second banked | no |
| alone in its folder with notes per second banked | no |
| in a folder whose charts with notes per second all have the same value | no |

#### Scenario: a lone measured chart
- **GIVEN** a folder in which only one chart has notes per second banked
- **WHEN** its mix's Speed tier list is rebuilt
- **THEN** no chart in that folder is banded

#### Scenario: a folder without a spread
- **GIVEN** a folder whose three measured charts all run at 9.5 notes per second
- **WHEN** its mix's Speed tier list is rebuilt
- **THEN** no chart in that folder is banded

### Requirement: SPEED-003 Five bands by distance from the folder's mean
A banded chart's band MUST be set by its distance from its folder's mean notes per second, measured in the folder's
standard deviations taken as a sample's, as the table gives, before an end band folds (see SPEED-004).

| Distance from the folder's mean, in standard deviations | Band |
|---|---|
| below −1.5 | Very Slow |
| from −1.5 up to, not including, −0.5 | Slow |
| from −0.5 to 0.5, both included | Mid Tempo |
| above 0.5, up to and including 1.5 | Fast |
| above 1.5 | Very Fast |

#### Scenario: the band edges
- **GIVEN** a D22 folder whose charts average 10.0 notes per second with a standard deviation of 2.0
- **WHEN** its mix's Speed tier list is rebuilt
- **THEN** a chart at 11.0 notes per second is Mid Tempo
- **AND** a chart at 11.2 is Fast
- **AND** a chart at 13.0 is Fast
- **AND** a chart at 7.0 is Slow

### Requirement: SPEED-004 A thin end band folds inward
A Very Fast band holding one to three of a folder's charts MUST fold into the nearest band slower than it that holds a
chart, and then a Very Slow band holding one to three charts, counted after that fold, MUST fold into the nearest band
faster than it that holds a chart. Slow, Mid Tempo and Fast MUST NOT fold, and each end band MUST fold at most once.

#### Scenario: two lone outliers
- **GIVEN** an S21 folder whose ten charts run at 8, 9, 9, 10, 10, 10, 10, 11, 11 and 12 notes per second
- **WHEN** its mix's Speed tier list is rebuilt
- **THEN** the chart at 12 is Fast, with the two at 11
- **AND** the chart at 8 is Slow, with the two at 9
- **AND** the four at 10 are Mid Tempo

### Requirement: SPEED-005 What a rebuild keeps
A rebuild MUST keep, for each chart it bands, its band and its notes per second rounded to hundredths, in place of what
an earlier rebuild kept for that chart on that mix. A chart the rebuild does not band MUST keep the band an earlier
rebuild gave it, and a rebuild that bands no chart MUST change nothing. Pages MUST show the kept bands from the next
time they read the mix's Speed tier list after the rebuild has saved it.

#### Scenario: a band moves
- **GIVEN** a Phoenix 2 D23 chart kept as Mid Tempo by the last rebuild
- **WHEN** a rebuild after a new PIU Center run bands it Fast
- **THEN** it is kept as Fast on Phoenix 2
- **AND** its band on Phoenix is unchanged

#### Scenario: a chart left out keeps its band
- **GIVEN** a chart kept as Slow, whose folder now has only that chart with notes per second banked
- **WHEN** its mix's Speed tier list is rebuilt
- **THEN** it is still kept as Slow

### Requirement: SPEED-006 The Speed view is offered only where the folder has bands
`/TierLists` MUST offer a "Speed" view beside its other views, for every visitor signed in or not - a button, and an
entry in the View select the page shows in its place on narrow screens - when the mix in view's own Speed tier list
holds a band for at least one chart of the folder shown, and MUST NOT offer it otherwise. Phoenix 2 MUST NOT borrow
Phoenix's Speed tier list. A Speed view the page remembers (see TIERS-025), or one carried into a folder without
bands, MUST show the Community view instead.

#### Scenario: Phoenix 2 before its first rebuild
- **GIVEN** Phoenix has a Speed tier list and Phoenix 2 has none
- **WHEN** a visitor whose mix in view is Phoenix 2 opens `/TierLists/Double/22`
- **THEN** no "Speed" view is offered

#### Scenario: moving to a folder without bands
- **GIVEN** a visitor is on the Speed view of a folder with bands
- **WHEN** they pick a folder none of whose charts has a band
- **THEN** the folder is shown in the Community view
- **AND** no "Speed" view is offered

### Requirement: SPEED-007 The Speed view's sections
The Speed view MUST section the folder by band, slowest to fastest, showing only the bands that hold one of its
charts, each section named for its band and colored with the Speed colors (see THEME-015) rather than by how the
viewer does in it. Each section's heading MUST carry the band's span as "{low}–{high} NPS", the lowest and highest
notes per second among its charts, each written to at most one decimal place. The folder's charts with no band MUST
follow, last, under "Speed not measured", uncolored and in the list's own order. Within each band the charts MUST
follow the Shown Difficulty as TIERS-008 orders them. The view MUST carry a caption crediting PIU Center for the skill
data, and its cards and rows MUST NOT wear a Very Fast or Very Slow chip (see SKILLS-001).

#### Scenario: a banded folder
- **GIVEN** a folder holds three Slow charts at 9.8, 10.2 and 10.4 notes per second, five Mid Tempo ones and two with no band
- **WHEN** a visitor opens its Speed view
- **THEN** the sections read Slow, then Mid Tempo, then "Speed not measured" holding the two
- **AND** the Slow heading carries "9.8–10.4 NPS"

### Requirement: SPEED-008 The Speed tier list is not on the API
The API MUST NOT serve the Speed tier list: it is none of the lists the v1 tier list reads serve (see CTIER-017), and
`GET api/v2/tier-lists/speed` is refused as an unknown tier list (see CTIER-018).

#### Scenario: asking v2 for Speed
- **GIVEN** the Phoenix Speed tier list holds bands
- **WHEN** a tool calls `GET api/v2/tier-lists/speed?mix=Phoenix`
- **THEN** the answer is a 404 problem whose detail is "Unknown tier list. Valid values: score-difficulty, pass-difficulty, pg-difficulty"
