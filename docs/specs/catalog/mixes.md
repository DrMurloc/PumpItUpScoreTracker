---
prefix: MIXPAGE
claims:
  routes: [/Mixes, "/Mixes/{mix}", "/Mixes/{mix}/{version}", /MixChanges, "/MixChanges/{FromSlug}/{ToSlug}"]
  api: [GET ChartCompare]
---
# Mixes - every mix, its updates, and what changed from one to another

## Purpose

`/Mixes` lists every Pump It Up mix since 1999. Each has a page with its songs, its levels and its updates, and with
what changed from the mix before, or from any other: which charts were uprated or downrated, which songs and charts
are new, came back or left, and which were re-stepped. An update has a page with what it brought. Anyone can read
them, and so can a search engine. A chart keeps one identity on every mix that has it (see CATALOG-005), which is what
makes two mixes comparable. The pages' heads are in the SEO spec (see SEO-018, SEO-022).

## Requirements

### Requirement: MIXPAGE-001 Every mix there is, newest first
`/Mixes` MUST list all thirty-three mixes (see CATALOG-001), the newest first, each with its year, how many songs and
charts it has, and how many of the songs first came out there. A mix whose songs nobody has on file MUST stand there
and say "Its songs aren’t known yet".

#### Scenario: a look at the list
- **GIVEN** Phoenix 2 has 686 songs and 4,940 charts, 29 of the songs were on no mix before it, and nobody has the songs of Pro on file
- **WHEN** a visitor opens `/Mixes`
- **THEN** Phoenix 2 stands first, with "686 songs, 4,940 charts" and "29 new"
- **AND** Pro says "Its songs aren’t known yet"

### Requirement: MIXPAGE-002 A mix and an update each have an address
Every mix MUST have a page at `/Mixes/{mix}`, written as a chart's address writes it (see CPAGE-002), and every update
that brought a chart one at `/Mixes/{mix}/{version}`, by its name as it is there and in a filter, `1.02.0` (see
VERSION-001); on the pages it reads v1.02.0 (see VERSION-011), and one with a name, such as JE, that name. What a mix
came out with is no update: the address of its first version MUST lead to the mix's page. The page of a mix whose
songs nobody has MUST say that and nothing else. An address that names no mix, or an update the mix never had, MUST
answer as PAGE-012 says.

#### Scenario: an update and a first version
- **GIVEN** Phoenix 2 came out with 1.00.0, and 1.02.0 is one of its updates
- **WHEN** a visitor opens `/Mixes/phoenix-2/1.00.0`
- **THEN** they're led to `/Mixes/phoenix-2`, while `/Mixes/phoenix-2/1.02.0` is a page

#### Scenario: another mix's update
- **GIVEN** Phoenix had an update 2.12.0, and Phoenix 2 had none of that name
- **WHEN** a visitor opens `/Mixes/phoenix-2/2.12.0`
- **THEN** the answer is not found

### Requirement: MIXPAGE-003 What a mix's page has
The page MUST have the parts of the table, in its order.

| Part | Has | Left out |
|---|---|---|
| its head | the name, the day it came out, how many songs and charts, and for a signed-in player how many they've passed, with a way to the others in the chart list | - |
| Its levels | how many charts at each level (see MIXKIT-004); a press opens those in the chart list | before Exceed, whose levels are on another scale (see MIXKIT-005) |
| What changed | MIXPAGE-004 to MIXPAGE-007 | - |
| Updates | the newest first, those that brought a chart, each with its day, or "Day unknown", and how many songs and charts it brought | on a mix with one version |
| Every song | A to Z, each with the lowest and the highest level it has here, or before Exceed how many charts | - |
| Before, After | the mix before it and the one after it on the main line | on a mix beside the main line (see MIXKIT-006) |

#### Scenario: Prime
- **GIVEN** Prime's updates run to 1.21.0 and JE, whose day nobody knows
- **WHEN** a visitor opens `/Mixes/prime`
- **THEN** under Updates JE says "Day unknown"
- **AND** Before leads to Fiesta 2, and After to Prime 2

