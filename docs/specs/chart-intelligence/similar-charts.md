---
prefix: SIMILAR
claims:
  api: ["GET api/v2/charts/{chartId}/similar"]
  jobs: [recalculate-chart-similarity]
---
# Similar charts - the charts that play like this one

## Purpose

Every chart on Phoenix, Phoenix 2, Rise and Rise Arcade has a short list of the charts that pose the same kind of
problem: the same step patterns, at the same kind of intensity. Every day a job compares each chart with the charts
near its level and keeps its twenty closest, the similarity graph. Readers find them under "Charts like this" on the
chart page, where they can reorder them by difficulty, narrow what the chart is compared against or ask for the least
alike, and on the chart details dialog's `Stats` tab; the `/piu chart` card and Suggested Charts read the graph too,
and the API works its answer out when asked. Similarity is measured only from PIU Center's analysis of each chart,
which PIU Scores banks (see PIUC-010); how PIU Center analyses a chart is not described here. A chart PIU Center never
analysed has no similar charts, which is why the shelf can say there isn't enough data yet.

## Requirements

### Requirement: SIMILAR-001 Similarity is measured from PIU Center's analysis alone
How alike two charts are MUST be measured only from what PIU Center's banked analysis says each one is made of - its
badge coverage and its step analysis - and the song's length, never from anyone's scores, which decide only which
pairs are compared (see SIMILAR-003); a pair MUST be compared only as the table allows.

| Pair | Compared |
|---|---|
| two Singles charts, or two Doubles charts, of different songs | yes, within the reach SIMILAR-003, SIMILAR-012 and SIMILAR-014 give |
| two charts of the same song, the song name read with letter case ignored | never |
| a co-op chart and any chart | never |
| a chart with no banked badge coverage, or no step analysis, and any chart | never: it has no similar charts and is no chart's similar chart |

#### Scenario: a song's own charts
- **GIVEN** Conflict has a D21 and a D22 on Phoenix, both analysed by PIU Center
- **WHEN** `recalculate-chart-similarity` runs for Phoenix
- **THEN** neither chart lists the other as a similar chart

### Requirement: SIMILAR-002 How a pair is scored
A pair's score MUST be its skill score raised to 0.75 times its intensity score raised to 0.25, each part between 0 and
1 and a part under 0.01 counted as 0.01, measured as the table says; with it MUST come the badges the pair shares.

| Part | How it is measured |
|---|---|
| Skill | each badge's coverage is squared, and the score is 1 minus the sum of the two charts' differences in squared coverage over the sum of both charts' squared coverage, across every badge either chart carries; a badge neither carries counts for nothing |
| Intensity | three dimensions: NPS, the share of the song spent in sustained runs (sustain time over the song's length) and the share spent in bursts (time under tension less sustain time, never below 0, over the song's length); a song with no length has neither share |
| Each intensity dimension | read as how far the chart sits from the average of the charts of its own level it is compared within, in standard deviations, 0 when they are all alike; a pair's closeness is 1 minus the difference over 3, kept between 0 and 1 |
| Intensity combined | a weighted geometric mean of the closenesses, sustain 0.40, bursts 0.40 and NPS 0.20, over the dimensions both charts have, a closeness under 0.01 counted as 0.01 |
| Shared badges | up to five badges both charts carry, each at the lower of the two coverages, highest first and ties by badge name |

#### Scenario: same speed, different bursts
- **GIVEN** two D21s run at the same NPS with almost the same sustained share, and one spends half its length in bursts while the other spends a tenth
- **WHEN** the pair is scored
- **THEN** its intensity score is low, because the bursts dimension cannot be outvoted by the other two

### Requirement: SIMILAR-003 The similarity graph is rebuilt every day at 12:00 UTC
Where recurring jobs are not parked (`PreventRecurringJobs`), `recalculate-chart-similarity` MUST run every day at
12:00 UTC for Phoenix, Phoenix 2, Rise and Rise Arcade, and MUST NOT build a similarity graph for any other mix, whose
charts then have no similar charts from the graph. A run MUST compare, within each of the mix's Singles and Doubles
folders as its read of the mix's charts holds them (see CATALOG-012), every pair within reach as the table says, and
MUST replace each chart's similar charts with its twenty best-scoring, best first, whatever their score; a chart with
none MUST be left with none. The maintainer MUST be able to run it by hand (see JOBS-007).

