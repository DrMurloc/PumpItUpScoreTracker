---
prefix: VERSION
claims:
  api: [GET api/v2/versions]
---
# Versions - which patch of each mix a chart arrived in

## Purpose

Each mix's game patches are its **versions** (`1.00.0`, `1.01.0` and on), kept in release order with the day each
shipped where it is known. Every chart carries two version facts per mix: the version of that mix it was **added
in**, and its **debut**, the version of its origin mix in which it first appeared anywhere. Players see them on the
chart page and filter by them on `/Charts` and in the Chart Randomizer; partner tools list a mix's versions at
`GET api/v2/versions` and filter the chart reads by them, which is how a tool asks for "charts released after the
patch my cab runs". This spec says what a version is, what each version filter keeps, and how a version is written.
Adding a version and the charts a patch brings is the Bulk Add Charts page's own spec (see BULKADD-008, BULKADD-010);
the chart page's fact tiles (see CPAGE-010), the Newest content sort (see CHARTS-013), the export's columns (see
EXPORT-008), the randomizer's other settings (see DRAWSET-001) and a chart's history across mixes (see CSTATS-017)
have theirs.

## Requirements

### Requirement: VERSION-001 Each mix keeps its own versions, in release order
A mix MUST keep its own list of versions, each with a name of at most 16 characters, unique within the mix and kept
as the maintainer typed it, trimmed of the spaces around it (a typed `v1.03.0` keeps its `v`, and VERSION-011 then
writes it as a named version), a release date or none, and a place in the mix's release order. Every list MUST
be ordered by that place, never by the numbers in a name, since names such as `Release`, `JE` and `Pre-v1.10` are real
versions. A mix nobody has versioned MUST have an empty list. A version the maintainer adds from the Bulk Add Charts
page (see BULKADD-010) MUST take the place after the mix's last version.

#### Scenario: a new patch goes last
- **GIVEN** Phoenix 2 lists the versions `1.00.0` and `1.01.0`
- **WHEN** the maintainer adds the version `1.02.0` on the Bulk Add Charts page
- **THEN** Phoenix 2 lists `1.00.0`, `1.01.0` and `1.02.0`, in that order

### Requirement: VERSION-002 A chart's added-in version and its debut are read per mix
On each mix that holds a chart, the chart MUST carry the facts in the table. A chart MUST have at most one added-in
version per mix, the one it is recorded as entering that mix in. Whether the chart is a debut on a mix MUST be known
whether or not any version is.

| Fact | Read from | When it is unknown |
|---|---|---|
| Added in | the version of this mix the chart is recorded as entering in | none |
| Debut version | the added-in version of the chart on its origin mix, the mix it first appeared in | none, also when the origin mix's catalog does not hold the chart |
| Debut | yes when this mix is the chart's origin mix, no on a carry-over | always known |

#### Scenario: a carry-over from XX
- **GIVEN** a chart that first appeared in XX and is recorded as entering XX in `2.05.0` and Phoenix in `1.00.0`
- **WHEN** the chart is read on Phoenix
- **THEN** it was added in Phoenix `1.00.0`
- **AND** its debut version is XX `2.05.0`, and it is not a debut on Phoenix

### Requirement: VERSION-003 Every v2 chart row carries both timelines
Every chart row that `api/v2/charts`, `api/v2/charts/{chartId}` and `api/v2/charts/random` return MUST carry the
fields below, read as VERSION-002 says, each date written `yyyy-MM-dd` and each unknown value `null`.

| Field | Holds |
|---|---|
| `addedInVersion` | the name of the version of this mix the chart was added in |
| `addedOn` | that version's release date |
| `debutVersion` | the name of the chart's debut version, a version of `originalMix` |
| `debutedOn` | the debut version's release date |
| `debut` | `true` when this mix is the chart's origin mix, `false` on a carry-over |

#### Scenario: a Phoenix 2 debut
- **GIVEN** a chart that first appeared in Phoenix 2 version `1.01.0`, released 2026-09-03
- **WHEN** a tool calls `GET api/v2/charts?mix=Phoenix2`
- **THEN** the chart's row reads `addedInVersion` `1.01.0`, `addedOn` `2026-09-03`, `debutVersion` `1.01.0`, `debutedOn` `2026-09-03` and `debut` `true`

