---
prefix: PIUC
claims:
  routes: [/Admin/PiuCenter]
  api: ["GET api/v2/charts/{chartId}/skills", GET api/v2/charts/skills]
  jobs: [crawl-piucenter]
  events: [PiuCenterDataIngestedEvent]
---
# PIU Center analysis - the weekly crawl, the snapshot upload and the chart skills API

## Purpose

PIU Center is a community site that analyses Pump It Up step charts: which badges each section of a chart carries, its
notes per second, where it peaks, and every arrow with the foot PIU Center assigns it. PIU Scores reads that published
data and banks it per chart - the **banked PIU Center analysis** - in two ways that run the same steps: the Monday
crawl, `crawl-piucenter`, which reads PIU Center's current data release, and a snapshot, uploaded by the maintainer on
`/Admin/PiuCenter` or a release that loads by itself (see STEPREL-004), which is a zipped copy of one release. Both bind
each PIU Center chart key to a chart in the catalog, bank the analysis of the bound charts, rebuild every mix's folder
baselines from it and announce that they did. A key that matches no chart is parked, tried again on every run, and can
be bound by the maintainer on the same page. Toolmakers read the banked analysis at `api/v2/charts/{chartId}/skills` and
`api/v2/charts/skills`. This spec owns what the banked analysis is; the features that read it - the skill chips, Chart
Details, Speed, similar charts, the step chart, the hold-tick estimate - state what each does with it. PIU Center's own
site, its analysis and how it publishes its data are not described here.

## Requirements

### Requirement: PIUC-001 Two ways in, one set of steps
The crawl and the snapshot upload MUST each run the steps below in this order, and MUST differ only as the table
says: (1) bind the keys of the release's chart table to catalog charts (see PIUC-006 to PIUC-008); (2) bank the
analysis of the bound charts (see PIUC-009 to PIUC-013); (3) rebuild every mix's folder baselines (see PIUC-015);
(4) announce the ingestion (see PIUC-016).

| | The crawl | The snapshot upload |
|---|---|---|
| Started by | `crawl-piucenter`, or Run PIU Center Crawl (see PIUC-002) | Upload PIU Center Snapshot (see PIUC-017), or a release that loads by itself (see STEPREL-004) |
| Reads | PIU Center's current data release (see PIUC-003) | the uploaded zip or the release's, never PIU Center itself |
| Charts whose analysis it banks | the bound charts whose banked release is not the current one (see PIUC-004) | every bound chart whose page the zip carries, whatever release it already holds |
| Step charts | not banked | banked, between steps 2 and 3 (see PIUC-018) |

#### Scenario: a snapshot of the release already banked
- **GIVEN** Slam S7 is bound and already holds the analysis of the release the zip carries
- **WHEN** the maintainer uploads that snapshot
- **THEN** Slam S7's analysis is banked again from the zip
- **AND** the folder baselines are rebuilt

### Requirement: PIUC-002 The crawl runs on Monday mornings, or by hand
Where recurring jobs are not parked (`PreventRecurringJobs`), `crawl-piucenter` MUST run at 06:00 UTC every Monday.
The maintainer MUST be able to run it at any time, parked or not, from the job dashboard (see JOBS-007) or with Run
PIU Center Crawl on `/Admin/PiuCenter`; the button MUST run exactly the work of a scheduled run, MUST be offered every
time the page opens, MUST say "Queued" when pressed and MUST then stay disabled until the page is opened again. The
page is for the maintainer (see NAV-017).

#### Scenario: a Monday crawl
- **GIVEN** recurring jobs are not parked
- **WHEN** the clock reaches 06:00 UTC on Monday 2026-11-23
- **THEN** the crawl starts

#### Scenario: a second press
- **GIVEN** the maintainer pressed Run PIU Center Crawl and saw "Queued"
- **WHEN** they try to press it again without reopening the page
- **THEN** the button is disabled and no second crawl starts

### Requirement: PIUC-003 What the crawl reads from PIU Center
The crawl MUST read PIU Center's data from the address the `PiuCenter:BaseUrl` setting names, PIU Center's own site
when it is not set. It MUST first learn the current data release's number from PIU Center's published site, then read
the files in the table. A chart table, practice lists or tier lists file that comes back as anything but JSON MUST
make the crawl learn the release number again and read the file once more. When that second read is not JSON either,
when the release number cannot be found, or when PIU Center does not answer or answers with an error, the crawl MUST
stop there (see PIUC-014).