| Within reach | Rule |
|---|---|
| Folder | the same Singles or Doubles folder on the mix (see CATALOG-008): a Single Performance chart is compared with the Singles, a Double Performance or Half-Double chart with the Doubles |
| Level | at most 1 level apart, with no cost for the distance |
| Scoring level | at most 1.25 apart when both charts have a kept scoring level on the mix (see SCLVL-001); not checked when either has none |

#### Scenario: a chart two levels away
- **GIVEN** a Phoenix D21 and a D23 that share nearly every badge
- **WHEN** `recalculate-chart-similarity` runs
- **THEN** neither is among the other's similar charts

### Requirement: SIMILAR-004 One match floor, 0.55
A similar chart MUST count as a match when its score is at least 0.55, and every surface that tells matches apart
from the rest MUST use that one floor.

#### Scenario: just under the floor
- **GIVEN** a chart's best similar chart scores 0.5496
- **WHEN** a reader opens the chart's page
- **THEN** that chart is not shown as a match

### Requirement: SIMILAR-005 Where a chart's similar charts are shown
Each surface in the table MUST show a chart's similar charts as it says, on the mix the surface shows the chart on, and
every surface MUST leave out a similar chart that mix does not hold.

| Surface | Which, and in what order |
|---|---|
| Charts like this on the chart page, once its live connection is up | the shelf (see SIMILAR-006 to SIMILAR-014) |
| Charts like this in the chart page's first response | the matches, best first, as links (see CPAGE-019) |
| Charts like this on the chart details dialog's `Stats` tab | the matches, best first (see SIMILAR-015) |
| The `/piu chart` card's "Similar charts" (see BOT-013) | the first five similar charts, best first, whatever their score, each with its match percentage |
| Suggested Charts' Hot Streak goal (see SUGGEST-016) | matches only |
| `GET api/v2/charts/{chartId}/similar` | worked out when asked, never read from the graph (see SIMILAR-016) |

#### Scenario: the Discord card
- **GIVEN** a chart's similar charts score 0.62, 0.58, 0.51, 0.49, 0.47 and 0.44 on Phoenix 2
- **WHEN** a player asks `/piu chart` for it on Phoenix 2
- **THEN** the card lists the first five, the 0.51, 0.49 and 0.47 charts included

### Requirement: SIMILAR-006 Charts like this: the matches, then the ones that did not make the cut
The chart page MUST carry a "Charts like this" section, "From the similarity graph — evidence-weighted, rebuilt
nightly.", whose shelf MUST show the chart's similar charts as the table says, each as a card (see SIMILAR-007), in the
order chosen (see SIMILAR-008).

| The chart's similar charts | The shelf shows |
|---|---|
| at least one match | the matches; below them "Didn't quite make the cut ({n})", folded, holding the first ten that are not matches in the order chosen, `n` counting those shown |
| none at the floor | "No significant matches — here's the closest we could find." and the first ten |
| none at all | "Not enough data yet to name similar charts — the graph rebuilds nightly." |

#### Scenario: a chart PIU Center never analysed
- **GIVEN** a Phoenix 2 chart has no banked step analysis
- **WHEN** a reader opens its page
- **THEN** Charts like this says "Not enough data yet to name similar charts — the graph rebuilds nightly."

#### Scenario: matches and near misses
- **GIVEN** a chart has 4 matches and 16 similar charts under the floor
- **WHEN** a reader opens its page
- **THEN** the shelf shows the 4 matches
- **AND** "Didn't quite make the cut (10)" holds ten more

### Requirement: SIMILAR-007 A similar chart's card
Each card on the shelf MUST show what the table says, and its video MUST behave as VIDEO-003 states.

| Part | Shows |
|---|---|
| Art | the song's jacket with the chart's difficulty bubble |
| Title | the song name, the whole name in its tooltip, and a link icon, "Open chart details", to the chart's address on the mix (see CPAGE-001) |
| Match | the score as a whole percentage, rounded |
| Meta line | the step artist when one is known, then the mix the chart first appeared in, then "{0} BPM" with the song's BPM: one number, or for a song whose BPM changes its lowest BPM and its highest (`150 ~ 200 BPM`) |
| "Matched on" | up to three shared badges whose shared coverage is at least 15%, by their display name (see SKILLS-022) and percentage; then `NPS` as "10.7 → 11.9", `Sustain` and `Bursts` as "22% → 24%", the chart asked about first, each only when both charts have it; left out when there is no chip |

