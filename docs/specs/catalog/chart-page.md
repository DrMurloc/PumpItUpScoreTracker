---
prefix: CPAGE
claims:
  routes: [/Charts/{MixSlug}/{SongSlug}/{DifficultySlug}]
  api: [GET Chart/{id:guid}]
---
# The chart page - one chart's own address and record

## Purpose

Every chart in the catalog has a page of its own that anyone can open and link to, signed in or not: the chart's
name and facts, what kind of chart it is, Chart Stats, its step chart, its levels across mixes, its leaderboard and
the charts that play like it, with a signed-in player's own best on that chart beside the jacket. This spec owns a
chart's canonical address - the one address every other address of the chart, its id permalink included, redirects
to - and says what the page holds and which parts of it arrive before the page's live connection is up. The page's
head for search engines and link previews is in the SEO spec (see SEO-005), and each section's contents are in the
spec that owns them. The page links out to PIU Center and plays YouTube videos in an embedded player; what those
sites do is not described here.

## Requirements

### Requirement: CPAGE-001 Every chart has one canonical address
A chart's address on a mix MUST be `/Charts/{mix}/{song}/{difficulty}`, written from that mix's copy of the chart as
CPAGE-002 says, and every chart in the catalog MUST have one canonical address: its address on the mix the table
gives. The canonical address MUST be the same for every visitor, whatever their mix in view. Every link to a chart on
a page of PIU Scores, in the search, in an export and in the sitemap MUST be its canonical address, so that nobody is
redirected on the way. A link in a Discord post goes by the chart's id instead (see CPAGE-005).

| The chart | Its canonical address is its address on |
|---|---|
| is in Phoenix's catalog | Phoenix |
| is not in Phoenix's catalog, and is in the catalog of the mix it debuted on | the mix it debuted on |
| is in neither | the newest mix on the timeline whose catalog carries it |

#### Scenario: a chart Phoenix carries
- **GIVEN** Conflict S20 is in Phoenix's catalog, and Phoenix 2's catalog carries the same chart
- **WHEN** a visitor whose mix in view is Phoenix 2 follows the chart's id permalink
- **THEN** they are sent to `/Charts/phoenix/conflict/s20`

#### Scenario: a chart Phoenix dropped
- **GIVEN** a chart debuted on XX as D19, and XX's catalog carries it while Phoenix's does not
- **WHEN** a visitor follows the chart's id permalink
- **THEN** they are sent to its XX address, ending `/d19`

#### Scenario: a link on the chart list
- **GIVEN** Altale S21 is in both Phoenix's and Phoenix 2's catalogs, and a visitor's mix in view is Phoenix 2
- **WHEN** they follow the link on its card on `/Charts`
- **THEN** it leads to `/Charts/phoenix/altale/s21`, which answers with the page

### Requirement: CPAGE-002 How an address's mix, song and difficulty are written
Each segment of a chart's address MUST be written as the table says. Letters and digits of any script MUST be kept
and lowercased; a run of spaces, hyphens or underscores between two of them, with any other characters among them,
MUST become one hyphen, and one at the start or end MUST be dropped; every other character MUST be dropped without
leaving a hyphen. A redirect onto an address MUST carry the address percent-encoded.

| Segment | Written from | Examples |
|---|---|---|
| mix | the mix's display name (see CATALOG-001) | Phoenix `phoenix`, Phoenix 2 `phoenix-2`, XX `xx`, Rise Arcade `rise-arcade`, 3rd O.B.G `3rd-obg`, NX / New Xenesis `nx-new-xenesis` |
| song | the song's current name | Baroque Virus - FULL SONG `baroque-virus-full-song`, Why Don't You Get Up and Dance, Man? `why-dont-you-get-up-and-dance-man`, Allegro Più Mosso `allegro-più-mosso` |
| song, a name with no letter or digit | a fixed word | `!` `exclamation`; any other such name `untitled` |
| difficulty, a chart with no pre-Exceed slot | the type's letters, then the level (see CATALOG-006) | S20 `s20`, D21 `d21`, a 2-player co-op `coop2` |
| difficulty, a chart with a pre-Exceed slot (older mixes) | the slot's name, then the level | Crazy 6 `crazy-6`, Another Hard 9 `another-hard-9` |

