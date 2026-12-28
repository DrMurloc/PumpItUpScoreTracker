---
prefix: HMLIST
claims:
  jobs: [rebuild-hardmode-charts]
  events: [HardmodeChartsRebuiltEvent]
---
# Hardmode charts - the week's rarest charts and the difficulty glow

## Purpose

Once a week PIU Scores counts which Phoenix 2 charts players actually keep in their PUMBILITY top 50s: every full fifty
of every PIU Scores account and of every board player on the official boards votes, and each folder from level 14 up
gives up its least-held charts as the week's Hardmode charts and names its most-held charts as the other end. The week's
Hardmode charts are what Hardmode is priced over: the Hardmode pools, the Hardmode tab and leaderboard, the Hardmode
highlights and milestones on a session (see HILITE-014), and Suggested Charts' Hardmode filter (see SUGGEST-018) all
read them, and each has its own spec. Both ends light the difficulty glow: a chart's difficulty bubble glows red when
the chart is one of the week's Hardmode charts and mint when it is one of its folder's most held, for every visitor,
until a signed-in player switches "Show difficulty glow" off. That holds for every bubble of a chart, wherever it is
drawn. The glow is not Hardmode: the Hardmode switch, which keeps
Hardmode off a player's sessions, Discord cards and the highlight feeds, has its own spec (see HARDMODE-014,
HARDMODE-015) and never touches the glow. The board players are read from PIU Scores' copy of the official boards; the
official site's own behavior is not described here.

## Requirements

### Requirement: HMLIST-001 Phoenix 2's Hardmode charts are rebuilt every Sunday
The week's Hardmode charts MUST be built for Phoenix 2 alone, and every other mix MUST have none. Where recurring
jobs are not parked (`PreventRecurringJobs`), `rebuild-hardmode-charts` MUST rebuild them every Sunday at 18:00 UTC. That
is timed for after the day's import of the official boards (see SWEEP-001), but the rebuild doesn't wait for one: it
counts the board players of the last sealed week either way (see HMLIST-002).
Every way a rebuild starts, in the table, MUST rebuild Phoenix 2 and only Phoenix 2, the same way.

| A rebuild starts from | Who |
|---|---|
| `rebuild-hardmode-charts`, on its schedule | nobody: it runs on its own |
| `rebuild-hardmode-charts`, run by hand from the job dashboard (see JOBS-007) | the maintainer |
| "Rebuild Hardmode charts" on the admin home (see NAV-019) | the maintainer |

#### Scenario: the Sunday run
- **GIVEN** recurring jobs are not parked
- **WHEN** it is 18:00 UTC on Sunday 2026-11-29
- **THEN** `rebuild-hardmode-charts` rebuilds the Phoenix 2 Hardmode charts
- **AND** no other mix gets Hardmode charts

### Requirement: HMLIST-002 Every full fifty votes, from accounts and board players alike
A rebuild MUST count the PUMBILITY pools in the table, and only those holding fifty charts: a pool with fewer than
fifty charts MUST NOT vote at all. Each pool's fifty MUST be its fifty most valuable charts, most valuable first, each
priced by Phoenix 2's per-chart formula (see PMBCALC-001), charts of equal value ordered by chart id. An account's
charts MUST come from its personal bests on Phoenix 2 at every level, whether the account is public or private, as
the second table says. A board player's pools MUST be the priced charts and full pools of RANKINGS-021, from the last sealed
week, so a board tag linked to an account votes only through the account.

| Voter | Their pools |
|---|---|
| A PIU Scores account | all, singles, doubles |
| A board player (see RANKINGS-021) | all, singles, doubles |

| An account's personal best on Phoenix 2 | In the account's pools |
|---|---|
| a single or a double with a score, not broken | its value, at its plate, or at the plate its score is expected to carry when it has none |
| a broken best, or one with no score | left out |
| a best worth nothing, every chart below level 10 included (see PMBCALC-004) | left out |
| a co-op chart, or any type other than single and double | left out |

#### Scenario: a short pool does not vote
- **GIVEN** PlayerOne holds 50 valuable singles and 31 valuable doubles on Phoenix 2
- **WHEN** the Hardmode charts are rebuilt
- **THEN** PlayerOne's all pool and singles pool vote
- **AND** their doubles pool does not vote

### Requirement: HMLIST-003 A chart's weighted holds and its holders
Every chart in a voting pool MUST earn 51 minus its slot in that pool, 50 at slot 1 down to 1 at slot 50, and a
chart's weighted holds MUST be the sum over every voting pool that holds it, so one player's all pool and singles pool
each add their own slot. A chart's holders MUST be the number of voters with at least one voting pool that holds it,
each voter counted once however many of their pools hold it. A chart no voting pool holds MUST have no weighted holds
and no holders, and is unheld.

