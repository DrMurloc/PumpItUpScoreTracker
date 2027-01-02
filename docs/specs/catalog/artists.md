---
prefix: ARTIST
claims:
  routes: [/Artists, "/Artists/{artist}", /StepArtists, "/StepArtists/{artist}"]
  api: [GET StepArtists]
---
# Artists - who made the songs, who made the steps, and a page for each

## Purpose

Song Artists, at `/Artists`, lists the people who made Pump It Up's songs, and Step Artists, at `/StepArtists`, those
who made the steps, on the mix in view or on every mix. Whoever made two or more has a page: what they made, when it
came, with whom, and how much of it a player has passed. They're people and not credits, so BanYa stands there once,
and a song by two under both. Who is behind a credit is decided in one place for the whole site (see PQL-026). Nothing
is said of anybody but what the catalog knows: no picture, no link to another site, no biography. How the lists are
searched and filtered is the chart list's (see CHLIST-001), and the pages' heads are in the SEO spec (see SEO-018,
SEO-021).

## Requirements

### Requirement: ARTIST-001 Two lists of people
`/Artists` MUST list, for anyone, everybody who made a song that has a chart that fits what's asked, and
`/StepArtists` everybody who made the steps of one, each person once as PQL-026 has them. An entry MUST say the name,
how many of their songs or charts fit, and from which year to which; a song artist's shows some of the jackets, and a
step artist's the levels they wrote for. There MUST be 48 to a page, in the order the table gives. Whatever credits
nobody, or only the maker of the game, MUST be in neither list. Everything else MUST be as on `/Songs` (see
SONGPAGE-001), but for the looks, which these lists don't have. The search finds names alone.

| List | Opens on | Its other sorts |
|---|---|---|
| Song Artists | Songs, most first | Name, A to Z; First song, newest first |
| Step Artists | Charts, most first | Name, A to Z; First chart, newest first |

#### Scenario: who made the most
- **GIVEN** BanYa made 101 songs, alone or with others, MAX 54, and nobody else as many
- **WHEN** a visitor opens `/Artists?Mixes=All`
- **THEN** BanYa stands first with 101 songs, and MAX second

#### Scenario: a song by two
- **GIVEN** Paradoxx is credited to SLAM & Nato, and SLAM is another name of MAX's
- **WHEN** a visitor opens `/Artists?Filter=song = 'Paradoxx'`
- **THEN** MAX and Nato are listed, each with 1 song

#### Scenario: an old bookmark
- **GIVEN** somebody kept `/stepartists` from years ago
- **WHEN** they open it
- **THEN** the list of step artists shows

### Requirement: ARTIST-002 Somebody is found by their other names too
What's typed on these lists MUST find a person by their name, and by a credit that's theirs alone. Where only the
credit fits, the entry MUST say so: "as {credit}". A credit of several people MUST NOT find any of them by the others'
names.

#### Scenario: another name
- **GIVEN** MAX is credited as SLAM on some songs
- **WHEN** a visitor types "slam" on `/Artists`
- **THEN** MAX is listed, with "as SLAM"

#### Scenario: the other one on the credit
- **GIVEN** Paradoxx is credited to SLAM & Nato
- **WHEN** a visitor types "nato"
- **THEN** Nato is listed, and MAX isn't

### Requirement: ARTIST-003 A page from two songs on
Everybody with two songs or more MUST have a page at `/Artists/{artist}`, and everybody who stepped two charts or more
one at `/StepArtists/{artist}`, the name written the way CPAGE-002 writes a song's. Where two people would share an
address, the one with fewer MUST have `-2` behind the name. Somebody with one song or one chart has no page of their
own: their address, their row in the list and in the search MUST lead to that song's page. In a credit and under "Made
together with" they MUST stand as plain text. An address nobody has MUST answer as PAGE-012 says.

#### Scenario: a page and a song
- **GIVEN** MAX made 54 songs, and PODA one, 4NT
- **WHEN** a visitor opens `/Artists/poda`
- **THEN** they're led to `/Songs/4nt`, while `/Artists/max` is a page

#### Scenario: a step artist with one chart
- **GIVEN** the only chart MANWOL stepped is Beat of The War 2 S21
- **WHEN** a visitor presses MANWOL on the list of step artists
- **THEN** the page of Beat of The War 2 opens

### Requirement: ARTIST-004 A page shows what the reader was looking at, and says how much more there is
A page MUST be able to show the person's songs or charts in the three ways of the table, each with its number and one
press from the others. It MUST open on the first of them that has something. The mixes and the filter MUST come along
from the list the reader was on, in the same keys (see CHLIST-007), and what was typed MUST NOT.

| Way | Shows | There |
|---|---|---|
| "Fits the filter" | what fits the filter, on the mixes looked at | when the reader came with a filter |
| "On {mix}" | what's on the mixes looked at | unless that's every mix |
| "All" | everything they ever made | always |

#### Scenario: from Phoenix 2
- **GIVEN** 92 of BanYa's 101 songs are on Phoenix 2, the mix in view
- **WHEN** a visitor opens `/Artists/banya`
- **THEN** the 92 are listed under "On Phoenix 2", with "All" beside it, which says 101