### Requirement: VERSION-004 `GET api/v2/versions` lists a mix's versions oldest first
`GET api/v2/versions` MUST answer with every version of the mix it is asked for, in release order, as one page (see
APICONV-006), each row carrying the fields below. A version that added no chart MUST still be listed, with zero
counts, and a mix nobody has versioned MUST be answered with an empty list. The `mix` parameter is required like on
every v2 read (see APICONV-003), and the answer is a catalog read that can be answered "nothing changed" (see
APICONV-011).

| Field | Holds |
|---|---|
| `name` | the version's name, bare: the value every version filter takes |
| `releaseDate` | the day it shipped, `yyyy-MM-dd`, or `null` where nobody dated it |
| `sortOrder` | its place in the mix's release order, lowest first |
| `chartCount` | how many of the mix's charts were added in this version, ghost charts aside (see GHOST-002) |
| `debutCount` | how many of those are debuts on this mix |

#### Scenario: Phoenix 2's versions
- **GIVEN** Phoenix 2 lists `1.00.0` and `1.01.0`, and 59 of its charts were added in `1.01.0`, every one a debut
- **WHEN** a tool calls `GET api/v2/versions?mix=Phoenix2`
- **THEN** the second row reads `name` `1.01.0`, `chartCount` 59 and `debutCount` 59
- **AND** `next` is `null`

#### Scenario: a mix with no versions
- **GIVEN** no version has been recorded for a mix
- **WHEN** a tool calls `GET api/v2/versions` for that mix
- **THEN** `data` is empty and `total` is 0

### Requirement: VERSION-005 What each version filter keeps
`api/v2/charts`, `api/v2/charts/skills` and `api/v2/charts/random` MUST take the version filters below. Filters sent
together MUST all hold, so `addedByVersion` with `addedAfterVersion` is a range. Every filter but `debut` MUST NOT
keep a chart whose added-in version is unknown; `debut` needs no version. On `api/v2/charts/random` the filters MUST
narrow the charts the draw picks from.

| Parameter | Keeps the charts |
|---|---|
| `addedInVersion` | added in one of the named versions of this mix |
| `addedByVersion` | added in the named version or any earlier one: everything a cab on that version has |
| `addedAfterVersion` | added in a version strictly after the named one: what a cab on that version is missing |
| `addedAfter` | added in a version released strictly after the date; a version with no release date is never after it |
| `debutedInVersion` | added in one of the named versions and a debut on this mix: what the version introduced |
| `debut` | `true`: the debuts on this mix; `false`: the carry-overs |

#### Scenario: what a cab behind a patch is missing
- **GIVEN** Phoenix charts added in `1.00.0`, `1.01.0` and `2.00.0`, and one whose version is unknown
- **WHEN** a tool calls `GET api/v2/charts?mix=Phoenix&addedAfterVersion=1.01.0`
- **THEN** the page holds the chart added in `2.00.0` alone

#### Scenario: the date form is exclusive
- **GIVEN** Phoenix version `1.01.0` was released on 2023-07-27 and `2.00.0` on 2024-05-27
- **WHEN** a tool calls `GET api/v2/charts?mix=Phoenix&addedAfter=2023-07-27`
- **THEN** the page holds the charts added in `2.00.0` and none added in `1.01.0`

#### Scenario: the carry-overs
- **GIVEN** a Phoenix chart that first appeared in XX and three charts that debuted on Phoenix
- **WHEN** a tool calls `GET api/v2/charts?mix=Phoenix&debut=false`
- **THEN** the page holds the chart from XX alone

### Requirement: VERSION-006 How a version name is read, and an unknown one refused
A version name MUST match a version of the mix in exactly its letter case, with spaces around it ignored.
`addedInVersion` and `debutedInVersion` MUST take several names as a comma list, the parameter repeated, or both, and
keep a chart that matches any of them; an empty value MUST be no filter. `addedByVersion` and `addedAfterVersion` take
one name, and `addedAfter` a date (see APICONV-010 for a repeated value or one that cannot be read). A name the mix
does not have MUST be refused with a 400 problem document (see APICONV-004) of code `invalid-version`, whose `title` is
"'<name>' is not a version of this mix." and whose `detail` is "The versions of <mix> are listed by
/api/v2/versions?mix=<mix>.". The names MUST be checked in the order `addedInVersion`, `addedByVersion`,
`addedAfterVersion`, `debutedInVersion`, the first unknown one named, and the version parameters MUST be checked
together where the table puts them among each endpoint's other checks.

