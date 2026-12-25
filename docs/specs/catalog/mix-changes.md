---
prefix: MIXDIFF
claims:
  routes: [/MixChanges, "/MixChanges/{FromSlug}/{ToSlug}"]
  api: [GET ChartCompare]
---
# Mix Changes - what moved, arrived and left between two mixes

## Purpose

PIU Scores keeps the catalog of every Pump It Up mix, from The 1st Dance Floor through Fiesta, Prime and XX to
Phoenix 2 and Rise, and a chart keeps one identity across every mix that carries it (see CATALOG-005). Mix Changes, at
`/MixChanges`, compares the catalogs of any two of those mixes: which charts were re-rated, which songs and charts
arrived and left, and, where both mixes record note counts, which charts changed their note count. A song lookup above
the lists answers what happened to one song or one chart, "nothing moved" included. Anyone can use it without signing
in; the Tools menu links it for every mix (see NAV-002). The page's head for search engines is described elsewhere
(see SEO-007).

## Requirements

### Requirement: MIXDIFF-001 Anyone can compare any two mixes
Mix Changes MUST be open to every visitor, signed in or not, at `/MixChanges` and at `/MixChanges/{from}/{to}`. Its
heading MUST read "Mix Changes" with the line "Every chart that moved, arrived, or left between {from} and {to}.", the
mixes by their display names, and its `From` and `To` lists MUST each offer every mix, newest first on the timeline
(see CATALOG-001), beside a `Swap direction` button.

#### Scenario: an old pair
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `/MixChanges/fiesta/prime`
- **THEN** the page reads "Every chart that moved, arrived, or left between Fiesta and Prime."
- **AND** `From` shows Fiesta and `To` shows Prime

### Requirement: MIXDIFF-002 Which two mixes the page compares
The page MUST compare the pair its address names when both segments name a mix, written as a chart address writes a
mix (see CPAGE-002) and read without regard to letter case. Otherwise - the bare `/MixChanges`, or an address with a
segment that names no mix - it MUST compare the mix in view (see CURMIX-005) against the mix just before it on the
timeline, and the oldest mix against the one just after it. The page MUST show that pair at the address it was opened
at, without redirecting and without answering as not found.

| The mix in view | The pair on the bare `/MixChanges` |
|---|---|
| Phoenix 2 | Rise to Phoenix 2 |
| Rise | Rise Arcade to Rise |
| Rise Arcade | Phoenix to Rise Arcade |
| Phoenix | XX to Phoenix |
| XX | Prime 2 to XX |
| The 1st Dance Floor | The 1st Dance Floor to 2nd Ultimate Remix |

#### Scenario: the bare route on Phoenix 2
- **GIVEN** a visitor's mix in view is Phoenix 2
- **WHEN** they open `/MixChanges`
- **THEN** the page compares Rise to Phoenix 2

#### Scenario: an address that names no mix
- **GIVEN** a visitor's mix in view is Phoenix
- **WHEN** they open `/MixChanges/phoenix/no-such-mix`
- **THEN** the page compares XX to Phoenix

#### Scenario: letter case in the address
- **GIVEN** a visitor's mix in view is Phoenix 2
- **WHEN** they open `/MixChanges/XX/Phoenix`
- **THEN** the page compares XX to Phoenix

### Requirement: MIXDIFF-003 Changing the pair opens its address
Picking a mix in `From` or `To`, or pressing `Swap direction`, MUST open `/MixChanges/{from}/{to}` for the new pair,
each mix written as a chart address writes it (see CPAGE-002), such as `phoenix-2` and `rise-arcade`.

#### Scenario: swapping
- **GIVEN** a visitor is on `/MixChanges/phoenix/phoenix-2`
- **WHEN** they press `Swap direction`
- **THEN** `/MixChanges/phoenix-2/phoenix` opens

### Requirement: MIXDIFF-004 What shows below the song lookup
Below the song lookup the page MUST show the first case of the table that applies.

