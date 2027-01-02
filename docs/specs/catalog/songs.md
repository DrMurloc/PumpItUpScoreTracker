---
prefix: SONGPAGE
claims:
  routes: [/Songs, "/Songs/{song}"]
---
# Songs - the list of songs, and a page for each

## Purpose

`/Songs` lists the songs of the mix in view, or of every mix, each with its charts. Every song Pump It Up ever had has
a page of its own, `/Songs/{song}`, with every chart it had on any mix, how their levels went, what happened to it
from mix to mix, and a player's own scores in it. Anyone can read both, and so can a search engine: they're whole in
the first response. How the list is searched and filtered is the chart list's (see CHLIST-001), what the cards and the
drawing look like is the component library's (see MIXKIT-002, MIXKIT-003), and the pages' heads are in the SEO spec
(see SEO-018, SEO-020). A chart's own page is another (see CPAGE-001).

## Requirements

### Requirement: SONGPAGE-001 The list has a card for each song, with the charts that fit
`/Songs` MUST list, for anyone, every song that has a chart that fits what's asked, each once, as the card of
MIXKIT-003, 24 to a page. It MUST be searched, filtered, kept in its address and shown over several mixes as `/Charts`
is (see CHLIST-002, CHLIST-003, CHLIST-007, CHLIST-010, CHLIST-011, CHLIST-015, CHLIST-019, CHLIST-023), and MUST be
in the first response as the chart list is (see CHLIST-009), but for what the first table says. A press on a card MUST
open the song's page, and one on a bubble the chart's details (see DETAILS-001).

| What | On `/Songs` |
|---|---|
| the search | finds a song by its names and its artists, never by who made the steps |
| the quick filters | aren't there; one that was on stands among the filter's other conditions (see CHLIST-018) |
| the numbers | count songs, a song once however many of its charts fit: over each mix of the bar, in the filter drawer and on its button. The suggestions while a filter is written go on counting charts |
| the look | is remembered by itself, as `Density__Songs` |
| the sorts | are those of the next table, and the first of them opens the list, on every mix and with "You" on too |

| Sort | First | Goes by |
|---|---|---|
| Name | A to Z | the song's name |
| First mix | newest | when it first came out |
| Mixes it was on | most | on how many mixes it has been |
| Charts found | most | how many of its charts fit |
| BPM | fastest | its fastest speed |
| Length | longest | how long it runs |

#### Scenario: a song with two charts that fit
- **GIVEN** 1948 has S21 and S24 among its charts on Phoenix 2, the mix in view, and no other single from S20 to S24
- **WHEN** a visitor asks `/Songs` for `level between S20-S24`
- **THEN** 1948 is listed once, with S21 and S24 on its card

#### Scenario: songs that are gone
- **GIVEN** three songs of older mixes have "adios" in their name
- **WHEN** a visitor opens `/Songs?Mixes=All&Text=adios`
- **THEN** the three are listed: Everglow's Adios, Eun Ji Won's, and its full song

### Requirement: SONGPAGE-002 Every song has one address, two of one name as well
Every song that has been on a mix MUST have a page at `/Songs/{song}`, its name written the way a chart's address
writes it (see CPAGE-002). Where two songs would share an address, each MUST have its artist behind the name, behind
that the mix it came out on where the artist is the same, and a `-2` for the one with fewer charts where even the mix
is. The address they would have shared MUST be a page that says so and offers each of them with its artist, its mixes
and its charts, and each of their pages MUST lead to the other. An address no song has MUST answer as PAGE-012 says.

| The song | Its address |
|---|---|
| Good Night | `/Songs/good-night` |
| Step by KARA, and STEP by SID-Sound | `/Songs/step-kara`, `/Songs/step-sid-sound` |
| Baroque Virus - FULL SONG -, by Zircon on XX, and by Zircon on Infinity | `/Songs/baroque-virus-full-song-zircon-xx`, `/Songs/baroque-virus-full-song-zircon-infinity` |
| PICK ME by PRODUCE 101, twice on Prime 2, with 12 charts and with 9 | `/Songs/pick-me-produce-101-prime-2`, `/Songs/pick-me-produce-101-prime-2-2` |

#### Scenario: one name, two songs
- **GIVEN** KARA's Step was on Fiesta 2 and Prime, and SID-Sound's STEP has been on every mix since Prime 2
- **WHEN** somebody opens `/Songs/step`
- **THEN** the page reads "Two songs have this name." and leads to both

