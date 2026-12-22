---
prefix: CHANNEL
claims:
  api: [GET api/v2/channels]
---
# Channels - the folder a song sits in on each mix

## Purpose

A song's **channel** is the folder it sits in on a mix's song select: Original, K-Pop, World Music, J-Music, Xross or
R!SE Vol.1. (This is the song's channel; a Discord channel that receives posts is another thing, with its own spec.)
PIU Scores keeps a song's channel per mix, because the set of channels a mix offers changes - Phoenix 2 folded J-Music
into World Music, so one song can read J-Music on Phoenix and World Music on Phoenix 2, and R!SE Vol.1 is Phoenix 2's
alone: the songs from RISE that a linked Steam account opens on the arcade. This spec says which channels exist and how
they are named, what a song's channel on a mix is and when it is unknown, how the maintainer gives a new song its
channel, and where players and tools meet it: the Channel filter and fact on the chart pages, the export, the
randomizer's Channels row, and the API's `GET api/v2/channels`, `channel` fields and `channel` filter. How the API reads
a list parameter and answers a conditional request, how a draw picks charts (see DRAWSET-009), and the rest of the chart
search (see CHARTS-006), the export and the Bulk Add Charts page (see BULKADD-002) have their own specs.

## Requirements

### Requirement: CHANNEL-001 Six channels, in the game's order
There MUST be exactly the six channels in the table, and the Channel filter on `/Charts`, the randomizer's Channels
row and `GET api/v2/channels` MUST list them in the table's order, which is the game's own. Each channel MUST have the
token the API and the chart search address take, and the name the site prints; the printed name MUST read as the
table says in every language, Murloc's being its own.

| Order | Token | Name | Murloc |
|---|---|---|---|
| 1 | `Original` | Original | Grorglrgl |
| 2 | `KPop` | K-Pop | Murgl Pop |
| 3 | `WorldMusic` | World Music | Olbrg Mlurg |
| 4 | `JMusic` | J-Music | Ogla Mlurg |
| 5 | `Xross` | Xross | Blorgrl |
| 6 | `RiseVol1` | R!SE Vol.1 | R!SE Glr.1 |

#### Scenario: the names in Korean
- **GIVEN** PlayerOne's saved Language is 한국어
- **WHEN** they open the Channel filter on `/Charts` for Phoenix, whose songs sit in the first five channels
- **THEN** the chips read Original, K-Pop, World Music, J-Music and Xross, in that order, each with its count

### Requirement: CHANNEL-002 A song's channel belongs to one mix, and an unknown channel is absence
A song MUST carry at most one channel on each mix, kept for that mix alone, and every surface MUST show and filter a
chart by its song's channel on the mix it shows the chart in, never by the song's channel on another mix. A song with no
channel kept on a mix MUST read as having no channel there: no fact, no chip and no count anywhere, a `null` `channel`
in the API, and no channel filter matching it. A kept channel MUST be read by its token in any letter case, the spaces
around it ignored, and a kept value that is no token - a printed name such as `K-Pop` among them - MUST read as no
channel rather than fail the mix's catalog.

| Kept for the song on the mix | Reads as |
|---|---|
| `KPop`, `kpop`, `KPOP` | K-Pop |
| `K-Pop`, `Kpop music`, or any other text that is not a token | no channel |
| nothing | no channel |

#### Scenario: the same song on two mixes
- **GIVEN** a song's channel is J-Music on Phoenix and World Music on Phoenix 2
- **WHEN** a tool reads its chart from `GET api/v2/charts/{chartId}` with `mix=Phoenix` and with `mix=Phoenix2`
- **THEN** the first answer's `channel` is `JMusic` and the second's is `WorldMusic`

#### Scenario: a song with no channel on Phoenix 2
- **GIVEN** a song carries K-Pop on Phoenix and no channel on Phoenix 2
- **WHEN** a visitor whose mix in view is Phoenix 2 opens that song's chart page
- **THEN** the page shows no Channel fact

### Requirement: CHANNEL-003 A mix offers the channels its songs sit in
The channels a mix offers MUST be exactly those that at least one of its songs carries on it, in the game's order (see
CHANNEL-001), each with the number of the mix's songs in it - a song counted once however many charts it has, songs
told apart by name in any letter case - and the number of the mix's charts in it. A mix none of whose songs carries a
channel MUST offer none, and every surface that offers channels MUST then offer none: the Channel filter on `/Charts`
and the randomizer's Channels row are not shown, `GET api/v2/channels` answers an empty list, and the API refuses every
`channel` token (see CHANNEL-009).