### Requirement: MIXPAGE-004 What changed, from the mix before or from any other
"What changed" MUST compare the mix with the one before it on the main line, unless the reader picks another under
"Compared with", a newer one too. A mix beside the main line MUST be compared with the newest of the main line older
than it, and The 1st Dance Floor with the one after it. It MUST show the seven kinds of MIXPAGE-005 as numbers to
press, open on the first that has something, and MUST NOT take a press on one with nothing. The pair and the kind MUST
stand in the address: `From`, left out for the usual one, and `Show`, as `up`, `down`, `songs`, `charts`, `back`,
`left` or `steps`. An address with `Show` MUST begin at "What changed", and one that names a kind with nothing in it
MUST open on the first that has something.

#### Scenario: Phoenix 2
- **GIVEN** Phoenix is the mix before Phoenix 2 on the main line
- **WHEN** a visitor opens `/Mixes/phoenix-2`
- **THEN** "What changed" is from Phoenix, with 302 uprated, 36 downrated, 67 new songs and 204 charts that left

#### Scenario: a longer way
- **GIVEN** a visitor is on `/Mixes/phoenix-2`
- **WHEN** they pick XX under "Compared with" and press "Left"
- **THEN** the address reads `/Mixes/phoenix-2?From=xx&Show=left`, and the charts XX had and Phoenix 2 hasn't are listed

### Requirement: MIXPAGE-005 How each chart is counted
Every chart on either mix but a ghost (see GHOST-002), at its level on the mix and never a season's (see SEASON-010),
MUST be counted once, under the first line of the table that's true of it, or under none where nothing changed.
"Re-stepped" is counted beside the others: a chart that has both another level and other notes stands under both.

| Kind | Counts | A chart |
|---|---|---|
| "Uprated", "Downrated" | charts | on both mixes, with a higher level here, or a lower one |
| "Came back" | charts | here and not on the other mix, but on a mix of the main line older than both |
| "New songs" | songs | here, of a song that had no chart on the other mix, nor on any mix of the main line older than both |
| "New charts" | charts | here and not on the other mix, of a song that had another chart there or on an older one |
| "Left" | charts | on the other mix and not here |
| "Re-stepped" | charts | on both mixes, with another number of notes (see CATALOG-010) |

#### Scenario: from XX to Phoenix
- **GIVEN** Pandora S2 was on a mix older than XX, not on XX, and is on Phoenix; 1948 came out on Phoenix; and XX had the song All I Want For X-mas, but not its S15
- **WHEN** a visitor reads what changed on Phoenix
- **THEN** Pandora S2 is under "Came back", 1948 under "New songs" and All I Want For X-mas S15 under "New charts"

#### Scenario: a song from beside the main line
- **GIVEN** a song came out on Rise and was new on Phoenix 2's list, and Phoenix never had it
- **WHEN** a visitor reads "New songs" on Phoenix 2
- **THEN** the song is among them, and the page says how many of them came over from Rise

### Requirement: MIXPAGE-006 What can't be compared is said, not guessed
Between a mix from before Exceed and one from after, "Uprated" and "Downrated" MUST NOT be there, and a line MUST say
why: a level had a name and a scale of its own. A co-op's number of players is no level, so a co-op MUST NOT be
uprated or downrated. "Re-stepped" MUST be there only between mixes whose numbers of notes are known, from Phoenix on,
and MUST say how many charts couldn't be compared for want of one.

#### Scenario: the change of scale
- **GIVEN** The Prex 3 is the mix before Exceed
- **WHEN** a visitor opens `/Mixes/exceed`
- **THEN** there is no "Uprated" and no "Downrated", and a line says that nothing counts as either between the two

#### Scenario: notes nobody counted
- **GIVEN** between Phoenix and Phoenix 2 24 charts have another number of notes, and 69 more lack the number on one of the two
- **WHEN** a visitor presses "Re-stepped" on Phoenix 2
- **THEN** the 24 are listed, the largest change first, with "69 charts couldn’t be compared."