#### Scenario: nothing on this mix
- **GIVEN** none of Eun Ji Won's three songs is on Phoenix 2, the mix in view
- **WHEN** a visitor opens `/Artists/eun-ji-won`
- **THEN** the three are listed under "All"

### Requirement: ARTIST-005 What a song artist's page says
The page MUST say what the table does, each where there is something to say.

| What | Says |
|---|---|
| the name | as the game writes it, and "Also as" the other names on their credits, six at most and then how many more |
| in a sentence | how many have made more, for the twelve with the most; the mix that brought most of their songs; somebody who is on every one of them; how many of their songs the mix in view has |
| in numbers | their songs, their charts, which open in the chart list, how many they made with others, and from which year to which |
| Who stepped them | the four with the most of their charts |
| Made together with | up to six people on the same songs |
| Same name, on the steps | the page of the step artist of that name, where there is one, with how many charts |
| When the songs came | from eight songs on, the jackets, by the mix each came out on |
| Songs | the cards of `/Songs` (see MIXKIT-003), the oldest first, 24 and then more at a press |

#### Scenario: BanYa
- **GIVEN** nobody made more songs than BanYa's 101, of which 20 came out on The Rebirth in 2002
- **WHEN** a visitor opens `/Artists/banya` with Phoenix 2 in view
- **THEN** it reads "Nobody has more songs in the catalog. 20 of them came with The Rebirth in 2002. 92 of 101 are on Phoenix 2."

#### Scenario: songs and steps
- **GIVEN** msgoon made 8 songs and stepped 22 charts
- **WHEN** a visitor opens `/Artists/msgoon`
- **THEN** "Same name, on the steps" leads to `/StepArtists/msgoon`, with 22 charts

### Requirement: ARTIST-006 What a step artist's page says
The page MUST say what the table does, each where there is something to say, for the charts the reader looks at (see
ARTIST-004), but for What they ask for, which counts everything they made.

| What | Says |
|---|---|
| the name | as on a song artist's page (see ARTIST-005) |
| in a sentence | the skill they use most beyond the usual, and for the six with the most charts how many have more |
| in numbers | as on a song artist's page (see ARTIST-005), with charts in place of songs, and the way to the song artist of that name, where there is one |
| What they ask for | from ten charts with known skills on (see SKILLS-022): up to four skills they use more than everybody together and three they use less, each with how many of 100 charts have it, theirs and everybody's |
| Levels | how many charts at each level (see MIXKIT-004); a press opens those in the chart list; nothing for somebody who made co-ops alone |
| Most played | the 16 charts most players have a score on, and a way to all of them in the chart list; letters aren't counted, so on a mix with legacy scoring they stand by name |

#### Scenario: a hand
- **GIVEN** 30 of 100 of a step artist's charts have Brackets, and 18 of 100 of everybody's
- **WHEN** a visitor opens their page
- **THEN** "What they ask for" has Brackets, with 30 beside 18

#### Scenario: a bar
- **GIVEN** NIMGO stepped S18s that are on Phoenix 2, the mix in view
- **WHEN** a visitor presses the bar of S18 on `/StepArtists/nimgo`
- **THEN** the chart list opens with `stepArtist = 'NIMGO' and level = S18`, and as many charts as the bar said

### Requirement: ARTIST-007 How much of it you've passed
On both kinds of page a signed-in player MUST read how many of the person's charts on the mix in view they've passed,
"You’ve passed {n} of {m} on {mix}", with a way to the ones they haven't played, in the chart list. Somebody who isn't
signed in MUST read in its place how many there are to pass, with "Sign in". With none of their charts on the mix
there MUST be neither.

#### Scenario: a player's progress
- **GIVEN** 540 of BanYa's charts are on Phoenix 2, and PlayerOne has passed 212 of them there
- **WHEN** they open `/Artists/banya` with Phoenix 2 in view
- **THEN** it reads "You’ve passed 212 of 540 on Phoenix 2."

### Requirement: ARTIST-008 A credit leads to everybody in it
Wherever a song's or a chart's credit stands on a song's page (see SONGPAGE-003), a chart's page (see CPAGE-009) or in
a chart's details (see DETAILS-004), it MUST read as it's printed, and each person in it who has a page (see
ARTIST-003) MUST be a link of their own to it. Whoever is nobody by PQL-026 MUST be no link.

#### Scenario: a credit of two
- **GIVEN** the credit of Paradoxx is printed "SLAM & Nato"
- **WHEN** a visitor presses "SLAM" on its page
- **THEN** MAX's page opens
- **AND** "Nato" beside it leads to Nato's

### Requirement: ARTIST-009 The pages are whole in the first response
The first response of both lists and of every artist's page MUST carry all that the page says for its address, with
its links, and for a signed-in player their own numbers, as a song's page does (see SONGPAGE-009).

#### Scenario: a reader that runs no script
- **GIVEN** Dreamcatcher made 9 songs, 8 of them on Phoenix 2, the mix in view
- **WHEN** a reader that runs no script requests `/Artists/dreamcatcher`
- **THEN** the answer holds the name and a link to each of the 8 songs' pages