#### Scenario: Phoenix 2 has no J-Music
- **GIVEN** no Phoenix 2 song carries J-Music, and Phoenix 2's songs carry the other five channels
- **WHEN** a tool calls `GET api/v2/channels?mix=Phoenix2`
- **THEN** the list holds Original, KPop, WorldMusic, Xross and RiseVol1, in that order, and no JMusic

#### Scenario: two charts of one song
- **GIVEN** the only K-Pop song on Phoenix has two charts there
- **WHEN** a tool calls `GET api/v2/channels?mix=Phoenix`
- **THEN** the KPop row's `songCount` is 1 and its `chartCount` is 2

### Requirement: CHANNEL-004 A new Phoenix 2 song gets its channel from the Bulk Add Charts batch
PIU Scores MUST give a song a channel only through the Bulk Add Charts batch on `/Admin/BulkAddCharts`, which MUST
read each song's `channel` field as the table says and, on Confirm, set the song's Phoenix 2 channel right after the
song is created (see BULKADD-011). A song's `channel` MUST NOT block a batch: a missing or unrecognised value MUST be a
warning on that song, which then imports with no channel. Setting a channel a song already has on the mix MUST
replace it rather than add a second.

| `channel` in the batch | The song |
|---|---|
| a token in any letter case, spaces around it ignored: `KPop`, `kpop`, ` WorldMusic ` | carries that channel on Phoenix 2 |
| missing, empty or only spaces | imports with no channel, with the warning `"channel" is missing — the song imports with no channel (one of: Original, KPop, WorldMusic, JMusic, Xross, RiseVol1).` |
| a printed name (`K-Pop`), a number written as text (`"2"`) or any other text | imports with no channel, with the warning `"channel" value '<value>' is not a channel — the song imports with no channel (one of: Original, KPop, WorldMusic, JMusic, Xross, RiseVol1).` |
| a bare number (`2`), not text | the whole song cannot be read (see BULKADD-005) |

#### Scenario: a printed name in the batch
- **GIVEN** the maintainer uploads a batch whose new song names `"channel": "K-Pop"`
- **WHEN** the batch is previewed
- **THEN** the song shows the warning that 'K-Pop' is not a channel, and its Channel reads "—"
- **AND** the batch can still be confirmed

### Requirement: CHANNEL-005 When a new channel shows
A channel the Bulk Add Charts batch sets MUST show on every surface of that mix from the next time the mix's catalog
is read. A channel kept for a song any other way MUST show once the mix's catalog is next built: up to fourteen days
later or after the site restarts, or at once when the maintainer uses Clear Cache (see CATALOG-013).

#### Scenario: a fresh song on the chart list
- **GIVEN** the maintainer confirms a batch whose new song carries `"channel": "Xross"`
- **WHEN** a visitor whose mix in view is Phoenix 2 next opens the Channel filter on `/Charts`
- **THEN** the Xross chip counts that song's charts

### Requirement: CHANNEL-006 `GET api/v2/channels` lists a mix's channels
`GET api/v2/channels` MUST answer the channels the `mix` offers (see CHANNEL-003) as one page (see APICONV-006), its
`data` holding one row per channel in the game's order with the fields below, and an empty `data` for a mix that
offers none. It MUST take the credentials, the required `mix` and the conditional request every v2 catalog read takes
(see APIAUTH-001, APICONV-003, APICONV-011).

| Field | Holds |
|---|---|
| `name` | the token, the value the `channel` parameter takes: `KPop` |
| `displayName` | the printed name, in English: `K-Pop` |
| `sortOrder` | the channel's place in the game's order: 0, 10, 20, 30, 40 or 50 for Original, KPop, WorldMusic, JMusic, Xross and RiseVol1 |
| `songCount` | how many of the mix's songs sit in it |
| `chartCount` | how many of the mix's charts sit in it |

#### Scenario: Phoenix 2's channels
- **GIVEN** Phoenix 2's songs carry Original, K-Pop, World Music, Xross and R!SE Vol.1
- **WHEN** a tool calls `GET api/v2/channels?mix=Phoenix2`
- **THEN** `data` holds five rows whose `sortOrder` values are 0, 10, 20, 40 and 50
- **AND** `limit` and `total` are both 5 and `next` is null