| File | Read |
|---|---|
| the chart table | on every run (see PIUC-005) |
| the practice lists and the tier lists | only on a run that has chart pages to read (see PIUC-013) |
| a chart's page | only for the charts PIUC-004 picks |

#### Scenario: a release published mid-week
- **GIVEN** PIU Center published a new data release on Wednesday
- **WHEN** the next crawl runs
- **THEN** it reads the new release's chart table

### Requirement: PIUC-004 The crawl reads only what the bank lacks
The crawl MUST read the page of each chart that is bound (see PIUC-009) and whose banked analysis came from a release
other than the current one, or that has none, and MUST read no other chart's page. It MUST start no chart page read
sooner after the previous one started than the pause the `PiuCenter:RequestDelayMs` setting names in milliseconds, one
second when it is not set. A chart page that comes back as anything but JSON, or as a JSON array with no metadata, MUST
be skipped, and that chart MUST keep the analysis it already had; a page PIU Center does not answer, answers with an
error, or sends as JSON that cannot be read as an array MUST stop the run (see PIUC-014).

#### Scenario: a week with no new release
- **GIVEN** every bound chart holds the analysis of PIU Center's current release
- **WHEN** the crawl runs
- **THEN** no chart page is read
- **AND** the folder baselines are still rebuilt (see PIUC-015)

#### Scenario: a page that is not there
- **GIVEN** Repentance D20 is bound and listed in the new release's chart table
- **AND** its page comes back as PIU Center's site instead of JSON
- **WHEN** the crawl reads it
- **THEN** Repentance D20 is skipped and keeps its earlier analysis

### Requirement: PIUC-005 The chart table, read row by row
Each row of the release's chart table MUST be read as the table says. A row whose `name` is empty, or whose `sord` is
neither `singles` nor `doubles`, MUST be skipped; a row with no `name`, `sord` or `level`, or whose `level` is not a
whole number, MUST stop the run (see PIUC-014).

| Field | Read as |
|---|---|
| `name` | the chart's key (see PIUC-006) |
| `sord` | `singles` a Single chart, `doubles` a Double chart, in that letter case |
| `level` | the level the key is matched at (see PIUC-007) |
| `NPS` | the chart's notes per second where its page carries none (see PIUC-010); 0 when absent or not a number |
| `Sustain time` | `sustain_time`, in seconds; 0 when absent or not a number |
| `Total time under tension` | `time_under_tension`, in seconds; 0 when absent or not a number |
| `pack`, `skills`, `BPM info` | read and dropped |

#### Scenario: a co-op row
- **GIVEN** the chart table lists a row whose `sord` is neither `singles` nor `doubles`
- **WHEN** the crawl reads the table
- **THEN** that row is skipped and its key is never bound

### Requirement: PIUC-006 How a key is read
A key MUST be read as `<song>_-_<artist>_<S|D><level>_<suffix>`, its parts taken as the table says, the `S` or `D` and
the suffix in capitals; a key that does not fit that form MUST match no chart. Song and artist MUST be compared
folded: accents removed, letter case ignored, and everything but letters and digits dropped.

| Part of the key | Read as |
|---|---|
| the suffix | `ARCADE`, `REMIX`, `SHORTCUT` or `FULLSONG`; a `HALFDOUBLE_` in front of it is dropped |
| `_INFOBAR` and the tokens after it, between the level and the suffix | ignored |
| `S` or `D` and the level | required by the form; the chart type and level matched are the chart table row's (see PIUC-005) |
| the song and the artist | split at the last `_-_`; with none, the whole is the song and the artist is empty |
| a trailing `_v` and digits on the song (`_v1`, `_v2`) | dropped |

#### Scenario: a key with an infobar marker
- **GIVEN** the chart table lists `Gargoyle_-_FULL_SONG_-_v1_-_Sanxion7_S21_INFOBAR_TITLE_FULLSONG`
- **WHEN** the crawl reads the key
- **THEN** it is matched as the song "Gargoyle - FULL SONG -" by the artist "Sanxion7", with the suffix `FULLSONG`