#### Scenario: a title that is not plain ASCII
- **GIVEN** Allegro Più Mosso S19 is in Phoenix's catalog
- **WHEN** a visitor follows a redirect onto its canonical address
- **THEN** the redirect names `/Charts/phoenix/allegro-pi%C3%B9-mosso/s19`

### Requirement: CPAGE-003 An address names the chart that holds it on the mix it names
`/Charts/{mix}/{song}/{difficulty}` MUST be read in any letter case and MUST name the chart in the named mix's catalog
whose song and difficulty are written as the address writes them (see CPAGE-002), so an address with an older mix
names the chart that held that level on that mix. Addresses MUST be read against each mix's charts as CATALOG-012
keeps them. An address that names no chart MUST answer as not found with the 404 page (see PAGE-012).

| The address | Names |
|---|---|
| a mix, song and difficulty one chart on that mix holds | that chart |
| a song and difficulty two charts on that mix share | the one whose canonical address it is (see CPAGE-001), and where it's both's or neither's the one with the lower id; the other is not shown there, even when its id permalink (see CPAGE-005) leads to that address |
| a mix segment that names no mix | nothing |
| a song or difficulty no chart on that mix holds now - a name the song no longer has, or a level the chart has since left on that mix | nothing |

#### Scenario: the level a chart held on an older mix
- **GIVEN** a chart was D19 on XX and is D20 on Phoenix
- **WHEN** a visitor opens its XX address ending `/d19`
- **THEN** the address names that chart
- **AND** the visitor is sent on to its canonical address ending `/d20` (see CPAGE-004)

#### Scenario: no such chart
- **GIVEN** no song in Phoenix's catalog is written `no-such-song`
- **WHEN** a visitor opens `/Charts/phoenix/no-such-song/s20`
- **THEN** the answer is not found, with the 404 page

#### Scenario: two charts at one address
- **GIVEN** two charts of Adios were S6 on Fiesta: one had come out on NX Absolute, the other came out on Fiesta, and Phoenix has neither
- **WHEN** a visitor opens `/Charts/fiesta/adios/s6`
- **THEN** the one that came out on Fiesta shows

### Requirement: CPAGE-004 Every other address of a chart redirects permanently to its canonical address
A request whose path names a chart (see CPAGE-003) and is not exactly its canonical address, letter case included,
MUST be answered with a permanent redirect (301) to the canonical address, carrying no query string; the canonical
address itself MUST be answered with the page.

| The request | The answer |
|---|---|
| the canonical address, exactly | the page |
| the canonical address in another letter case | a 301 to the canonical address |
| the chart's address on another mix | a 301 to the canonical address |
| an older mix's address for a level the chart has since left | a 301 to the canonical address |

#### Scenario: another letter case
- **GIVEN** Conflict S20's canonical address is `/Charts/phoenix/conflict/s20`
- **WHEN** a visitor requests `/Charts/Phoenix/Conflict/S20`
- **THEN** the answer is a 301 to `/Charts/phoenix/conflict/s20`

#### Scenario: a Phoenix 2 address
- **GIVEN** Conflict S20 is in both Phoenix's and Phoenix 2's catalogs
- **WHEN** a visitor requests `/Charts/phoenix-2/conflict/s20`
- **THEN** the answer is a 301 to `/Charts/phoenix/conflict/s20`

### Requirement: CPAGE-005 The id permalink redirects to the canonical address
`GET Chart/{id}` MUST answer anyone, signed in or not, with a permanent redirect (301) to the canonical address of the
chart the id names, whatever the visitor's mix in view, and an id no chart has MUST be answered as not found with no
page. It MUST NOT appear in the API's Swagger document.