#### Scenario: a trace of a badge
- **GIVEN** a similar chart shares the bracket badge at 50% and another badge at 8% with the chart asked about
- **WHEN** a reader looks at its card
- **THEN** "Matched on" names Brackets 50% and not the other badge

### Requirement: SIMILAR-008 Ordering the shelf by difficulty
Under "Order by" the shelf MUST offer `No sorting`, `Pass Difficulty` and `Score Difficulty`, and MUST open on
`Pass Difficulty` with `Personalized` off whenever a chart's page is opened. Each order MUST put the charts easiest
first as the table says, a chart it cannot place last and charts that tie by score, highest first, and the shelf MUST
say "Reordering…" and hold its controls while it reorders. Every difficulty order MUST read Phoenix's tier lists and
the scoring levels the shelf reads (see SCLVL-008), whatever mix the chart is shown on.

| Order | `Personalized` | Easiest first by | The shelf's hint |
|---|---|---|---|
| `No sorting` | not offered | score, the strongest match first | "Strongest match first — no difficulty applied" |
| `Pass Difficulty` | off | Phoenix's community Pass Difficulty list (see SIMILAR-009) | "Easiest to clear first, from the community Pass tier list" |
| `Pass Difficulty` | on | the reader's personalized PUMBILITY list on Phoenix (see SIMILAR-009) | "Best for your PUMBILITY first, from players at your level" |
| `Score Difficulty` | off | the scoring level: Phoenix's kept level, else the chart's level on Phoenix; a chart Phoenix does not hold placed last | "Easiest to score first, by scoring level" |
| `Score Difficulty` | on | the reader's personalized Score Difficulty list on Phoenix (see SIMILAR-009) | "Easiest to score first, from your Score tier list" |

#### Scenario: the strongest match first
- **GIVEN** a chart's matches are a D22 scoring 0.70 and a D20 scoring 0.60
- **WHEN** a reader picks `No sorting`
- **THEN** the D22 comes first

#### Scenario: a Phoenix 2 chart's shelf
- **GIVEN** a Phoenix 2 D21's two similar charts have kept scoring levels of 20.4 and 22.6 on Phoenix, and of 22.8 and 20.1 on Phoenix 2
- **WHEN** a reader picks `Score Difficulty` on its Phoenix 2 page
- **THEN** the chart at 20.4 on Phoenix comes first

### Requirement: SIMILAR-009 A tier list's place is read as a level
An order that reads a tier list MUST place each similar chart by its own level moved by its tier on Phoenix's list of
that level, for the chart type of the chart asked about, as the table says; a chart the list does not rate MUST be one
it cannot place.

| Tier (see TIERS-006) | On a PUMBILITY list (see PMBTL-004) | Placed at |
|---|---|---|
| 1+ Level Easier | `Staple` | its level less 0.45 |
| Very Easy | `Strong` | its level less 0.30 |
| Easy | `Solid` | its level less 0.15 |
| Medium | `Average` | its level |
| Hard | `Modest` | its level plus 0.15 |
| Very Hard | `Slim` | its level plus 0.30 |
| 1+ Level Harder | `Poor` | its level plus 0.45 |
| Not Rated | "Not in anyone's PUMBILITY" | not placed |

#### Scenario: two folders meet
- **GIVEN** a shelf holds a D21 the Pass Difficulty list calls 1+ Level Harder and a D22 it calls 1+ Level Easier
- **WHEN** the shelf is ordered by `Pass Difficulty`
- **THEN** the D21, placed at 21.45, comes before the D22, placed at 21.55

### Requirement: SIMILAR-010 Personalized needs a sign-in
While the shelf is ordered by difficulty it MUST show a `Personalized` checkbox, which a signed-in player MUST be able
to tick and a visitor who is not signed in MUST NOT, the checkbox then saying "Sign in to order by your own tier lists"
in its tooltip; the community orders MUST need no sign-in.

#### Scenario: a visitor
- **GIVEN** a visitor who is not signed in has a chart's page open
- **WHEN** they look at the shelf
- **THEN** `Personalized` cannot be ticked
- **AND** the shelf is still ordered by `Pass Difficulty`