| Case | What shows |
|---|---|
| the tabs and the song lookup are not ready yet, or the reader has scrolled into the plain lists and is not back at their top | the plain lists of MIXDIFF-016 |
| `From` and `To` are the same mix | "Pick two different mixes.", and the song lookup offers no songs |
| no chart was re-rated and no song or chart arrived or left (see MIXDIFF-005), whatever happened to note counts | "Nothing changed between these two mixes.", and no tabs |
| anything else | the tabs (see MIXDIFF-006) |

#### Scenario: a mix against itself
- **GIVEN** a visitor opens `/MixChanges/phoenix-2/phoenix-2`
- **WHEN** the page has loaded
- **THEN** it reads "Pick two different mixes."
- **AND** no tabs are shown

#### Scenario: the tabs are ready, and the reader is halfway down
- **GIVEN** a visitor has scrolled into the plain lists of `/MixChanges/phoenix/phoenix-2`
- **WHEN** the tabs and the song lookup are ready
- **THEN** the page still shows the plain lists, and no tabs

### Requirement: MIXDIFF-005 How each chart is counted
The page MUST match charts across the two mixes by their one chart identity, and songs by name without regard to letter
case, a song being in a mix exactly when at least one of its charts is (see CATALOG-004). Each chart's level MUST be its
level on that mix, never a season's rating of it (see SEASON-010). Every chart in either mix but a ghost chart (see
GHOST-002) MUST be counted as the
table says, a chart in both mixes under each of the first two rows that applies to it: a chart whose level and note
count both changed is in both.

| The chart | Counted as |
|---|---|
| in both mixes, at a different level | re-rated, by the difference in levels: harder when it rose, easier when it fell |
| in both mixes, both copies with a note count, the counts different | a note count change, by the difference in notes |
| in both mixes, either copy without a note count | not compared for note count; counted among the charts with no note count recorded |
| only in `To`, its song not in `From` | part of a song that arrived, listed under that song |
| only in `To`, its song in `From` | a chart added to a song that was already here |
| only in `From`, its song not in `To` | part of a song that left, listed under that song |
| only in `From`, its song in `To` | a chart removed from a song that stayed |

#### Scenario: a chart that rose
- **GIVEN** Iolite Sky D20 on Phoenix is the same chart as Iolite Sky D21 on Phoenix 2
- **WHEN** a visitor compares Phoenix to Phoenix 2
- **THEN** Iolite Sky's chart is re-rated harder by 1

#### Scenario: a song that left whole
- **GIVEN** a song has three charts on Phoenix and none on Phoenix 2
- **WHEN** a visitor compares Phoenix to Phoenix 2
- **THEN** the song is listed once as a song that left, with its three charts
- **AND** none of the three is listed as a chart removed from a song that stayed

### Requirement: MIXDIFF-006 The tabs and their counts
The page MUST open on `Re-rated`, and each tab MUST carry the count the table gives. The `Note Counts` tab MUST be
shown only when at least one chart in both mixes has a note count on both copies, and then even when its count is 0.

| Tab | Its count |
|---|---|
| `Re-rated` | the charts re-rated |
| `Arrived` | the songs that arrived plus the charts added to songs that were already here |
| `Left` | the songs that left plus the charts removed from songs that stayed |
| `Note Counts` | the charts whose note count changed |

#### Scenario: a pair with no note counts
- **GIVEN** neither XX nor Prime 2 records note counts, and some chart was re-rated between them
- **WHEN** a visitor compares Prime 2 to XX
- **THEN** the tabs are `Re-rated`, `Arrived` and `Left`, with no `Note Counts` tab