### Requirement: PIUC-007 A key binds to the one Phoenix 2 chart it names
A key nobody has bound MUST be matched against the Phoenix 2 catalog's Single and Double charts by song, artist, chart
type, level and cut together, the chart type and level taken from the key's chart table row and the cut from its
suffix (a song that is not a Remix, Short Cut or Full Song is `ARCADE`). It MUST bind as the table says, each new key in
the chart table's order, and a key MUST be one spelling whatever its letter case. A run MUST NOT bind the keys in the
second table, nor let them keep any other key from binding their chart.

| Case | The key |
|---|---|
| exactly one chart matches | is bound to it |
| no chart matches with the full artist, and one chart matches once the catalog's artist loses its trailing parenthesis (a catalog `IVE (아이브)` read as `IVE`) | is bound to that chart |
| two or more charts match | is parked: kept with no chart |
| its chart is already bound to another key | is parked |
| nothing matches | is parked |
| a key already known in another letter case (`_s19_` beside `_S19_`) | is the known key: no new key is kept |

| Never bound by a run |
|---|
| `Gargoyle_-_FULL_SONG_-_v2_-_Sanxion7_S21_FULLSONG` |
| `Baroque_Virus_-_FULL_SONG_-_v2_-_Zircon_D23_INFOBAR_2_FULLSONG` |

#### Scenario: a song with an accent
- **GIVEN** the Phoenix 2 catalog holds Allegro Più Mosso S17 by DM Ashura
- **WHEN** the crawl reads `Allegro_Piu_Mosso_-_DM_Ashura_S17_ARCADE`, listed at level 17
- **THEN** the key is bound to Allegro Più Mosso S17

#### Scenario: an exact artist wins over the shortened one
- **GIVEN** the Phoenix 2 catalog holds Cover Me S15 by AKB48 and Cover Me S15 by AKB48 (Cover)
- **WHEN** the crawl reads `Cover_Me_-_AKB48_S15_ARCADE`
- **THEN** the key is bound to the chart by AKB48

### Requirement: PIUC-008 A parked key is tried again every run, a bound one never moves
Every crawl and every snapshot upload MUST try each parked key the release's chart table still lists again, against
the Phoenix 2 catalog as it stands then, by PIUC-007. A key that is bound, whether by the matcher or by the maintainer
(see PIUC-020), MUST NOT be rebound or unbound by a run. A key parked once MUST keep the date it was parked as its Last
Checked date until it binds.

#### Scenario: a chart added after its key
- **GIVEN** the key `Example_Song_-_Example_Artist_D22_ARCADE` was parked because no Phoenix 2 chart matched it
- **AND** the maintainer has since added Example Song D22 to Phoenix 2
- **WHEN** the next crawl runs
- **THEN** the key is bound to Example Song D22
- **AND** its analysis is banked in that run (see PIUC-004)

### Requirement: PIUC-009 Which keys bank analysis
A run MUST bank analysis only through a key that is bound to a chart, is listed in the release's chart table and is
not in PIUC-007's never-bound list; of two spellings of one key that differ only in letter case, only one MUST bank.

#### Scenario: a bound key that left the table
- **GIVEN** a key is bound to Slam S7, and the new release's chart table no longer lists it
- **WHEN** the crawl runs
- **THEN** nothing is banked for Slam S7, and it keeps its earlier analysis

### Requirement: PIUC-010 A chart's page: its counts, its badges and its span
From a chart's page PIU Scores MUST bank the rows below. The page is an array whose object holds the metadata and
whose first two arrays hold the taps, each `[pad, time, limb]`, and the holds, each `[pad, start, end, limb]`; a page
with no metadata object MUST be read as no page, and the three counts (`tap_rows`, `hold_rows`, `hold_ticks`) MUST be
banked only when the chart has a tap row or a hold row. A `crux_badge:`, `rare:` or `practice_rank:` name longer than
64 characters MUST be cut to 64, and a name that occurs twice MUST keep its first value.