### Requirement: SIMILAR-011 The Filter panel
When the chart has similar charts in the graph the shelf MUST offer `Filter`, carrying the number of filters applied,
which opens a panel of four filters, `Folder`, `Scoring level`, `BPM` and `NPS`, none on until switched on. The first
time the panel opens on a chart's page, each filter's range MUST open on the chart's own value as the table says, and
keep the range the reader sets from then on, on a track spanning the values the charts of its chart type on the mix
hold, widened to fit; a filter the chart has no value for MUST NOT switch on, its tooltip saying "This chart has no {0}
on record". The panel MUST say "Comparing {0} charts" while a filter is on, and "Switch on a filter to narrow what this
chart is compared against." while none is, and `Apply` MUST stay off while none is on or the count is 0. The count
MUST be the other charts of the chart's type on the mix inside every range switched on, read as SIMILAR-012 reads them
with two differences: no level bound while `Folder` is off, and the scoring levels the shelf reads (see SCLVL-008).

| Filter | Opens at | Written |
|---|---|---|
| `Folder` | the chart's level, 2 either side | the type's letters and the level, `D19` |
| `Scoring level` | the chart's scoring level as the shelf reads it, or its level when that gives none, 2.0 either side | to a tenth, `19.5` |
| `BPM` | the song's lowest BPM, 10 either side; cannot be switched on for a song with no BPM | whole BPM |
| `NPS` | the chart's NPS, 1.0 either side; cannot be switched on for a chart with none | to a tenth |

#### Scenario: switching on a filter
- **GIVEN** a reader has the panel open for a D21 with 40 other Doubles charts on the mix from D19 to D23
- **WHEN** they switch on `Folder`
- **THEN** its range reads D19 to D23
- **AND** the panel says "Comparing 40 charts"

### Requirement: SIMILAR-012 A filtered search compares the chart live
`Apply`, and the API (see SIMILAR-016), MUST compare the chart with every other chart of its own chart type on the mix
inside every range given, scoring each pair when asked rather than reading the graph, with no scoring-level reach and
no limit of twenty, and MUST answer every chart that scores, best first, with the number of charts compared. Each
intensity dimension MUST be read against the chart's whole chart type on the mix, never against the charts the ranges
left. Each range MUST be read as the table says, both ends included.

| Range | Read as |
|---|---|
| Level | a chart's level; an end not given is 1 level from the chart's own |
| Scoring level | a chart's kept scoring level on the mix (see SCLVL-001), or its level when it has none |
| BPM | the song's highest BPM at least the lower end, and its lowest BPM at most the upper end; a song with no BPM is left out |
| NPS | a chart's NPS; a chart with none is left out |
| (any) | a chart the mix does not hold, or a co-op chart, compares nothing; a chart without banked analysis is compared with its charts, and none scores |

#### Scenario: out of the graph's reach
- **GIVEN** a reader liked a Phoenix D18
- **WHEN** they apply a `Folder` range of D23 to D23
- **THEN** the shelf compares the D18 with every D23 on Phoenix

### Requirement: SIMILAR-013 What a filtered shelf says, and Clear
After `Apply` the shelf MUST show the results split as SIMILAR-006 says, in the order chosen, with a chip for each
filter applied, as `Folder D19–D23`, a `Clear` button and the line the table gives; `Clear`, beside the chips or in the
panel, MUST switch every filter off and put back the chart's similar charts from the graph.

| The search found | The shelf adds |
|---|---|
| matches | "Compared {0} charts ({1}) — {2} matches.", `{1}` naming each filter applied |
| no match | "Compared {0} charts ({1}) — none cleared the bar." |
| nothing that scores | "Compared {0} charts ({1}) — none cleared the bar.", in place of the shelf |

#### Scenario: a narrow BPM range
- **GIVEN** a reader applies `BPM 195–225` to a chart, and 12 charts fall in it of which 2 are matches
- **WHEN** the results show
- **THEN** the shelf says "Compared 12 charts (BPM 195–225) — 2 matches."