#### Scenario: a song that isn't there
- **GIVEN** no song is called that
- **WHEN** somebody opens `/Songs/no-such-song`
- **THEN** the answer is not found, and reads "Nothing at this address", with a way to all songs

### Requirement: SONGPAGE-003 What a song's page says first
Over everything else the page MUST say what the table does, each where it's known (see SONGPAGE-007).

| What | Says |
|---|---|
| the song | its jacket, its name as the page's one top heading, and who made it, each person a link (see ARTIST-008) |
| its facts | its BPM, its length, how many charts it has had on how many mixes, since which year, or from which to which where the mix in view doesn't have it, its channel on the mix in view or else on its last (see CHANNEL-002), and which cut it is unless it's the arcade's |
| one sentence | the rarest thing that's true of it, counted over every song: how many mixes, how many charts, how long it was away, how often a level changed, how fast or slow it is. Where nothing about it is rare there's none |
| other cuts | the short cut, the full song or the arcade cut of the same song, each a link, four at most |
| another song of its name | a link to it (see SONGPAGE-002) |

#### Scenario: the longest lived
- **GIVEN** Extravaganza has been on 28 mixes, and no other song on more
- **WHEN** a visitor opens `/Songs/extravaganza`
- **THEN** it reads "No song has been on more mixes."

#### Scenario: a long way back
- **GIVEN** Storm was on Fiesta 2 in 2012 and on nothing of the main line until Phoenix in 2023, and five songs were away for longer
- **WHEN** a visitor opens its page
- **THEN** it reads "It was away for 11 years, and only 5 songs were away for longer."

### Requirement: SONGPAGE-004 Every chart it ever had stands in one drawing
Under "Its charts through the mixes" the page MUST show every chart the song had on any mix, as MIXKIT-002 draws them,
with a signed-in player's own bests on every mix in it. A press on a chart MUST open its details (see DETAILS-001) on
the mix in view, or else on the newest that had it, with the song's other charts as Previous and Next (see
DETAILS-023), and opened in a new tab it MUST lead to the chart's page (see CPAGE-001). "In the chart list" MUST list
the same charts on All Mixes (see CHLIST-019), and MUST NOT be offered where another song has the same name and the
same artist, since no filter tells the two apart.

#### Scenario: your own history
- **GIVEN** PlayerOne passed Good Night S20 with an SS on XX, and with 971,204 on Phoenix 2
- **WHEN** they open `/Songs/good-night`
- **THEN** the row of S20 has the SS at XX and their score at Phoenix 2

#### Scenario: a chart that's gone
- **GIVEN** Good Night DP3 was on Prime 2 and XX alone, and Phoenix 2 is the mix in view
- **WHEN** a visitor presses its row
- **THEN** its details open on XX

#### Scenario: two songs no filter can tell apart
- **GIVEN** two songs are called PICK ME, both by PRODUCE 101
- **WHEN** a visitor opens the page of either
- **THEN** it doesn't offer "In the chart list"

### Requirement: SONGPAGE-005 What happened to it, mix by mix
A song that has been on more than one mix MUST have "What happened to it": a line for each mix on which something did,
from the oldest on, with its year, the charts in question and the word of the table. Mixes in a row on which nothing
happened MUST share a line, "No change", and so MUST those that didn't have it, "Not there". From The Prex 3 to Exceed
the scale changed (see MIXKIT-005), so a chart's first level since then is a "New scale" beside the one it had before,
never up or down, also where the chart wasn't on Exceed itself and where the number stayed the same.

| Word | The charts |
|---|---|
| "Arrives with", then "New" | came out on that mix, with the song or after it |
| "Uprated", "Downrated" | have another level than on the last mix of the main line that had them, with the level before |
| "Re-rated" | the same on the mixes before Exceed |
| "New scale" | were on a mix from before Exceed last, with the level they had there |
| "Back", or "Back after a break" when the song was away in between | were missing on the last mix of the main line that had the song. One that was away only as long as its song isn't named |
| "Joins" | were only on a mix beside the main line before |
| "Gone" | aren't there anymore |

#### Scenario: Storm
- **GIVEN** Storm S2 was an S2 on Zero and an S3 on Fiesta 2, was on none of Prime, Prime 2 and XX, and is an S2 on Phoenix
- **WHEN** a visitor reads what happened to Storm
- **THEN** Prime, Prime 2 and XX share a line that says "Not there"
- **AND** Phoenix's says "Downrated" with S2, from 3, and not that S2 is back, since it was gone only with its song