| From the page | Banked as |
|---|---|
| the release number | `data_version` |
| `nps_summary` | `nps`; the chart table's `NPS` when the page has none |
| the taps: one per distinct start time | `tap_rows` |
| the holds: one per distinct start time | `hold_rows` |
| `Hold ticks`: the third number of each entry, its whole part, summed | `hold_ticks` |
| `chart_skill_summary`, in order | `top3:<badge>` = its position, 1 first |
| `Segment metadata`: each segment's `Skill badges` | `badge_fraction:<badge>` = how many times the segments list it, over the number of segments, to four decimals, when there is a segment |
| the last segment's `Skill badges` | `last_segment_badge:<badge>` = 1 |
| whether the last segment's `level` is at least every other segment's | `last_segment_is_peak`, 1 or 0; 0 when there is no segment |
| each segment's `rare skills` | `rare:<name>` = how many times the segments list it |
| `Segments`: the last one's end less the first one's start | `chart_span`, in seconds to four decimals, when above zero |
| `pack` | `pack_is_phoenix`: 1 when it is `PHOENIX` in any letter case, else 0; nothing when absent |
| `notetype_bpm_summary`, `sord_chartlevel` | read and dropped |

#### Scenario: a chart's badge shares
- **GIVEN** Repentance D20's page has eight segments, four of them carrying `twist_90`
- **WHEN** its analysis is banked
- **THEN** it banks `badge_fraction:twist_90` = 0.5

### Requirement: PIUC-011 A chart's page: the crux
The crux MUST be the first segment whose `level` is the chart's highest, a later segment of the same level leaving it
where it is, and it MUST be banked as the table says. Nothing of the crux MUST be banked when the page has no
segments, or when the crux has no matching entry in `Segments`.

| Banked | Value |
|---|---|
| `crux_level` | the crux's `level` |
| `crux_peakiness` | `crux_level` less the page's `METER`, to four decimals; nothing when `METER` is not a number |
| `crux_position` | how far into the chart the crux starts: its start less the first segment's start, over the chart's span, to four decimals; 0 when the span is not above 0 |
| `crux_duration` | the crux's end less its start, in seconds, to four decimals |
| `crux_enps` | the crux's `eNPS`, when it has one |
| `crux_badge:<badge>` | each of the crux's `Skill badges`, by position, 1 first |

#### Scenario: a peak that comes back at the end
- **GIVEN** a chart's segments have levels 18.2, 20.1, 19.0 and 20.1
- **WHEN** its analysis is banked
- **THEN** the crux is the second segment, and `crux_level` is 20.1
- **AND** `last_segment_is_peak` is 1

### Requirement: PIUC-012 A chart's page: where the body goes
From every tap and every hold that names a foot, a hold counted once at its start, PIU Scores MUST replay the chart row
by row (the arrows sharing one time), each foot staying where it last stood, and bank the shares below, each to four
decimals. A chart MUST be read as doubles when any arrow is on a pad numbered above 4, and the middle-pad shares MUST
be banked for doubles alone. Nothing in the table MUST be banked when the chart has no row on which both feet stand
on different spots.

| Banked | Share of |
|---|---|
| `stance_diagonal` | the stances whose line from left foot to right foot is turned 44 degrees or more |
| `stance_side_on` | the stances turned 89 degrees or more |
| `stance_crossed` | the stances turned past 91 degrees |
| `bracket_row_share` | the rows on which one foot covers two or more pads |
| `repeated_panel_share` | the rows that are one pad, the same one as the row before |
| `pad_share_mid4`, doubles only | the arrows on the middle four pads of the ten |
| `pad_share_mid6`, doubles only | the arrows on the middle six pads |

#### Scenario: a singles chart
- **GIVEN** a chart whose arrows never use a pad above 4
- **WHEN** its analysis is banked
- **THEN** it banks the stance and bracket shares, and no middle-pad share

### Requirement: PIUC-013 Practice ranks and difficulty predictions
A chart MUST also bank the rows below from the release's shared files, when they name its key; a tier lists file
absent from a snapshot MUST be read as naming nothing, while a snapshot without its practice lists imports nothing
(see PIUC-017).

| File | Read as | Banked as |
|---|---|---|
| the practice lists: per badge, per folder, a ranked list of keys | the key's position in the list, 1 first | `practice_rank:<badge>` |
| the tier lists: per folder, per group, a list of keys beside a list of predictions | the prediction at the key's position, the two lists paired only as far as the shorter runs; a key listed in several groups takes the last one read | `difficulty_prediction` |

#### Scenario: the third practice pick
- **GIVEN** the practice list for `drill` names a chart's key third
- **WHEN** its analysis is banked
- **THEN** it banks `practice_rank:drill` = 3