### Requirement: CHANNEL-007 Chart and song rows carry the song's channel on the mix
Every chart row of `GET api/v2/charts`, `GET api/v2/charts/{chartId}` and `GET api/v2/charts/random`, and every song row
of `GET api/v2/songs`, MUST carry `channel`: the token of the song's channel on the mix the request names, or `null`
when the song has none there (see CHANNEL-002).

#### Scenario: a song with no channel on the mix
- **GIVEN** a Phoenix 2 song carries no channel on Phoenix 2
- **WHEN** a tool reads it from `GET api/v2/songs?mix=Phoenix2`
- **THEN** its row's `channel` is `null`

### Requirement: CHANNEL-008 The API's `channel` filter keeps the songs in the channels named
The `channel` parameter of `GET api/v2/charts`, `GET api/v2/charts/skills`, `GET api/v2/charts/random` and
`GET api/v2/songs` MUST be read as a union of tokens the way every v2 list parameter is (see APICONV-009), and MUST keep
only the charts or songs whose song sits on the requested mix in one of the channels named; a song with no channel on
the mix MUST NOT match any `channel`, and leaving `channel` out or empty MUST keep every chart or song, those with no
channel included. On `GET api/v2/charts/random` the draw MUST pick only from charts the filter keeps.

#### Scenario: two channels at once
- **GIVEN** Phoenix 2's charts sit in Original, K-Pop, World Music and Xross, and one song has no channel
- **WHEN** a tool calls `GET api/v2/charts?mix=Phoenix2&channel=KPop,Xross`
- **THEN** the page holds the K-Pop and Xross charts and no chart of the song with no channel

### Requirement: CHANNEL-009 A channel the mix does not offer is refused
A `channel` value that is a token but names a channel the requested mix does not offer (see CHANNEL-003) MUST be
refused with the `invalid-channel` problem APICONV-009 gives it, titled "'<token>' is not a channel of this mix.",
rather than answered with an empty list, and that problem's detail MUST point at `GET api/v2/channels` for the same
mix: "The channels of <mix> are listed by /api/v2/channels?mix=<mix>.". On a mix that offers no channels, every token
MUST be refused this way. A value that is no token at all is refused as APICONV-009 says.

#### Scenario: J-Music on Phoenix 2
- **GIVEN** Phoenix 2 offers no J-Music
- **WHEN** a tool calls `GET api/v2/charts?mix=Phoenix2&channel=JMusic`
- **THEN** the answer is `400` with the problem type `invalid-channel`
- **AND** its detail points at `/api/v2/channels?mix=Phoenix2`

### Requirement: CHANNEL-010 The Channel filter on `/Charts`
The chart search on `/Charts` MUST offer Channel among its More filters only while the mix in view offers channels (see
CHANNEL-003, CHARTS-006). The Channel filter MUST show one chip per channel in the game's order, labelled with its name
and, once the counts have loaded, the number of charts in that channel in brackets - counted under every other filter in
force but not the channel picks (see CHARTS-007) - and from then on MUST hide a chip whose count is 0 unless it is
picked. Picking chips MUST keep only the charts whose song sits on the mix in one of the picked channels, a song with no
channel never among them; picking none MUST keep every chart. Each pick MUST show as its own applied-filter chip, and
Clear all MUST drop the picks with the other filters.

#### Scenario: picking K-Pop
- **GIVEN** a visitor's mix in view is Phoenix 2, and 219 of the charts in view are K-Pop
- **WHEN** they pick the "K-Pop (219)" chip
- **THEN** the list holds those 219 charts
- **AND** a "K-Pop" chip shows among the applied filters

### Requirement: CHANNEL-011 The chart search's address carries the channel picks
The `/Charts` address MUST carry the Channel picks as `Channel=`, the tokens joined by commas in the order they were
picked, and opening an address that carries `Channel=` MUST apply the picks, show the Channel filter where the mix in
view offers channels, and read the value as the table says. The CSV export (`Charts/Export.csv`) MUST read `Channel=`
the same way.

| A value in `Channel=` | Read as |
|---|---|
| a token in any letter case, spaces around it ignored: `KPop`, `kpop` | that channel |
| a number from 0 to 4 | the channel at that place in the game's order: `2` is World Music |
| any other number | a pick no chart matches |
| a printed name (`K-Pop`) or any other text | ignored |
| the same channel twice | one pick |