#### Scenario: gone before its song was
- **GIVEN** My Friend DP6 was on NX and not on NX2, and the song was on nothing from NXA until Fiesta, which has DP6
- **WHEN** a visitor reads what happened to My Friend
- **THEN** Fiesta's line says "Back after a break" with DP6

#### Scenario: a chart that skipped Exceed
- **GIVEN** Extravaganza D9 was a Double 7 on 3rd O.B.G, and on nothing again until Zero, where it is a D9
- **WHEN** a visitor reads what happened to Extravaganza
- **THEN** Zero's line says "New scale" with D9, "was Double 7", and not "Uprated"

### Requirement: SONGPAGE-006 From one song to the next
At its foot the page MUST have a row of songs for each artist behind it, "More by {artist}", those on the most mixes
first, and one of the songs that came out with the same update, "Came with {mix} {update}" (see VERSION-011), with its
day; ten songs in each, with a way from the first to the artist's page (see ARTIST-003). A song whose artist has no
other MUST say so in a sentence in place of the row.

#### Scenario: Good Night
- **GIVEN** Dreamcatcher made 9 songs, and Good Night came out with Prime 2's 1.04.0 and four others
- **WHEN** a visitor reads to the end of `/Songs/good-night`
- **THEN** "More by Dreamcatcher" has the other 8, and "Came with Prime 2 v1.04.0" the four

#### Scenario: the only one
- **GIVEN** 4NT is the only song by PODA
- **WHEN** a visitor opens its page
- **THEN** it reads "This is the only song by PODA in the catalog."

### Requirement: SONGPAGE-007 What nobody knows is said once, or left out
What isn't known of a song or a chart MUST read as the table says, and MUST NOT read 0.

| Nobody knows | The page says |
|---|---|
| the song's BPM | "BPM unknown" |
| its length, its channel | nothing |
| who made it | "Artist unknown" |
| who made the steps | nothing, and "Nobody credited" on the page of a song with one chart |
| the name of a level from before Exceed | the type and the number, "Double 6" (see MIXKIT-005) |

#### Scenario: a song from Rise
- **GIVEN** the catalog has neither a BPM nor a length for Aleph-0, by LeaF
- **WHEN** a visitor opens its page
- **THEN** it reads "BPM unknown", and nothing of a length

### Requirement: SONGPAGE-008 A song with one chart is that chart's page
The page of a song that has only ever had one chart MUST have that chart's difficulty beside its name, who made its
steps, the mix and the update it was last on, its number of notes and the player's best on it, and one button that
opens its details: "Watch it", or "Open the chart" where it has no video. There MUST be no drawing.

#### Scenario: Pro POP Mix
- **GIVEN** the only chart of Pro POP Mix is an S17 with a video, last on Prime 2 in 2016
- **WHEN** a visitor with Phoenix 2 in view opens its page
- **THEN** S17 stands beside its name, with "Last on Prime 2, in 2016." and "Watch it"

### Requirement: SONGPAGE-009 The whole page is in the first response
The first response MUST carry the whole page: all it says, each level a chart had with the mix it had it on (see
MIXKIT-001), its links and its jacket, and for a signed-in player their own bests, so that nothing in it waits for a
script or for the live connection. It MUST be the same for every reader but for their own bests and what it says of
the mix in view. A response that has somebody's bests in it MUST NOT be kept for anybody else.

#### Scenario: a reader that runs no script
- **GIVEN** Passacaglia has had 26 charts, by SynthWulf
- **WHEN** a reader that runs no script requests `/Songs/passacaglia`
- **THEN** the answer holds the name, "SynthWulf", and a link to the page of each of the 26 charts

#### Scenario: your scores at once
- **GIVEN** PlayerOne is signed in, and their live connection never comes up
- **WHEN** they open `/Songs/good-night`
- **THEN** their bests stand in the drawing

### Requirement: SONGPAGE-010 A stranger reads what the site is for
For somebody who isn't signed in, a song's page MUST have one part that says their scores could stand here, that PIU
Scores brings them over from their PIUGAME account, and how many players keep theirs on the song's most played chart,
from five players on. "Sign in" there MUST bring them back to the song (see SIGNIN-008). A signed-in player MUST NOT
see it.

#### Scenario: from a search engine
- **GIVEN** 312 players have a score on Good Night S20, its most played chart
- **WHEN** a visitor who isn't signed in opens `/Songs/good-night`
- **THEN** it reads "Do you play it? These gaps are for your scores" and "312 players keep their S20 here."