### Requirement: SIMILAR-014 The least matching charts
The panel MUST end with "Show the least matching charts instead"; while it is ticked the four filters MUST NOT switch
on and their ranges MUST be hidden, the tooltip saying "The opposite is picked from everything in reach, so ranges
don't apply to it", the panel MUST say "6 charts, chosen for being nothing like this one." and `Apply` MUST be on.
`Apply` then MUST show, under "Of everything within reach, these are the least like it.", the six lowest-scoring
charts, or fewer when fewer score, of the chart's own chart type on the mix within the level and scoring-level reach
SIMILAR-003 states, with no split at the match floor, in the order chosen, `No sorting` putting the least alike first;
when none scores, the shelf MUST go on showing the charts it showed. `Clear` MUST put back the similar charts.

#### Scenario: the opposite
- **GIVEN** a Doubles chart has 30 other Doubles charts within reach
- **WHEN** a reader ticks the least matching charts and applies
- **THEN** the shelf shows the six of them least like it, with no "Didn't quite make the cut"

### Requirement: SIMILAR-015 The chart details dialog shows the matches
The chart details dialog's `Stats` tab MUST show, under "Charts like this", the chart's matches on the dialog's mix,
best first, each as a row with its picture, difficulty and song and why it matches: how alike it is in percent, up to
three skills they share, and their NPS, Sustain and Bursts, the chart asked about first, each as SIMILAR-007 shows it. A
signed-in player's row MUST also hold their own score on it with its standing (see PEERS-011) and a To Do button (see
CHARTS-021), and MUST read "Not played" where they have none. It MUST say "No similar charts for this one yet." when it
has none, and on a mix scored by letter grade "Charts are compared on Phoenix, Phoenix 2 and RISE."; choosing one MUST
step into it as DETAILS-017 states.

#### Scenario: only charts under the floor
- **GIVEN** a chart's similar charts all score under 0.55
- **WHEN** a player opens its `Stats` tab
- **THEN** the tab says "No similar charts for this one yet."

### Requirement: SIMILAR-016 `GET api/v2/charts/{chartId}/similar`
`GET api/v2/charts/{chartId}/similar` MUST answer for the credentials APIAUTH-001 gives the catalog, within the limit
APIAUTH-008 states, MUST require `mix` (see APICONV-003) and MUST then run a filtered search (see SIMILAR-012) with the
ranges its parameters give, refusing nothing else; a value that is not a number MUST be read as not sent (see
APICONV-010), and a `chartId` that is not an id MUST be answered as an address nothing answers (see PAGE-011). It MUST
answer every mix, a mix with no similarity graph included, and MUST answer the fields below, unrounded and on one page.

| Parameter | Range |
|---|---|
| `minLevel`, `maxLevel` | Level |
| `minScoringLevel`, `maxScoringLevel` | Scoring level |
| `minBpm`, `maxBpm` | BPM |
| `minNps`, `maxNps` | NPS |

| Field | Holds |
|---|---|
| `chartsCompared` | the number of charts compared |
| `matchFloor` | 0.55 (see SIMILAR-004) |
| `data` | every chart that scored, best first: `chartId`, `score`, `skillScore`, `intensityScore` and `sharedBadges`, each a `badge` by PIU Center's own name and its shared `coverage` |

#### Scenario: a chart the mix does not hold
- **GIVEN** a tool holding a valid tool key, and a chart id Phoenix 2 does not hold
- **WHEN** it calls `GET api/v2/charts/{chartId}/similar?mix=Phoenix2`
- **THEN** the answer is 200 with `chartsCompared` 0, `matchFloor` 0.55 and an empty `data`

#### Scenario: no level given
- **GIVEN** a Phoenix D21 with 30 other Doubles charts from D20 to D22
- **WHEN** a tool calls the endpoint for it with `mix=Phoenix` and no range
- **THEN** `chartsCompared` is 30

### Requirement: SIMILAR-017 A rebuild shows from the next read
The surfaces that read the similarity graph MUST show a rebuild from the next time they read it, and a chart added to
a mix's catalog, or newly analysed by PIU Center, MUST have no similar charts, and be no chart's similar chart, until
the first rebuild for that mix whose read of the mix's charts holds it (see CATALOG-012).

#### Scenario: a new chart
- **GIVEN** a patch adds a D22 to Phoenix 2 and PIU Center has analysed it, after that day's run
- **WHEN** a reader opens its page before the next run
- **THEN** Charts like this says "Not enough data yet to name similar charts — the graph rebuilds nightly."