| Endpoint | Checked before the version parameters | Checked after them |
|---|---|---|
| `api/v2/charts`, `api/v2/charts/skills` | `mix`, `type`, `level` (see CATALOG-017) | `channel`, `songType`, `cursor` |
| `api/v2/charts/random` | `mix`, `count` | `channel`, `chartTypes`, `songTypes`, `bucket`, `minLevel`, `maxLevel` |

#### Scenario: a comma list and a repeated parameter read alike
- **GIVEN** Phoenix charts added in `1.00.0`, `1.01.0` and `2.00.0`
- **WHEN** a tool calls `GET api/v2/charts?mix=Phoenix&addedInVersion=1.00.0&addedInVersion=2.00.0`
- **THEN** the page holds the charts added in `1.00.0` and in `2.00.0`, and none added in `1.01.0`

#### Scenario: a patch the mix never had
- **GIVEN** Phoenix has no version `9.99.9`
- **WHEN** a tool calls `GET api/v2/charts?mix=Phoenix&addedByVersion=9.99.9`
- **THEN** the answer is 400 with the `invalid-version` problem, titled "'9.99.9' is not a version of this mix."

#### Scenario: the wrong letter case
- **GIVEN** a mix whose one version is named `Release`
- **WHEN** a tool calls `GET api/v2/charts` for that mix with `addedInVersion=release`
- **THEN** the answer is 400 with the `invalid-version` problem

### Requirement: VERSION-007 A filter that leaves no version gives an empty answer, never an unfiltered one
Version filters that leave no version of the mix to match, or that ask for debuts and carry-overs at once
(`debutedInVersion` with `debut=false`), MUST be answered with no charts. On `api/v2/charts/random` that answer MUST be
an empty draw, with `limit` and `total` 0, given before `bucket`, `minLevel` and `maxLevel` are checked, and MUST NOT
draw from every version instead.

#### Scenario: a draw from the future
- **GIVEN** no Phoenix version was released after 2029
- **WHEN** a tool calls `GET api/v2/charts/random?mix=Phoenix&addedAfter=2030-01-01`
- **THEN** the draw holds no charts

### Requirement: VERSION-008 Version picks on the site mean the same everywhere
The `/Charts` Version facet, among its More filters, and the Chart Randomizer's Added in row MUST be offered only when
their mix - the mix in view on `/Charts`, the mix the randomizer draws from - has more than one version and at least one
of them has a chart added in it, and both MUST pick versions with the controls below. With nothing picked they MUST NOT
filter; with versions picked they MUST keep only the charts added in one of them, never a chart whose version is
unknown. A pick MUST be the exact set of versions named, so a version added later is not in it. Changing the
randomizer's mix MUST clear its picks.

| Control | Picks |
|---|---|
| a version's chip | toggles that version |
| `Through a version…` | every version up to and including the one chosen, replacing the picks; each chip stays toggleable after |
| `All` | every version of the mix |
| `Clear` | none |

#### Scenario: a cab one patch behind
- **GIVEN** a player's mix in view is Phoenix, whose versions run `1.00.0` to `2.12.0`
- **WHEN** they choose `v2.11.0` in `Through a version…` on `/Charts`
- **THEN** every version from `1.00.0` to `2.11.0` is picked and `2.12.0` is not

#### Scenario: a mix with one version
- **GIVEN** a player's mix in view has the one version `Release`
- **WHEN** they open More filters on `/Charts`
- **THEN** no Version facet is offered