### Requirement: MIXDIFF-007 Re-rated shows one folder at a time
The `Re-rated` tab MUST show the re-rated charts of one Singles or Doubles folder at a time, picked with the folder
picker, which offers `To`'s folders (see CATALOG-008, CATALOG-009) but no Co-Op ones and disables every folder no
re-rated chart matches under the filters in force. The filters MUST be `All`, `▲ Harder` and `▼ Easier`, and `Group by`
`Old folder` (a chart sits in the folder of its `From` level) or `New folder` (its `To` level); `All` and `Old folder`
are in force when the tab opens. The folder's header MUST read "{folder} folder" with "{n} left" under `Old folder` and
"{n} arrived" under `New folder`, and each row MUST show the song's jacket and name, the chart's `From` and `To`
difficulties, and ▲ or ▼ with the number of levels it moved, in song-name order without regard to letter case.

#### Scenario: grouping by the new folder
- **GIVEN** Iolite Sky D20 on Phoenix is D21 on Phoenix 2, and nothing else was re-rated
- **WHEN** a visitor on `/MixChanges/phoenix/phoenix-2` picks `New folder`
- **THEN** the header reads "D21 folder" and "1 arrived"
- **AND** the row shows Iolite Sky with ▲1

#### Scenario: only the easier charts
- **GIVEN** in the D20 folder one chart rose by 1 and one fell by 1
- **WHEN** a visitor picks `▼ Easier`
- **THEN** only the chart that fell is listed, with ▼1

### Requirement: MIXDIFF-008 Which folder Re-rated opens on
The `Re-rated` tab MUST open on the folder holding the most re-rated charts, a tie going to Singles before Doubles and
then to the lower level, and on D20 when no chart was re-rated. When a filter or grouping change leaves the folder in
view with no chart, the tab MUST move to the folder holding the most under the new choice, by the same rule. A folder
with no chart to list MUST read "Nothing matches these filters. Clear one to see the rest."

#### Scenario: the busiest folder
- **GIVEN** two charts were re-rated out of D21 and one out of D20
- **WHEN** a visitor opens the pair
- **THEN** the `Re-rated` tab shows the D21 folder with its two charts

### Requirement: MIXDIFF-009 Arrived and Left list songs as cards, then the charts that came or went alone
The `Arrived` and `Left` tabs MUST each open with the notice the table gives, then one card per song - its jacket,
name, artist and the difficulty of each of its charts, by type and then level - in song-name order without regard to
letter case, a song that left shown dimmed. The charts added to or removed from songs that stayed MUST follow under the
heading the table gives, ordered by song name and then by type and level. Choosing any chart on either tab MUST open
the chart details dialog on its `Chart Stats` tab (see DETAILS-010), for the chart on `To` in `Arrived` and on `From`
in `Left`. In each notice {c} MUST count only the charts of the songs that arrived or left.

| Tab | Notice | Heading over the charts added or removed, when there are any |
|---|---|---|
| `Arrived` | "{n} songs arrived, bringing {c} new charts." | "{k} charts added to songs that were already here" |
| `Left` | "{n} songs left the catalog, taking {c} charts with them. Your scores on them stay on your profile." | "{k} charts removed from songs that stayed" |

#### Scenario: a song that left
- **GIVEN** Nxde has one chart on Phoenix and none on Phoenix 2
- **WHEN** a visitor on `/MixChanges/phoenix/phoenix-2` opens `Left`
- **THEN** Nxde's card is shown dimmed
- **AND** the notice reads "1 songs left the catalog, taking 1 charts with them. Your scores on them stay on your profile."

### Requirement: MIXDIFF-010 Note Counts lists every chart whose steps changed
The `Note Counts` tab MUST list every chart whose note count changed, not split by folder, the largest change first and
then by song name, each row showing the song's jacket and name, the chart's difficulty on `To`, its note count on
`From` and on `To` grouped in thousands, and ▲ or ▼ with the number of notes it gained or lost. Above the list it MUST
say "{n} charts have a different note count in {to} — the steps changed, not just the rating.", or "No chart's note
count changed between {from} and {to}." when none did, followed by "{u} charts have no note count recorded, so they
aren't compared." whenever any chart in both mixes lacks a note count on either copy.