#### Scenario: an old link by id
- **GIVEN** Conflict S20's canonical address is `/Charts/phoenix/conflict/s20`
- **WHEN** a visitor follows a link to `/Chart/{Conflict S20's id}`
- **THEN** the answer is a 301 to `/Charts/phoenix/conflict/s20`

### Requirement: CPAGE-006 Every section follows the mix the chart is shown on
The page shows the chart on the mix CURMIX-007 names for it, and every section of the page - the facts, the song's
other charts, the step chart, Chart Stats, the leaderboard, a player's best and the charts like it - MUST read that
same mix, even where it is not the visitor's mix in view.

#### Scenario: a chart the mix in view does not carry
- **GIVEN** a chart is carried only by XX, and PlayerOne's mix in view is Phoenix 2
- **WHEN** PlayerOne opens the chart's page
- **THEN** its Chart Stats and its leaderboard are XX's

### Requirement: CPAGE-007 The page's sections, in order
The page MUST hold the sections below, in this order, and leave out a section only where the table says. The hero's
heading MUST be the page's one top heading, and every other section's heading MUST be a heading one level below it.

| Section | Heading and caption | Shown |
|---|---|---|
| the hero | the song's name and the chart's difficulty (see CPAGE-009 to CPAGE-013) | always |
| Chart Stats (see CSTATS-003) | "Chart Stats" | always |
| the step chart, at the anchor `#step-chart` | "Step chart", "Time runs downward — arrows colored by panel, feet, or timing." | only where the chart has a step chart on the mix (see CPAGE-014) |
| History | "History", "Level changes across mixes, from the catalog record." | except where CPAGE-017 leaves it out |
| Leaderboard | "Leaderboard" | always (see CPAGE-018) |
| Charts like this | "Charts like this", "From the similarity graph — evidence-weighted, rebuilt nightly." | always (see CPAGE-019) |

#### Scenario: a chart with no step chart
- **GIVEN** a chart that has no step chart on Phoenix
- **WHEN** a visitor opens its Phoenix page
- **THEN** Chart Stats is followed by History or the Leaderboard, with no Step chart section between

### Requirement: CPAGE-008 What the first response carries
The page's first response MUST carry the parts of the table that it says, so a reader that runs no script reads them,
and the rest MUST appear once the page's live connection is up.

| Part | In the first response | Once the live connection is up |
|---|---|---|
| the song's name, song type and artists, the song's other charts, the fact tiles, the verdict and its chips, the PUMBILITY presence and the PIU Center links | yes | unchanged |
| History | yes | unchanged |
| the step chart | its frame, which the page's own script draws once it loads, without the live connection | unchanged |
| Charts like this | the similar charts as plain links, each one with a video carrying an art button that does nothing until the live connection is up | the interactive shelf takes their place |
| the jacket and its video | no | yes |
| a signed-in player's best | no | yes |
| Chart Stats and the leaderboard | their headings | their contents |
| the step chart's comment panel | no | yes |

#### Scenario: a reader that runs no script
- **GIVEN** Conflict S20 is in Phoenix's catalog
- **WHEN** a reader that runs no script requests `/Charts/phoenix/conflict/s20`
- **THEN** the answer carries "Conflict S20" as the page's heading
- **AND** it carries no leaderboard rows

### Requirement: CPAGE-009 The hero names the chart, its song and the song's other charts
The hero MUST show the jacket, which plays the chart's video in an embedded player where it has one (see VIDEO-002),
the song's name and the chart's difficulty (see CATALOG-006) as the page's heading, as in "Conflict S20", the song's
name leading to the song's page (see SONGPAGE-002), the song's type, "song by {artist}" and "· steps by {step
artist}", the last left out where the chart has no step artist or its step artist is "Unknown", and each person in
both a link (see ARTIST-008). Where the song has more than one chart on the mix, ghost charts and the rest each
counted by themselves (see GHOST-003), the hero MUST show every one of them as a difficulty bubble, singles first,
then doubles, single performance, double performance, co-op and half-double, each type by level from lowest, the chart
itself in its place and not a link, and every other chart a link to its page (see CPAGE-001).