#### Scenario: one player, two pools
- **GIVEN** PlayerTwo's only voting pools are all and singles, and an S21 chart sits at slot 3 of the first and slot 2 of the second, and no other voter holds it
- **WHEN** the Hardmode charts are rebuilt
- **THEN** that chart has 48 + 49 = 97 weighted holds
- **AND** it has 1 holder

### Requirement: HMLIST-004 Each folder from level 14 up, rarest first
A rebuild MUST look at every Phoenix 2 folder of singles and every folder of doubles at level 14 and above; a folder
below level 14 MUST give up no chart, even though its charts still fill the voting pools. A folder MUST hold the
Phoenix 2 charts of its type and level that a perfect game would be worth something on, and its charts MUST be read
rarest first in the order of the table.

| Order | By |
|---|---|
| first | fewest weighted holds |
| then | highest kept scoring level (see SCLVL-001), a chart without one, or with one of zero or less, reading as its own level |
| then | song name, ignoring letter case |

#### Scenario: a folder below 14
- **GIVEN** nobody holds three of the charts in the Doubles 12 folder
- **WHEN** the Hardmode charts are rebuilt
- **THEN** no D12 chart is among the week's Hardmode charts

#### Scenario: two charts tied on weighted holds
- **GIVEN** two S22 charts have 40 weighted holds each, one with a scoring level of 22.6 and the other of 22.1
- **WHEN** the S22 folder is read rarest first
- **THEN** the one at 22.6 comes first

### Requirement: HMLIST-005 How many charts a folder gives up to Hardmode
Each folder MUST give up its rarest charts, in the order of HMLIST-004, as the week's Hardmode charts, as many as the
table says, where the quarter is the folder's size divided by four and rounded down, and the unheld count is how many
of its charts are unheld (see HMLIST-003). A folder MUST NOT give up more charts than it holds.

| Folder size | Charts it gives up |
|---|---|
| 0 | none |
| 1 to 4 | its unheld count, but at least 1 |
| 5 or more | 25 or the quarter, whichever is fewer; or its unheld count, when that is more |

| Examples | Size | Unheld | Gives up |
|---|---|---|---|
| a large folder | 170 | 0 | 25 |
| a middling folder | 66 | 0 | 16 |
| a folder most nobody holds | 66 | 40 | 40 |
| a tiny folder everyone holds | 4 | 0 | 1 |
| a tiny folder nobody holds | 4 | 4 | 4 |

#### Scenario: a tiny folder keeps its one chart
- **GIVEN** the Singles 26 folder holds two charts, 1948 and Paradoxx, both held, and Paradoxx has more weighted holds
- **WHEN** the Hardmode charts are rebuilt
- **THEN** 1948 S26 is one of the week's Hardmode charts
- **AND** Paradoxx S26 is not

### Requirement: HMLIST-006 Each folder's most-held charts
Each folder of HMLIST-004 MUST also name its most-held charts: at most 25 or the folder's quarter, whichever is
fewer, taken most weighted holds first, then lowest kept scoring level, a missing one or one of zero or less reading
as the chart's own level, then song name ignoring letter case. A most-held chart MUST NOT be one of the week's Hardmode
charts and MUST NOT be unheld, so a folder may name fewer, and a folder of three charts or fewer MUST name none. The
most-held charts MUST feed the difficulty glow alone: nothing is priced against them.

#### Scenario: a folder of twenty
- **GIVEN** the Doubles 23 folder holds 20 charts, all held
- **WHEN** the Hardmode charts are rebuilt
- **THEN** its 5 most-held charts are named
- **AND** none of them is among the 5 charts it gives up to Hardmode

### Requirement: HMLIST-007 A rebuild replaces the week's lists, then says so
A rebuild that has anything to count (see HMLIST-008) MUST replace the mix's Hardmode charts and most-held charts
together, both or neither, so the two ends always come from the same count, and only then publish
`HardmodeChartsRebuiltEvent`, carrying the mix, how many Hardmode charts it wrote and how many voting pools it
counted. That event MUST reprice every Hardmode pool against the new list (see HARDMODE-004, BOARDS-013). Each listed
chart MUST keep what the table names, which the Hardmode tab reads (see HARDMODE-012, HARDMODE-013).

| Kept for each chart | What it is |
|---|---|
| weighted holds | as HMLIST-003 |
| holders | as HMLIST-003 |
| folder size | how many charts its folder holds (see HMLIST-004) |
| folder count | how many charts that folder gave up, or named as most held |

#### Scenario: last week's charts leave
- **GIVEN** last week's list holds a D24 chart, and this week's count no longer puts it among the D24 folder's rarest
- **WHEN** the Hardmode charts are rebuilt
- **THEN** that D24 chart is no longer one of the week's Hardmode charts
- **AND** `HardmodeChartsRebuiltEvent` is published for Phoenix 2