#### Scenario: a re-stepped chart
- **GIVEN** Iolite Sky D20 has 1,000 notes on Phoenix and 1,012 on Phoenix 2
- **WHEN** a visitor on `/MixChanges/phoenix/phoenix-2` opens `Note Counts`
- **THEN** the row shows Iolite Sky, 1,000 → 1,012 and ▲12

#### Scenario: nothing re-stepped, some unknown
- **GIVEN** no note count changed between the pair, and 9 charts in both mixes lack a note count on one copy
- **WHEN** a visitor opens `Note Counts`
- **THEN** the notice says no chart's note count changed and "9 charts have no note count recorded, so they aren't compared."
- **AND** no rows are listed

### Requirement: MIXDIFF-011 The song lookup offers only songs something happened to
The song lookup ("Find a song — e.g. Iolite Sky") MUST offer only the songs with a chart that was re-rated, changed
its note count, arrived or left, one entry per song name. It MUST match a song whose name contains the typed text,
without regard to letter case, an exact name first and the rest by name, at most 15 at a time, and with nothing typed
it MUST offer the songs by name. Until an answer is shown, the page MUST say "Only songs with a changed chart are
listed." under the lookup.

#### Scenario: an untouched song
- **GIVEN** Conflict's charts are at the same levels and note counts on Phoenix and Phoenix 2
- **WHEN** a visitor types "Conflict" in the lookup on `/MixChanges/phoenix/phoenix-2`
- **THEN** Conflict is not offered

#### Scenario: an exact name first
- **GIVEN** both "Conflict" and "Conflict -SHORT CUT-" had a chart re-rated
- **WHEN** a visitor types "conflict"
- **THEN** "Conflict" is offered first

### Requirement: MIXDIFF-012 The answer for a song
Picking a song in the lookup MUST show an answer card with the song's jacket, name and artist and the verdict the
table gives, {n} being the larger of the song's chart counts on the two mixes.

| The song | Verdict | Charts shown with it |
|---|---|---|
| not in `From` | "New in {to} — {n} charts." | its charts on `To` |
| not in `To` | "Not in {to} — all {n} charts left with the song." | its charts on `From` |
| in both, some chart re-rated | "{m} of {n} charts moved.", {m} the charts re-rated | each re-rated chart, `From` → `To`, with ▲ or ▼ and the levels moved |
| in both, no chart re-rated | "Nothing moved — all {n} charts kept their level." | the charts that kept their level |

#### Scenario: a song with one chart moved
- **GIVEN** Iolite Sky has D20 → D21 and an unchanged S16 between Phoenix and Phoenix 2
- **WHEN** a visitor picks Iolite Sky in the lookup
- **THEN** the answer reads "1 of 2 charts moved."

### Requirement: MIXDIFF-013 The answer for a chart
Choosing a row in `Re-rated` or `Note Counts` MUST show the answer card for that chart, with the verdict the table
gives, the chart named by its difficulty on each mix (see CATALOG-006).

| The chart | Verdict |
|---|---|
| its level rose | "Moved up — {from difficulty} is now {to difficulty}.", with the song's re-rated charts, this one marked |
| its level fell | "Moved down — {from difficulty} is now {to difficulty}.", with the song's re-rated charts, this one marked |
| its level held | "{difficulty} didn't move.", with the chart shown |

#### Scenario: a row in Re-rated
- **GIVEN** Iolite Sky D20 on Phoenix is D21 on Phoenix 2
- **WHEN** a visitor chooses its row in `Re-rated`
- **THEN** the answer reads "Moved up — D20 is now D21."

#### Scenario: a row in Note Counts that kept its level
- **GIVEN** Iolite Sky D20 kept its level and went from 1,000 to 1,012 notes
- **WHEN** a visitor chooses its row in `Note Counts`
- **THEN** the answer reads "D20 didn't move."

### Requirement: MIXDIFF-014 What every answer card adds
Under its verdict, an answer card MUST add each line of the table that applies.