#### Scenario: a shared link
- **GIVEN** PlayerTwo copies a `/Charts?Channel=KPop,Xross` address
- **WHEN** a visitor whose mix in view is Phoenix opens it
- **THEN** the list holds only Phoenix's K-Pop and Xross charts
- **AND** K-Pop and Xross show as applied filters

### Requirement: CHANNEL-012 The export's `Channel` column
The CSV export MUST offer a `Channel` column on every mix, which MUST hold the song's channel on the exported mix by its
English printed name (`K-Pop`, `World Music`) whatever the page's language, and MUST be blank for a song with no channel
there.

#### Scenario: a Murloc visitor exports
- **GIVEN** a visitor's language is Murloc, and their export includes the `Channel` column
- **WHEN** a K-Pop chart is exported
- **THEN** its `Channel` cell reads K-Pop

### Requirement: CHANNEL-013 The chart page and the chart details dialog name the channel
The chart page MUST show a Channel fact, the song's channel by name, on the mix it shows the chart in (see CPAGE-010),
and the chart details dialog MUST name it on its identity line (see DETAILS-004) and, on its `Chart Stats` tab, in a
Channel row whose chip opens `/Charts?Channel=<token>`, which shows the mix in view. None of them MUST show anything
for a song with no channel on that mix.

#### Scenario: following the chip
- **GIVEN** a chart's song sits in World Music on the mix the dialog shows
- **WHEN** a visitor opens the dialog's `Chart Stats` tab and follows the Channel chip
- **THEN** `/Charts?Channel=WorldMusic` opens with World Music picked

### Requirement: CHANNEL-014 The randomizer's Channels row
The randomizer's settings panel MUST show a Channels row only while its mix offers channels (see CHANNEL-003), with one
chip per channel the mix offers in the game's order and the buttons All, which picks every one, and Clear, which picks
none. A draw with no channel picked MUST leave every chart the other settings allow in the draw, those whose song has no
channel included; a draw with picks MUST draw only from charts whose song sits on the mix in a picked channel. Changing
the panel's Mix clears the picks (see DRAWSET-002). The row's hint MUST read as the table says.

| Picks | Hint |
|---|---|
| none | "Nothing picked draws from every channel." |
| every channel the mix offers | "Every channel picked; the same as nothing picked." |
| some | "Draws from {0} only.", `{0}` the picked names in the game's order, joined by commas |

#### Scenario: a K-Pop night
- **GIVEN** PlayerThree's randomizer panel is on Phoenix 2 with K-Pop and Xross picked
- **WHEN** they draw charts
- **THEN** every chart drawn is a K-Pop or Xross song's
- **AND** the hint reads "Draws from K-Pop, Xross only."

### Requirement: CHANNEL-015 R!SE Vol.1 needs a linked RISE account
A chart whose song sits in R!SE Vol.1 on the mix, a single as much as a double, MUST be read as one that needs a linked
RISE account. A signed-in player MUST count as linked as the first table says; a visitor who is not signed in counts as
neither, and MUST be shown every chart. For a player who does not count as linked, the surfaces in the second table MUST
leave such charts out as the requirement named there says, and never, for want of the link, one they have a score on.
Everywhere else MUST list, count and draw them for everyone alike: a folder's size, completion, lamps and level, every
tier, PUMBILITY and its peers, Hardmode, similar charts, the weekly and daily draws, the chart list and every address.

| The player's "RISE linked" switch (see ACCOUNT-018) | They count as linked |
|---|---|
| turned on by them | always |
| turned off by them | never |
| never touched | when they have a score, broken or not, on a double that needs the link |

| Surface | Says how |
|---|---|
| `/TierLists` and its folder pages, and the picture of them (see DLIMG-013) | TIERS-027 |
| Suggested Charts, and `/piu suggest` | SUGGEST-027 |

#### Scenario: a single proves nothing
- **GIVEN** PlayerFour has never touched their "RISE linked" switch, and their one score on an R!SE Vol.1 song is a pass on Skybound S18
- **WHEN** they open a Phoenix 2 tier list
- **THEN** they do not count as linked
- **AND** Skybound S18 is still listed in its own folder

#### Scenario: a double does
- **GIVEN** PlayerFive has never touched their "RISE linked" switch
- **WHEN** a broken run of theirs on Skybound D20 is recorded on Phoenix 2
- **THEN** they count as linked