#### Scenario: a song with three charts
- **GIVEN** Conflict has an S20, a D24 and an S12 on Phoenix
- **WHEN** a visitor opens Conflict S20's page
- **THEN** the page's heading reads "Conflict S20"
- **AND** the bubbles read S12, S20, D24, where S12 and D24 are links and S20 is not

### Requirement: CPAGE-010 The fact tiles
Under the chart's identity the hero MUST show the tiles below, in this order, each where the table says, and they
MUST be marked to stay out of search snippets (see SEO-012).

| Tile | Value | Shown |
|---|---|---|
| BPM | the song's BPM, to two decimals at most, or "{min}–{max}" when it varies | where the song has a BPM |
| Notes | the chart's note count on the mix, grouped in thousands as the page's language writes numbers (see LANG-010) | where the note count is above 0 |
| Notes per Second | the chart's notes per second from its PIU Center analysis (see PIUC-010), to one decimal at most | where the chart has one |
| Debuted in {mix} or Debuted in, then Added in {mix} | the chart's debut, and the version it entered the mix it is shown on, written as VERSION-011 says | as VERSION-012 says |
| Channel | the song's channel on the mix | as CHANNEL-013 says |
| Scores tracked | the chart's tracked scores on the mix (see CSTATS-001), grouped in thousands | always, 0 included |
| Pass rate | the chart's pass rate (see CSTATS-001) | always, 0% where there are no scores |

#### Scenario: a chart nobody has scored
- **GIVEN** a chart on Phoenix with no tracked scores
- **WHEN** a visitor opens its page
- **THEN** the tiles read 0 Scores tracked and 0% Pass rate

### Requirement: CPAGE-011 The verdict, the chips and the PUMBILITY presence
Under the fact tiles the hero MUST show, in this order: the chart's difficulty verdict (see CSTATS-013); every skill
chip the chart wears on the mix, never cut to a few, in its Core Skills and Features groups with the Speed band (see
SPEED-003) in place of the speed chip (see SKILLS-001, SKILLS-021); the "Pass Difficulty · {tier}" and "Score
Difficulty · {tier}" chips in their tiers' colors where the chart holds a tier on both the stored Pass Count and Scores
lists (see CTIER-001), read alone with no Official Scores blend and no Phoenix 2 stand-in (see CSTATS-012), unless both
are Medium, Overrated written "1+ Level Easier" and Underrated "1+ Level Harder"; "Plates · spiky" or "Plates · smooth"
(see CSTATS-014); and the chart's place in the PUMBILITY top 50s by title (see PRESENCE-001, PRESENCE-004).

#### Scenario: a chart hard to pass and easy to score
- **GIVEN** a chart whose pass tier is Very Hard and whose score tier is Easy
- **WHEN** a visitor opens its page
- **THEN** the hero shows "Pass Difficulty · Very Hard" and "Score Difficulty · Easy"

#### Scenario: a chart Medium on both lists
- **GIVEN** a chart whose pass tier and score tier are both Medium
- **WHEN** a visitor opens its page
- **THEN** the hero shows neither a Pass Difficulty nor a Score Difficulty chip

#### Scenario: a new chart with nothing to say yet
- **GIVEN** a chart with 6 tracked scores, on no tier list, with no skill chip and in no top 50
- **WHEN** a visitor opens its page
- **THEN** the hero goes from its fact tiles to the PIU Center link with nothing drawn between them

#### Scenario: an Underrated pass tier
- **GIVEN** a chart whose pass tier is Underrated and whose score tier is Hard
- **WHEN** a visitor opens its page
- **THEN** the hero shows "Pass Difficulty · 1+ Level Harder" and "Score Difficulty · Hard"

### Requirement: CPAGE-012 The page links out to PIU Center twice
The hero MUST carry "View full chart on PIU Center", a link to the chart's own PIU Center page where its banked PIU
Center analysis names one and to PIU Center's front page otherwise, and Charts like this MUST end with "Chart
analysis made possible by PIU Center", PIU Center a link to its front page; both MUST open in a new tab.