### Requirement: PIUC-014 A run replaces each chart's analysis whole, together at its end
A run MUST bank everything it read together, after the last page is read: each chart it banks MUST lose every row it
held before and hold only the rows of this run, and every other chart MUST keep its rows. Readers MUST read the new
analysis from their first read after the banking ends. A run that stops before it banks MUST bank nothing, MUST keep the
bindings it made before it stopped, and MUST NOT rebuild the folder baselines or announce anything; `/Admin/PiuCenter`
MUST NOT show that it stopped. An upload or a release MUST bind nothing before all of it has been read (see PIUC-017).

#### Scenario: a crawl that fails partway
- **GIVEN** a crawl bound two new keys and then failed while reading chart pages
- **WHEN** a tool reads the skills of the charts it had read
- **THEN** they hold the analysis they had before the crawl
- **AND** the two keys stay bound

### Requirement: PIUC-015 Every run rebuilds the folder baselines
After it banks, a run MUST rebuild, from the whole banked analysis, the folder baselines of every mix that lists a
chart with banked analysis, replacing that mix's baselines whole, and readers MUST read them from their next read. A
folder MUST be a mix, a chart type and a level, a chart counting in the folder of each mix that lists it at the type
it has on Phoenix 2 and the level it has on that mix, and a chart Phoenix 2 does not hold MUST count in no folder. A
folder's baselines MUST be measured across its own level and the levels one below and one above, same mix and type. A
Phoenix 2 chart with no note count MUST be measured with its Phoenix note count. When nothing is banked at all, the
baselines MUST be left as they are. What the baselines decide is stated by the Chart skills spec (see SKILLS-004).

#### Scenario: a chart levelled differently on two mixes
- **GIVEN** a chart is a D20 on Phoenix and a D21 on Phoenix 2
- **WHEN** a run rebuilds the folder baselines
- **THEN** it counts in Phoenix's D20 folder and in Phoenix 2's D21 folder

### Requirement: PIUC-016 The end of a run is announced
A run that rebuilt the folder baselines MUST then publish `PiuCenterDataIngestedEvent` naming every mix whose baselines
it rebuilt, and a rebuild of the Speed tier list MUST then start for each of those mixes (see SPEED-001).

#### Scenario: the Monday crawl announces
- **GIVEN** the banked analysis covers charts on Phoenix and Phoenix 2
- **WHEN** a crawl finishes
- **THEN** `PiuCenterDataIngestedEvent` names Phoenix and Phoenix 2
- **AND** a Speed tier list rebuild starts for each of them

### Requirement: PIUC-017 The snapshot upload
On `/Admin/PiuCenter`, Upload PIU Center Snapshot MUST take one file, the picker offering `.zip` files, read "Uploading"
while the file is sent, then say "Queued" and import it apart from the page; an upload that fails to send MUST say
"There was an error uploading the snapshot" and import nothing. The zip MUST be read as the table says. A file that
cannot be read as a zip MUST import nothing - no key bound, nothing banked, no baseline rebuilt - and neither MUST a zip
without one of the files it requires, with a release number that isn't whole, with a file that is JSON and can't be
read, with `version.txt` or a file of the table's under `page-content/` over 64 MB, with over 4 GB in all, with step
charts that take over 256 MB together as they are banked, or with a name that leads out of it. The page MUST NOT show
that it did not; the admin home does (see ADMIN-011). An upload MUST NOT be compared with the release before it (see
STEPREL-005).

| Entry in the zip | Read as |
|---|---|
| `version.txt` | the release number, a whole one, the spaces around it ignored; required |
| `page-content/chart-table.json` | the chart table (see PIUC-005); required |
| `page-content/stepchart-skills.json` | the practice lists (see PIUC-013); required |
| `page-content/tierlists.json` | the tier lists (see PIUC-013) |
| `<key>.json` | that key's chart page, unless it holds more than STEPS-003 allows |
| everything under `stepfiles/` | the step files the step charts are read with (see STEPS-004) |

#### Scenario: a zip with no version
- **GIVEN** a zip that carries the chart table and chart pages but no `version.txt`
- **WHEN** the maintainer uploads it
- **THEN** the page says "Queued"
- **AND** nothing is bound, banked or rebuilt

### Requirement: PIUC-018 Only a snapshot banks step charts
A snapshot upload, and a release that loads as one (see STEPREL-004), MUST also bank step charts for the charts it banks, as STEPS-003 says, after it banks their
analysis, and a crawl MUST NOT bank or change any chart's step chart.