### Requirement: MIXPAGE-007 A kind is shown folder by folder, or song by song
Under each kind its charts MUST stand with their song, their level here and what it was, or their notes here and
there. "Uprated", "Downrated", "New charts", "Came back" and "Left" with more than 36 charts MUST show how many are in
each folder as bars, by the level here, and one folder at a time, the fullest first. Under "Came back" and "Left"
whole songs MUST stand before the single charts of songs that stayed, and the folders hold those alone. A press on a
chart MUST open its details (see DETAILS-001), on this mix, or on the other for one that left. Where a filter finds
the same charts, a link MUST list them in the chart list.

#### Scenario: the fullest folder
- **GIVEN** 25 of the 302 charts Phoenix 2 uprated are a D22 there, more than in any other folder
- **WHEN** a visitor opens `/Mixes/phoenix-2?Show=up`
- **THEN** D22's 25 charts are listed, each with its level on Phoenix
- **AND** "302 charts in the chart list" leads to them all

#### Scenario: a song that left whole
- **GIVEN** Nxde had ten charts on Phoenix and has none on Phoenix 2
- **WHEN** a visitor presses "Left" on Phoenix 2
- **THEN** Nxde stands there once, among the whole songs, with its ten charts

### Requirement: MIXPAGE-008 What an update brought
An update's page MUST say its day, or "Day unknown", how many songs and charts it brought, how many of the charts were
never seen on any mix before, and the hardest of those, with a way to its charts in the chart list. The songs that
first came out with it MUST stand under "New songs", and those that had been on a mix before under "Charts for older
songs", each with the charts it brought. "Before" and "After" MUST lead to the updates around it, the mix's page
standing for the version it came out with.

#### Scenario: Phoenix 2's 1.02.0
- **GIVEN** it brought 172 charts of 21 songs on 2026-10-15, 96 of the charts and 4 of the songs for the first time anywhere
- **WHEN** a visitor opens `/Mixes/phoenix-2/1.02.0`
- **THEN** it reads "4 new songs, and charts for 17 songs from before." and "96 never seen before"
- **AND** "Before" leads to v1.01.0, and "After" to v1.03.0

### Requirement: MIXPAGE-009 The addresses of Mix Changes lead here
The addresses of the older page MUST redirect to the mix's page with the same pair, as the table says, and
`GET ChartCompare`, older still, MUST answer a permanent redirect to `/MixChanges`, which leads on.

| Address | Leads to |
|---|---|
| `/MixChanges/{from}/{to}` | `/Mixes/{to}?From={from}&Show=up`, without `From` where that's the usual one (see MIXPAGE-004) |
| `/MixChanges`, or with a name no mix has, or the same mix twice | the page of the mix in view, with `Show=up` |

#### Scenario: a link in an old post
- **GIVEN** somebody once posted `/MixChanges/xx/phoenix-2`
- **WHEN** a visitor follows it
- **THEN** `/Mixes/phoenix-2?From=xx&Show=up` opens, at "What changed"

#### Scenario: the oldest address of all
- **GIVEN** a visitor kept a bookmark to `/ChartCompare`, and Phoenix 2 is the mix in view
- **WHEN** they open it
- **THEN** they end on the page of Phoenix 2, at "What changed"

### Requirement: MIXPAGE-010 The pages are whole in the first response
The first response of `/Mixes`, of a mix's page and of an update's MUST carry all that the page says for its address,
with its links: every song of the mix, the seven numbers, each a link to its kind, and the charts of the kind that's
shown. For a signed-in player it MUST carry their own numbers, as a song's page does (see SONGPAGE-009).

#### Scenario: a reader that runs no script
- **GIVEN** 204 charts of Phoenix aren't on Phoenix 2, Nxde's ten among them
- **WHEN** a reader that runs no script requests `/Mixes/phoenix-2?Show=left`
- **THEN** the answer names Nxde and links to its page
- **AND** it links to the page of every song of Phoenix 2