| When | Line |
|---|---|
| the answer is for a chart whose note count changed | "Re-stepped — {to notes} notes, was {from notes}.", grouped in thousands, with ▲ or ▼ and the notes gained or lost |
| otherwise, some of the song's charts changed note count | "{k} of this song's charts were re-stepped." |
| some of the song's charts are in only one of the two mixes, a song that arrived or left included | "{a} new charts" for those only in `To` and "{r} charts removed" for those only in `From`, joined by " · " when both apply |
| the song is in both mixes and some of its charts kept their level | "Unchanged Charts:" followed by each of those charts |

#### Scenario: unchanged charts listed
- **GIVEN** Iolite Sky has D20 → D21 and an unchanged S16 between Phoenix and Phoenix 2
- **WHEN** a visitor chooses the Iolite Sky row in `Re-rated`
- **THEN** the answer card shows "Unchanged Charts:" followed by S16

#### Scenario: a re-step under an unchanged level
- **GIVEN** Iolite Sky D20 kept its level and went from 1,000 to 1,012 notes
- **WHEN** a visitor chooses its row in `Note Counts`
- **THEN** the answer card adds "Re-stepped — 1,012 notes, was 1,000." with ▲12

### Requirement: MIXDIFF-015 The old Chart Compare address leads here
A request for `GET ChartCompare` MUST be answered with a permanent redirect (301) to `/MixChanges`.

#### Scenario: an old bookmark
- **GIVEN** a visitor kept a bookmark to `/ChartCompare`
- **WHEN** they open it
- **THEN** they are permanently redirected to `/MixChanges`

### Requirement: MIXDIFF-016 The first response lists every change
The page's first response MUST carry its heading, its line naming the pair, and every change between the two mixes, as
plain lists under the headings the tabs use (see MIXDIFF-006), in the table's order, leaving out a list with nothing in
it. Each chart MUST be a link to its page (see CPAGE-001) on the mix the table names. The tabs and the song lookup MUST
take the plain lists' place once they are ready, without the page moving to another scroll position, but a reader who has
scrolled into the plain lists MUST keep them until they are back at their top. A reload MUST start at the top.
Where MIXDIFF-004 shows a sentence in place of the tabs, the first response MUST carry that sentence and no list.

| List | Holds | Links to |
|---|---|---|
| `Re-rated` | every re-rated chart, under a heading for each folder of its `From` level, Singles first, then Doubles, then any other, lowest level first; its song's name and its difficulty on `From` and on `To` | the chart on `To` |
| `Arrived` | every song that arrived with the difficulty of each of its charts, then every chart added to a song that was already here | the chart on `To` |
| `Left` | every song that left with the difficulty of each of its charts, then every chart removed from a song that stayed | the chart on `From` |
| `Note Counts` | every chart whose note count changed, with its count on `From` and on `To` | the chart on `To` |

#### Scenario: a reader that runs no script
- **GIVEN** Iolite Sky D20 on Phoenix is D21 on Phoenix 2, and a song named Nxde is on Phoenix alone
- **WHEN** a reader that runs no script requests `/MixChanges/phoenix/phoenix-2`
- **THEN** under `Re-rated`, the "D20 folder" list holds Iolite Sky with D20 and D21, linking to its chart page
- **AND** `Left` holds Nxde with its charts

#### Scenario: a reader who has started reading
- **GIVEN** a visitor has scrolled to the thirtieth chart of `Re-rated` before the tabs are ready
- **WHEN** the tabs are ready
- **THEN** the plain lists stay where they are, and the tabs take their place once the visitor is back at their top

#### Scenario: a reload halfway down
- **GIVEN** a visitor has scrolled halfway down the page
- **WHEN** they reload it
- **THEN** the page starts at the top

#### Scenario: a pair with nothing between them
- **GIVEN** no chart was re-rated and no song or chart arrived or left between two mixes
- **WHEN** a reader that runs no script requests their page
- **THEN** the answer reads "Nothing changed between these two mixes."