#### Scenario: a chart PIU Center has never analysed
- **GIVEN** a chart with no banked PIU Center analysis
- **WHEN** a visitor opens its page and picks "View full chart on PIU Center"
- **THEN** PIU Center's front page opens in a new tab

### Requirement: CPAGE-013 A signed-in player's best sits under the jacket
Under the jacket a signed-in player MUST see their record panel (see RECORD-009) for the chart on the mix the page shows
it on, with their Score History on the chart across every mix beneath it (see HISTORY-010), and a visitor who is not
signed in MUST see nothing there. What the panel shows, and what a save from it says, are the Record Score spec's (see
RECORD-008, RECORD-009).

#### Scenario: a chart the mix in view does not carry
- **GIVEN** a chart is carried only by XX, and PlayerOne's mix in view is Phoenix 2
- **WHEN** PlayerOne opens the chart's page
- **THEN** the panel under the jacket is headed "Your best · XX"

### Requirement: CPAGE-014 The step chart section shows where the chart has one
The Step chart section MUST be on the page only where the chart has a step chart on the mix it is shown on (see
STEPS-001), and its arrows MUST be drawn by the page's own script once the page loads, not by its live connection.

#### Scenario: the step chart without the live connection
- **GIVEN** a chart that has a step chart on Phoenix, and a visitor whose live connection has not come up
- **WHEN** the page's script has loaded
- **THEN** the Step chart section shows the chart's arrows

### Requirement: CPAGE-015 The step chart carries the chart's comments
The Step chart section MUST carry the step chart's comment panel (see STEPCMT-009), and its "Open thread" MUST open the
chart details dialog on its Comments tab (see DETAILS-010). The chart page MUST carry no comments anywhere else, so a
chart without a step chart on the mix MUST show none on its page.

#### Scenario: a chart with no step chart
- **GIVEN** a chart has no step chart on Phoenix
- **WHEN** a visitor opens its Phoenix page
- **THEN** the page shows no comments

### Requirement: CPAGE-017 History lists the chart's level on every mix that carries it
History MUST list the chart's levels across mixes (see CSTATS-016), each mix with the line the table gives, its
levels written as type letters and level, and every line but the last dimmed. History MUST be left out where the chart
has no life across mixes (see CSTATS-016).

| The mix | Its line |
|---|---|
| the first on the list | "debuted at {level}" |
| its level differs from the mix before it on the list | "rerated {level}" and the change, "▲ +1" up or "▼ -1" down |
| its level is the one on the mix before it | "unchanged · {level}" |

#### Scenario: a chart rerated once
- **GIVEN** a chart is D19 on XX, D20 on Phoenix and D20 on Phoenix 2, and no other mix carries it
- **WHEN** a visitor opens its page
- **THEN** History reads XX "debuted at D19", Phoenix "rerated D20" with "▲ +1", and Phoenix 2 "unchanged · D20"

### Requirement: CPAGE-018 The leaderboard opens on World for everyone
The Leaderboard section MUST show the chart's leaderboard on the mix the chart is shown on (see CHARTLB-001), opening
on World for every visitor, signed in or not.

#### Scenario: a signed-in player
- **GIVEN** PlayerOne is signed in and belongs to a community
- **WHEN** PlayerOne opens a chart's page
- **THEN** the leaderboard opens on World

### Requirement: CPAGE-019 Charts like this lists the similar charts as links
Charts like this MUST list the similar charts at or above the match floor, in match order (see SIMILAR-004,
SIMILAR-005), each a link to its page (see CPAGE-001), as plain links in the first response, and the interactive shelf
MUST take their place once the page's live connection is up.

#### Scenario: before and after the connection
- **GIVEN** a chart with three similar charts at or above the shelf's match floor on Phoenix
- **WHEN** a reader that runs no script requests its page
- **THEN** the answer carries a link to each of the three charts' pages