#### Scenario: a crawl leaves step charts alone
- **GIVEN** Slam S7 has a step chart from an earlier snapshot
- **WHEN** a crawl banks a new release of Slam S7's analysis
- **THEN** Slam S7 keeps the step chart it had

### Requirement: PIUC-019 Unmatched PIU Center Keys
`/Admin/PiuCenter` MUST list, under "Unmatched PIU Center Keys", every key kept with no chart, in key order, each with
its Key and its Last Checked date written year-month-day; with none it MUST say "No unmatched keys".

#### Scenario: a parked key
- **GIVEN** `Example_Song_-_Example_Artist_D22_ARCADE` was parked on 2026-11-23
- **WHEN** the maintainer opens `/Admin/PiuCenter`
- **THEN** the list shows the key with Last Checked 2026-11-23

### Requirement: PIUC-020 The maintainer binds a key by hand
With at least one unmatched key, the page MUST let the maintainer pick a key from the list and a chart from a picker
of Phoenix's charts (see SEARCH-006), then bind them with "Bind Selected Chart", which MUST stay disabled until both
are picked and MUST name the picked chart's song and difficulty beside it. Binding MUST bind the key to that chart as
the maintainer's own binding, which no run changes (see PIUC-008), MUST say "Updated {song} {key}" and MUST refresh
the list. The binding MUST NOT bank anything itself: the chart's analysis is banked by the next run that picks it (see
PIUC-001 and PIUC-004).

#### Scenario: binding a parked key
- **GIVEN** `Example_Song_-_Example_Artist_D22_ARCADE` is unmatched
- **WHEN** the maintainer picks it, picks Example Song D22 and chooses Bind Selected Chart
- **THEN** the page says "Updated Example Song Example_Song_-_Example_Artist_D22_ARCADE"
- **AND** the key leaves the list
- **AND** the next crawl banks Example Song D22's analysis

### Requirement: PIUC-021 One chart's analysis on the API
`GET api/v2/charts/{chartId}/skills` MUST answer with the chart's banked analysis in the shape below, the same for every
mix (it takes no `mix`, see APICONV-003), as a catalog read that can be answered "nothing changed" (see APICONV-011). A
chart with no banked analysis, and an id no chart has, MUST both be answered 404 `not-found` with the detail "That
chart has no step analysis. Most of the catalog does not — PIU Center analyses a subset, and a chart being absent here
says nothing about whether it exists." A field the chart did not bank MUST be `null`, never 0, and `inLastSegment` MUST
be false when it is not banked.

| Field | From the banked analysis |
|---|---|
| `chartId` | the chart |
| `dataVersion` | `data_version`, a whole number |
| `nps`, `difficultyPrediction` | `nps`, `difficulty_prediction` |
| `sustainTimeSeconds`, `timeUnderTensionSeconds` | `sustain_time`, `time_under_tension` |
| `lastSegmentIsPeak` | `last_segment_is_peak`, true or false |
| `skills` | one row per badge any of `badge_fraction`, `top3`, `practice_rank` or `last_segment_badge` names, ordered by name: `name` (PIU Center's own), `fraction`, `top3Rank`, `practiceRank`, and `inLastSegment`, true when the badge is in the last segment |
| `rarePatterns` | one row per `rare` name, ordered by name: `name` and `count` |

#### Scenario: a chart PIU Center never analysed
- **GIVEN** Example Song D22 exists and has no banked analysis
- **WHEN** a tool calls `GET api/v2/charts/{chartId}/skills` with its id
- **THEN** the answer is 404 `not-found` with that detail

### Requirement: PIUC-022 Every chart's analysis on the API
`GET api/v2/charts/skills` MUST take `mix` and the same filters as `GET api/v2/charts`, checked and refused the same way
(see CATALOG-017), and MUST answer, page by page (see APICONV-006), with the analysis of the charts they pick that hold
one, in PIUC-021's shape, ordered by chart id; a picked chart with no banked analysis MUST be left out, and `total` MUST
count only the charts that hold one. The filters choose the charts and MUST NOT change any chart's analysis.

#### Scenario: a mix's Doubles in one sweep
- **GIVEN** Phoenix 2 holds 1,200 Double charts, 1,000 of them with banked analysis
- **WHEN** a tool calls `GET api/v2/charts/skills?mix=Phoenix2&type=Double`
- **THEN** the answer holds the first 100 of the 1,000, ordered by chart id, and `total` is 1000