### Requirement: HMLIST-008 A rebuild with nothing to count changes nothing
A rebuild MUST write nothing and publish nothing when the mix has no singles or doubles a perfect game would be worth
something on, or when no voter holds a full pool, so the last lists built stay as they were. Until a mix's lists have
been built at least once, the mix MUST have no Hardmode charts and no most-held charts.

#### Scenario: an empty census
- **GIVEN** the Phoenix 2 Hardmode charts were built last Sunday, and no account or board player now holds a full pool
- **WHEN** the Hardmode charts are rebuilt
- **THEN** last Sunday's Hardmode charts and most-held charts stay
- **AND** no `HardmodeChartsRebuiltEvent` is published

### Requirement: HMLIST-009 A rebuilt list is read from the next read after it
Every surface that reads the week's lists MUST read a rebuilt list from the next time it reads them after the
rebuild. The difficulty glow MUST read the lists once per page load and keep that read while the page stays open, so
a page opened before a rebuild MUST go on glowing as the earlier lists say, whatever it draws, until it is loaded
again.

#### Scenario: a page loaded again after the rebuild
- **GIVEN** PlayerThree loaded `/Charts` at 17:50 UTC on Sunday, when an S21 chart's bubble glowed red, and the 18:00 UTC rebuild left that chart out
- **WHEN** PlayerThree loads `/Charts` again at 18:30 UTC
- **THEN** that chart's bubble does not glow

### Requirement: HMLIST-010 The difficulty glow marks both ends of a folder
Every difficulty bubble that stands for a chart MUST glow as the table says, wherever PIU Scores draws it and whatever
state the chart is in there: on a page, in the site search, on a chart that is switched off (see GAMELIB-019), in a
downloaded picture and in a Discord post or reply (see BOT-018). Only the viewer's own switch may turn it off (see
HMLIST-011), and a Discord message, which has no one viewer, MUST always show it. A bubble that stands for a folder
has no chart to glow for and MUST NOT glow. On a page a bubble MUST carry the table's hover text, and one that does not
glow MUST carry none about the glow. The two colors are THEME-017's.

| The chart, on its mix | The bubble | Its hover text on a page |
|---|---|---|
| one of the week's Hardmode charts | glows red | "Almost nobody holds this in a PUMBILITY top 50 — one of this week's Hardmode charts." |
| one of its folder's most-held charts, and not a Hardmode chart | glows mint | "One of the most-held charts in this folder's PUMBILITY top 50s." |
| neither, or on any mix but Phoenix 2 | no glow | none |

#### Scenario: the same chart on Phoenix
- **GIVEN** an S21 chart is one of the week's Phoenix 2 Hardmode charts
- **WHEN** a visitor whose mix in view is Phoenix looks at that chart's bubble
- **THEN** the bubble does not glow

#### Scenario: a most-held chart
- **GIVEN** a D22 chart is one of the D22 folder's most-held charts on Phoenix 2
- **WHEN** a visitor who is not signed in sees its bubble on Phoenix 2
- **THEN** the bubble glows mint
- **AND** its hover text reads "One of the most-held charts in this folder's PUMBILITY top 50s."

#### Scenario: outside a page
- **GIVEN** an S21 chart is one of the week's Phoenix 2 Hardmode charts, and PlayerTwo passes it
- **WHEN** PlayerTwo downloads the picture of their session, and their community's channel gets its card
- **THEN** the chart's bubble glows red in the picture and in the channel

### Requirement: HMLIST-011 Show difficulty glow is on until a player switches it off
A visitor who is not signed in MUST always see the glow. A signed-in player MUST see it unless they switched "Show
difficulty glow" off in Score colors and glow on `/Account` (see PEERS-001), described there as "On the bubbles: red
on charts almost nobody holds in a PUMBILITY top 50, green on the ones most players hold. Phoenix 2 only."; the switch
MUST start on, and MUST be saved as it is flipped (`Universal__HideHardmodeMark`, see ACCOUNT-023), switching it off
writing a value and switching it on clearing it, kept on the account (see ACCOUNT-014). A saved switch MUST apply from
the next page load, and a page already open MUST keep the glow it opened with, but for the setting's own window. The
Hardmode switch (see HARDMODE-014) MUST NOT change the glow, and the glow switch MUST NOT change Hardmode.

#### Scenario: switching the glow off
- **GIVEN** PlayerFour, signed in, switched "Show difficulty glow" off
- **WHEN** they next load a page that shows the bubble of one of the week's Phoenix 2 Hardmode charts
- **THEN** the bubble does not glow

#### Scenario: Hardmode off, glow on
- **GIVEN** PlayerFive has never turned the Hardmode switch on and has never touched "Show difficulty glow"
- **WHEN** they look at the bubble of one of the week's Phoenix 2 Hardmode charts
- **THEN** the bubble glows red