### Requirement: VERSION-009 The `/Charts` Version facet's chips
The `/Charts` Version facet MUST show a chip per version of the mix in view, written `v<name>` with the number of charts
that match every other filter in force, and once the counts have loaded MUST hide a chip with none unless it is picked.
A chart whose version is unknown MUST NOT be counted. The chips MUST be grouped under `v<major>.x` headings when the
mix's versions carry two or more different majors (the digits before a name's first dot), with every version whose name
has no such major (`JE`, `Pre-v1.10`, `Release`) in an unheaded group after them, and MUST show no headings otherwise.
The `Debuts only` chip in the facet's head MUST keep only the debuts on the mix in view, and the version chips' counts
MUST then count debuts alone, so a chip reads as what that version introduced.

#### Scenario: Phoenix's chips
- **GIVEN** a player's mix in view is Phoenix, with 53 charts added in `1.01.0` and versions numbered `1.` and `2.`
- **WHEN** they open the Version facet on `/Charts`
- **THEN** the chips sit under the headings `v1.x` and `v2.x`
- **AND** the `1.01.0` chip reads `v1.01.0 (53)`

#### Scenario: Prime's pseudo-version
- **GIVEN** Prime's versions run `1.00.0` to `1.21.0` and then `JE`
- **WHEN** a player opens the Version facet on `/Charts` with Prime in view
- **THEN** the chips show no headings, and `JE` is a chip like the others

### Requirement: VERSION-010 `/Charts` keeps the picks in its address and names them in chips
`/Charts` MUST carry the picked versions in its address as `Version=` and a comma list of their names, and `Debuts
only` as `Debut=1`, so a shared link opens with the same picks, and MUST read an address as the table says. Above the
results, picks that are exactly the mix's first two or more versions MUST read as one chip `Through v<last>`, and any
other picks MUST read as one chip `v<name>` each; `Debuts only` MUST read as its own chip. Removing the `Through` chip
MUST clear every version pick, while Clear all MUST leave the version picks and `Debuts only` in place (see
CHARTS-004).

| In the address | Read as |
|---|---|
| `Version=` a comma list, the spaces around each name ignored | each name a pick, matched to the mix's versions in exactly its letter case |
| a name the mix does not have, or one in another letter case | a pick no chart matches, shown as its `v<name>` chip |
| `Debut=1` | `Debuts only` on |
| `Debut=` anything else, or no `Debut` | `Debuts only` off |

#### Scenario: a shared "through" link
- **GIVEN** Phoenix's first versions are `1.00.0`, `1.01.0` and `1.02.0`
- **WHEN** a visitor opens `/Charts?Version=1.00.0,1.01.0` with Phoenix in view
- **THEN** the results keep the charts added in `1.00.0` or `1.01.0`
- **AND** one chip reads `Through v1.01.0`

### Requirement: VERSION-011 How the chart page writes a version
The chart page's Debuted in and Added in tiles (see CPAGE-010) MUST write a version as the table says, the release
date in the page's language (see LANG-010). A version is numbered when its name starts with a digit.

| Version | Written |
|---|---|
| numbered, with a release date | `v2.12.0 · Dec 23, 2025` |
| numbered, no release date | `v1.10` |
| named (`Release`, `Pre-v1.10`, `JE`), with a release date | the date alone, `Apr 2, 2004` |
| named, no release date | the name, `JE` |

#### Scenario: an undated legacy patch
- **GIVEN** a chart that debuted in Prime's `JE`, which has no release date
- **WHEN** a player opens its chart page
- **THEN** its Debuted in tile reads `JE`

### Requirement: VERSION-012 How soon a change to the versions shows
A mix's version list - what `GET api/v2/versions` lists and what the version pickers offer - MUST be read from a copy
kept for up to fourteen days or until the site restarts; adding a version from the Bulk Add Charts page MUST replace
the copy from the next read, and Clear Cache MUST NOT (see CATALOG-013). A chart's versions, their names and
dates as the chart page and the v2 chart rows give them, and the counts `GET api/v2/versions` gives MUST be read from
the mix's chart list, and so change as CATALOG-012 says.

#### Scenario: a version added mid-fortnight
- **GIVEN** a tool read `GET api/v2/versions?mix=Phoenix2` an hour ago
- **AND** the maintainer has since added the version `1.02.0` on the Bulk Add Charts page
- **WHEN** the tool reads the list again
- **THEN** the list holds `1.02.0`
