---
prefix: SEO
claims:
  api: [GET sitemap.xml]
---
# SEO - the head every page serves, the sitemap and robots.txt

## Purpose

Search engines, link previews (a link pasted into Discord, for one) and other readers that run no scripts see only
what a page's first response carries. This spec says what that head holds on every page but a recap (see DECK-016,
DECK-026) - its title, description, preview tags, canonical address and structured data - which text is kept out of
search snippets, which pages `sitemap.xml` lists, and what `robots.txt` asks crawlers to leave alone. The examples
below write the site's public address as `https://example.com`. What a page shows its reader is in that page's own
spec; what search engines and preview services do with the head is theirs and is not described here.

## Requirements

### Requirement: SEO-001 Every page's first response carries a head
Every page the app shell serves MUST carry a head in its first response. A route of SEO-004 MUST carry the tags
below; any other route, and a route of SEO-004 in one of its fallback cases, MUST carry only the title "PIU Scores",
written in the page's language (see LANG-002), with no description and no preview tags. Every language MUST share
each page's one address: no head names another address for the page in another language. When what a head of its
own is built from cannot be read, the page MUST fail as PAGE-013 describes rather than fall back to the bare title.

| Tag | Value |
|---|---|
| document title | the route's title followed by " \| PIU Scores", the suffix the same in every language |
| `description` | the route's description |
| `og:site_name` | PIU Scores, in every language |
| `og:title` | the route's title, without the suffix |
| `og:description` | the route's description |
| `og:type` | website |

#### Scenario: a chart page
- **GIVEN** Conflict S20 is in Phoenix's catalog and a crawler's mix in view is Phoenix
- **WHEN** the crawler requests the chart's page
- **THEN** the document title is "Conflict S20 | PIU Scores"
- **AND** `og:title` is "Conflict S20" and `og:site_name` is "PIU Scores"

#### Scenario: a page with no head of its own
- **GIVEN** a crawler's request is answered in English
- **WHEN** the crawler requests `/Rivals`
- **THEN** the document title is "PIU Scores"
- **AND** the response carries no description and no preview tags

### Requirement: SEO-002 What a page sets once its live connection is up stays out of the first response
A title, description or preview tag a page sets for itself once its live connection is up MUST NOT be part of its
first response, so a reader that runs no scripts MUST see only the head of SEO-001.

#### Scenario: a page that names itself later
- **GIVEN** `/Titles` sets its own title, "Titles", once its live connection is up
- **AND** a crawler's request is answered in English
- **WHEN** the crawler requests `/Titles`
- **THEN** the document title is "PIU Scores"
- **AND** "Titles" is not a title anywhere in the head

### Requirement: SEO-003 A head of its own names its canonical address, and its preview image where it has one
Every head of its own MUST carry its canonical address (see SEO-004) as both `<link rel="canonical">` and `og:url`, a
full address on the site's public address whatever address the request came in on. Where SEO-004 gives a route a
preview image, the head MUST carry the image's own address as `og:image`, with `og:image:alt` "{name} jacket art" -
the song's name on a chart page and a song's page, the route's title otherwise, " jacket art" the same in every
language - and `twitter:card` `summary_large_image`; a head without a preview image MUST carry none of those three
tags.

#### Scenario: a chart's jacket
- **GIVEN** the chart page of Conflict S20
- **WHEN** a crawler requests it
- **THEN** `og:image` is the song's jacket and `og:image:alt` is "Conflict jacket art"
- **AND** `twitter:card` is `summary_large_image`

#### Scenario: a calculator has no preview image
- **GIVEN** the PUMBILITY Calculator's Phoenix 2 page
- **WHEN** a crawler requests `/PumbilityCalculator/phoenix-2`
- **THEN** its canonical address and `og:url` are `https://example.com/PumbilityCalculator/phoenix-2`
- **AND** it carries no `og:image`, `og:image:alt` or `twitter:card`

### Requirement: SEO-004 The routes that carry a head of their own
The routes in the first table MUST carry a head of their own, chosen from the address's path alone, in any letter
case - a query string never changes it - with the title, preview image and canonical address the table gives, the
canonical address written as the table gives it whatever the letter case or query string of the request. Each route
MUST fall back to the bare head of SEO-001 in the cases of the second table.

| Route | Title and description | Preview image | Canonical address |
|---|---|---|---|
| `/Charts/{mix}/{song}/{difficulty}` | SEO-005, SEO-006 | the song's jacket | the chart's canonical address (see CPAGE-001) |
| `/Charts` | SEO-018 | none | `/Charts` |
| `/Songs` | SEO-018 | none | `/Songs` |
| `/Artists`, `/StepArtists` | SEO-018 | none | the route itself |
| `/Artists/{artist}`, `/StepArtists/{artist}` | SEO-021 | none | `/Artists/{artist}`, `/StepArtists/{artist}` |
| `/Songs/{song}` | SEO-020 | the song's jacket, and none where two songs share the address | `/Songs/{song}` |
| `/TierLists`, `/TierLists/{folder}/{level}` | SEO-017 | none | `/TierLists`, `/TierLists/{Single\|Double\|CoOp}/{level}` |
| `/Mixes` | SEO-018 | none | `/Mixes` |
| `/Mixes/{mix}`, `/Mixes/{mix}/{version}` | SEO-022 | none | `/Mixes/{mix}`, `/Mixes/{mix}/{version}` |
| `/PumbilityCalculator`, `/PumbilityCalculator/{mix}` | SEO-008 | none | `/PumbilityCalculator/{mix}` |
| `/PhoenixCalculator`, `/PhoenixCalculator/{mix}` | SEO-008 | none | `/PhoenixCalculator/{mix}` |
| `/MarchOfMurlocs`, `/MarchOfMurlocs/{season id}` | SEO-009 | none | SEO-009 |
| `/MarchOfMurlocs/Rules` | SEO-009 | none | `/MarchOfMurlocs/Rules` |
| `/WeeklyCharts` | see WEEKPAGE-003 | see DAILY-015 | `/WeeklyCharts` |
| the routes of SEO-019 | SEO-019 | none | the route itself |

| Route | Falls back to the bare head when |
|---|---|
| a chart page | the path has one, two or more than three segments after `/Charts`, or the three name no chart on the mix they name |
| a song's or an artist's page | the path has more than one segment after the list's address, or it names no song or nobody |
| either tier list route | the first response carries no list for a visitor who is not signed in (see TIERS-028) |
| a mix's or an update's page | the path has more than two segments after `/Mixes`, or it names no mix, or no update of the mix |
| either calculator | the path has more than one segment after the calculator's route, or the slug names no mix the calculator serves |
| a March of Murlocs season | what follows `/MarchOfMurlocs/` is not an id, or is an id no season has; or there is no season for the bare route to show |
| `/WeeklyCharts`, `/MarchOfMurlocs`, `/MarchOfMurlocs/Rules`, the routes of SEO-019 | the path ends in a slash |

#### Scenario: a calculator for a mix without a formula
- **GIVEN** XX has no PUMBILITY formula
- **WHEN** a crawler requests `/PumbilityCalculator/xx`
- **THEN** the response carries the bare title and no description

#### Scenario: an address in another letter case, with a query
- **GIVEN** the PUMBILITY Calculator's Phoenix 2 page
- **WHEN** a crawler requests `/pumbilitycalculator/PHOENIX-2?ref=forum`
- **THEN** the canonical address is `https://example.com/PumbilityCalculator/phoenix-2`

### Requirement: SEO-005 A chart page's head names the chart on the mix in view
A chart page's head MUST name the chart by its song's name and its difficulty in shorthand (see CATALOG-006), as in
"Iolite Sky D21" and "Conflict S20", read from the copy of the chart the page shows (see CPAGE-006): the one on the
visitor's mix in view (see CURMIX-005) when that mix carries it (see CATALOG-004), and otherwise the one on the mix its
address names. Its preview image MUST be the song's jacket, and its canonical address MUST be the chart's canonical
address (see CPAGE-001) whichever copy the head was read from.

#### Scenario: a rerated chart seen from Phoenix 2
- **GIVEN** Iolite Sky's double is D20 on Phoenix and D21 on Phoenix 2, and a visitor's mix in view is Phoenix 2
- **WHEN** that visitor's request for the chart's page is answered
- **THEN** the head's title is "Iolite Sky D21"
- **AND** its canonical address is the one a Phoenix visitor is given

#### Scenario: a mix in view that does not carry the chart
- **GIVEN** a chart is carried only by Phoenix, at D20, and Phoenix 2, at D21
- **AND** a visitor's mix in view is XX
- **WHEN** that visitor's request for the chart's page is answered
- **THEN** the head names the chart at D20, read from Phoenix, the mix its address names

#### Scenario: a chart only older mixes carry
- **GIVEN** Mr. Fire Fighter's single is S6 on Zero, the mix it debuted on, and S7 on the newest mix that carries it
- **AND** a visitor's mix in view is Phoenix 2, which does not carry it
- **WHEN** that visitor's request for `/Charts/zero/mr-fire-fighter/s6` is answered
- **THEN** the head's title is "Mr. Fire Fighter S6", as the page's heading reads

### Requirement: SEO-006 A chart page's description leads with the chart's numbers
A chart page's description MUST be the parts below, in this order, a space between them, written in English in every
language, for the copy of the chart the page shows (see SEO-005): its BPM and note count written as the fact tiles write them
(see CPAGE-010), its pass rate written as CSTATS-001 writes it, its count of tracked scores grouped in thousands the way
the page's language writes numbers (see LANG-010), and its rerate read against the chart's level on the mix just before
that one among the mixes that carry the chart, in the order of its levels across mixes (see CSTATS-016).

| Part | Text | When |
|---|---|---|
| 1 | those of "{bpm} BPM", "{n} notes" and "{p}% pass rate over {s} scores" the chart has, in that order, a comma and a space between them and a full stop at the end; "score" when {s} is 1 | the song has a BPM, the chart's note count is above 0, or the chart has at least one tracked score on the mix |
| 2 | "Rerated from {type}{level} in {mix}." - the chart's type letters, its level on that earlier mix, and that mix | the chart's level differs from its level on the mix just before |
| 3 | "Difficulty, stats and leaderboard for {song} {difficulty} by {artist}." | always, {difficulty} as SEO-005 writes it |

#### Scenario: a chart that moved twice
- **GIVEN** a chart is D19 on XX, D21 on Phoenix and D22 on Phoenix 2, no other mix carries it, and on Phoenix 2 it has 1,204 tracked scores and a 71% pass rate
- **AND** its song runs at 160 BPM and it has 924 notes on Phoenix 2
- **AND** a visitor's mix in view is Phoenix 2 and their page is in English
- **WHEN** that visitor's request for the chart's page is answered
- **THEN** the description opens "160 BPM, 924 notes, 71% pass rate over 1,204 scores. Rerated from D21 in Phoenix."
- **AND** it does not name D19

#### Scenario: a chart Rise Arcade carries at Phoenix 2's level
- **GIVEN** a chart is D20 on Phoenix and D21 on both Rise Arcade and Phoenix 2, and Rise does not carry it
- **AND** a visitor's mix in view is Phoenix 2
- **WHEN** that visitor's request for the chart's page is answered
- **THEN** the description names no rerate

#### Scenario: a chart nobody has scored
- **GIVEN** a chart that has held its level on every mix, with a BPM of 140, no note count and no tracked scores
- **WHEN** a crawler requests its page
- **THEN** the description is "140 BPM." followed straight by the closing sentence

### Requirement: SEO-008 Each calculator has one head per mix
The PUMBILITY Calculator and the Phoenix Score Calculator MUST each carry one head per mix they serve, Phoenix 2 and
Phoenix, titled "PUMBILITY Calculator — {mix}" and "Phoenix Score Calculator — {mix}" and described as the table says
(the formulas and floors it quotes: see PMBCALC-001, PSCALC-001, PSCALC-002), in the page's language, with that mix's
page `/PumbilityCalculator/{mix}` or `/PhoenixCalculator/{mix}` as the canonical address. The bare route MUST carry
the head of the visitor's mix in view when it is one of the two, and Phoenix 2's otherwise.

| Page | Mix | Description |
|---|---|---|
| PUMBILITY Calculator | Phoenix 2 | "The Pump It Up Phoenix 2 PUMBILITY formula: Base(level) × (grade + plate), Base = 130 + 5 × level, singles priced one level up. Every grade multiplier and plate bonus, what any level and grade is worth, and how much scoring buys against passing." |
| PUMBILITY Calculator | Phoenix | "The Pump It Up Phoenix PUMBILITY formula: Base(level) × grade, Base = 100 + 5 × (level − 10) × (level − 9), plates ×1.0. Every grade multiplier, what any level and grade was worth, and how much scoring bought against passing." |
| Phoenix Score Calculator | Phoenix 2 | "The Pump It Up Phoenix 2 score formula and letter grades: judgement-weighted accuracy out of 1,000,000, floors A 800k · A+ 900k · AA 920k · AA+ 940k, what each judgement costs, and what real scores look like at every level." |
| Phoenix Score Calculator | Phoenix | "The Pump It Up Phoenix score formula and letter grades: judgement-weighted accuracy out of 1,000,000, floors A 750k · A+ 825k · AA 900k · AA+ 925k, what each judgement costs, and what real scores look like at every level." |

#### Scenario: an XX visitor on the bare route
- **GIVEN** a visitor's mix in view is XX and their page is in English
- **WHEN** that visitor's request for `/PhoenixCalculator` is answered
- **THEN** the title is "Phoenix Score Calculator — Phoenix 2"
- **AND** the canonical address is `https://example.com/PhoenixCalculator/phoenix-2`

### Requirement: SEO-009 March of Murlocs names its season
A March of Murlocs season head MUST be titled "March of Murlocs · {season}", its "March of Murlocs · " the same in
every language, for the season the bare `/MarchOfMurlocs` shows and for the season the id names otherwise, and
described "The quarterly Pump It Up stamina ladder: 1 hour 45 minutes to bank as many points as you can. {n} sessions
on the {season} boards." in the page's language, {n} counting the season's published sessions on the boards of the mix
the season page shows (see MOM-001). Its canonical address MUST be `/MarchOfMurlocs` while the season is live, even
when the id names it, and `/MarchOfMurlocs/{season id}` otherwise.
`/MarchOfMurlocs/Rules` MUST be titled "March of Murlocs · How March of Murlocs works" and described "One session of 1
hour 45 minutes. Play as many charts as you can and bank points for how hard each one is and how well you played it.
The board ranks sessions, so every attempt is its own shot.", its "How March of Murlocs works" and its description in
the page's language. Which season is live, and which season the bare route shows, are not described here (see
MOM-014).

#### Scenario: the live season by its id
- **GIVEN** the live season is Winter 2099, with 12 published sessions on its Phoenix boards
- **AND** a visitor's mix in view is Phoenix and their page is in English
- **WHEN** that visitor requests `/MarchOfMurlocs/{Winter 2099's id}`
- **THEN** the title is "March of Murlocs · Winter 2099"
- **AND** the description ends "12 sessions on the Winter 2099 boards."
- **AND** the canonical address is `https://example.com/MarchOfMurlocs`

#### Scenario: an ended season that only Phoenix played
- **GIVEN** Winter 2025 has ended with 16 published sessions, all on Phoenix boards, and has no Phoenix 2 board
- **WHEN** a search engine, which has never picked a mix, requests `/MarchOfMurlocs/{Winter 2025's id}`
- **THEN** the description ends "16 sessions on the Winter 2025 boards."

### Requirement: SEO-010 Structured data describes what each page is
The head MUST carry structured data for search engines on the routes below, each as one graph in the standard
structured-data vocabulary whose text values are escaped so that no song name can end it early, and MUST carry none in
the head of any other route; `/WeeklyCharts` carries its own in the page itself (see WEEKPAGE-003). Each trail MUST be
two steps: the first as the table gives it, the same in every language, and the second the page's title at its
canonical address. The page of a mix whose songs nobody has MUST carry none.

| Route | Describes it as | First step of its trail |
|---|---|---|
| a chart page | a music recording: the song's name, the description, the canonical address, the jacket, and the artist as a music group | "Charts", `/Charts` |
| a song's page | a music recording: the song's name, the description, the canonical address, the jacket, and each of its artists as a music group; nothing where two songs share the address | "Songs", `/Songs` |
| a song artist's page | a music group: the name, the other names on their credits, the description and the canonical address | "Song Artists", `/Artists` |
| a step artist's page | a person: the same | "Step Artists", `/StepArtists` |
| a mix's page | a dataset by PIU Scores: the title, the description, the canonical address, and the numbers of what changed from the mix before (see MIXPAGE-005), each by its name, about the two mixes as the video games "Pump It Up {mix}" | "Mixes", `/Mixes` |
| an update's page | the video game "Pump It Up {mix}" in that version: the title, the description, the canonical address and the day, where it's known | "Mixes", `/Mixes` |
| PUMBILITY Calculator | a technical article by PIU Scores: the title, the description, the canonical address and the page's two-letter language code, about the mix as the video game "Pump It Up {mix}" | "Tools", `/PumbilityCalculator` |
| Phoenix Score Calculator | the same as the PUMBILITY Calculator | "Tools", `/PhoenixCalculator` |
| `/Welcome`, `/Login` | a website named "PIU Scores" at the site's address | no trail |

#### Scenario: a song name with markup in it
- **GIVEN** a song whose name contains "</script>"
- **WHEN** a crawler reads its chart page
- **THEN** the structured data stays one element and still names the song

### Requirement: SEO-011 The front door is one page at `/Welcome`
`/Welcome` and `/Login` (see WELCOME-001) MUST carry the same head: `/Welcome` as both the canonical address and
`og:url`; the title "PIU Scores — Pump It Up score tracker & tier lists" as both the document title and `og:title`;
the description "PIU Scores keeps your whole Pump It Up history, imported straight from your PIUGAME account, and
turns it into tier lists, rankings, and recommendations tuned to how you actually play." as both `description` and
`og:description`; `og:type` website; `og:site_name` PIU Scores; and no preview image. The title and the description
MUST be in the page's language.

#### Scenario: the sign-in route
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `/Login`
- **THEN** the head's canonical address is `https://example.com/Welcome`

### Requirement: SEO-012 Text that reads badly out of context is kept out of search snippets
The parts below MUST be marked so that search engines leave them out of a result's snippet.

| Page | Kept out |
|---|---|
| every page the app shell serves | the reconnect card (see PAGE-006) |
| a chart page | the fact tiles under the chart's name: BPM, Notes, Scores tracked, Pass rate and the rest |
| `/Welcome`, `/Login` | the sign-in column; on the showcase cards, the sample score rows, the import meter, the highlight line, the PUMBILITY figure with its rarity chip and the title progress; and the sample Discord message |

#### Scenario: a chart page's tiles
- **GIVEN** a chart page showing its tracked scores and pass rate as tiles
- **WHEN** a crawler requests it
- **THEN** the tiles are marked to be left out of snippets
- **AND** the chart's name above them is not

### Requirement: SEO-013 `sitemap.xml` is one standard sitemap
`sitemap.xml` MUST answer anyone, signed in or not, with any request method, as `application/xml; charset=utf-8`
starting with an XML declaration naming UTF-8: one `urlset` in the standard sitemap namespace (version 0.9), every
element in that namespace, holding one `url` per page with only its `loc`, a full address on the site's public
address. It MUST NOT appear in the API's Swagger document, and when what it lists cannot be read, the request MUST
fail as PAGE-013 describes.

#### Scenario: a crawler fetches the sitemap
- **GIVEN** the catalog holds Conflict S20 on Phoenix
- **WHEN** a crawler requests `sitemap.xml`
- **THEN** every element in the document is in the standard sitemap namespace
- **AND** one `loc` is `https://example.com/Charts/phoenix/conflict/s20`

### Requirement: SEO-014 Which pages the sitemap lists
Once made, the sitemap MUST answer everybody for an hour. It MUST list these pages, in this order, and no others, its
chart pages and tier list folders being those the chart catalog serves when it is made (see CATALOG-004, CATALOG-008),
and its mixes in timeline order (see CATALOG-001).

| Order | Pages |
|---|---|
| 1 | `/Welcome` |
| 2 | every chart page of SEO-015 |
| 3 | every song's page (see SONGPAGE-002), but not an address two songs share, by address |
| 4 | every song artist's page, then every step artist's (see ARTIST-003), by address |
| 5 | every mix's page but those of mixes whose songs nobody has, in timeline order, each followed by its updates' (see MIXPAGE-002) |
| 6 | `/Charts`, `/Songs`, `/Artists`, `/StepArtists`, `/Mixes` and `/TierLists` |
| 7 | `/WeeklyCharts` |
| 8 | `/MarchOfMurlocs` and `/MarchOfMurlocs/Rules` |
| 9 | `/MarchOfMurlocs/{season id}` for every season that is not live and has a board on Phoenix, the latest to start first |
| 10 | `/TierLists/Single/{level}` for each of Phoenix 2's Singles folders, lowest level first, then `/TierLists/Double/{level}` for each of its Doubles folders |
| 11 | `/ChartRandomizer` |
| 12 | `/PhoenixCalculator/phoenix-2`, `/PhoenixCalculator/phoenix` |
| 13 | `/PumbilityCalculator/phoenix-2`, `/PumbilityCalculator/phoenix` |
| 14 | `/LifeCalculator` |

#### Scenario: the Rules page
- **GIVEN** the site is running
- **WHEN** a crawler reads `sitemap.xml`
- **THEN** it lists `https://example.com/MarchOfMurlocs/Rules`

#### Scenario: a mix and its updates
- **GIVEN** Phoenix 2 came out with 1.00.0 and has had the updates 1.01.0, 1.02.0 and 1.03.0
- **WHEN** a crawler reads `sitemap.xml`
- **THEN** it lists `https://example.com/Mixes/phoenix-2` and the three under it, `https://example.com/Mixes/phoenix-2/1.03.0` among them
- **AND** it lists no address with 1.00.0, and none under `/MixChanges`

### Requirement: SEO-015 The sitemap lists every chart once, at its canonical address
The sitemap MUST list every chart in Phoenix's catalog at its Phoenix address, and every other chart at the address of
the mix it debuted on when that mix's catalog carries it, each by its song and difficulty slugs rather than its id, so
that each chart is listed once, at its canonical address (see CPAGE-001); a chart that neither Phoenix's catalog nor
its debut mix's carries, a ghost chart (see GHOST-002), and a chart whose address names another one, where two charts of
a mix share a song and a difficulty (see CPAGE-003), MUST NOT be listed.

#### Scenario: a chart Phoenix dropped
- **GIVEN** a chart that debuted on XX, is in XX's catalog and is not in Phoenix's
- **WHEN** a crawler reads `sitemap.xml`
- **THEN** it lists the chart at its `https://example.com/Charts/xx/...` address and at no other

#### Scenario: two charts at one address
- **GIVEN** two charts that debuted on Prime 2 are both Pick Me D16 there, and Phoenix's catalog has neither
- **WHEN** a crawler reads `sitemap.xml`
- **THEN** it lists `https://example.com/Charts/prime-2/pick-me/d16` once

### Requirement: SEO-016 `robots.txt` keeps crawlers off what is not content
`robots.txt` MUST address every crawler (`User-agent: *`), disallow exactly the paths below, each written in the
letter case shown, and point crawlers at `sitemap.xml` on the site's public address.

| Disallowed | What it is |
|---|---|
| `/hangfire` | the job dashboard (see JOBS-006) |
| `/api/` | the API |
| `/Dev/` | development pages |
| `/Admin` | the maintainer's admin pages (see NAV-017) |
| `/Mix/Set` | the link the mix pill offers on every page for each mix (see CURMIX-003) |
| `/Components` | the storybook, whose scores are made up (see STORY-008) |

#### Scenario: a crawler reads robots.txt
- **GIVEN** the site is running
- **WHEN** a crawler requests `robots.txt`
- **THEN** it reads `Sitemap: https://example.com/sitemap.xml`
- **AND** `Disallow: /Mix/Set`

### Requirement: SEO-017 A tier list's head names its folder and its ends
A tier list's head MUST be titled and described as the table says, in the page's language, for the mix in view, the
folder written as CATALOG-009 says and its charts read in the order of TIERS-028. A folder with fewer than six rated
charts MUST carry the description's first sentence alone. A signed-in player's page MUST carry the same head.

| Route | Title | Description |
|---|---|---|
| `/TierLists` | "Tier Lists — {mix}" | "Every level on {mix}, its charts sorted from the easiest to the hardest." |
| `/TierLists/{folder}/{level}` | "{folder} Tier List — {mix}" | "{n} {folder} charts on {mix}, sorted by how hard they are to pass. Easiest: {a}, {b}, {c}. Hardest: {x}, {y}, {z}." - the songs of the first three rated charts, and of the last three, the hardest first |

#### Scenario: a folder's head
- **GIVEN** Phoenix 2's Singles 20 folder holds 210 charts, and a crawler's request is answered in English
- **WHEN** the crawler requests `/tierlists/single/20?TierListType=PG`
- **THEN** the document title is "S20 Tier List — Phoenix 2 | PIU Scores"
- **AND** the description opens "210 S20 charts on Phoenix 2, sorted by how hard they are to pass. Easiest: "
- **AND** the canonical address is `https://example.com/TierLists/Single/20`

### Requirement: SEO-018 A list's head says how much it holds
The head of a list in the table MUST be titled and described as the table says, in the page's language, for the mix in
view and with nothing asked, whatever the address's query.

| Route | Title | Description |
|---|---|---|
| `/Charts` | "Charts on {mix}" | "{n} charts on {mix}, with levels, step artists, BPM and each mix they were on." |
| `/Artists`, `/StepArtists` | "Song Artists on {mix}", "Step Artists on {mix}" | "{n} song artists on {mix}, with their songs and every mix they were on.", "{n} step artists on {mix}, with the charts they made and their levels." |
| `/Mixes` | "Mixes since 1999" | "33 mixes in order, with the songs each one brought, kept and dropped." |
| `/Songs` | "{mix} song list" | "{n} songs on {mix}, with levels, step artists, BPM and each mix they were on." |

#### Scenario: a filtered address
- **GIVEN** a crawler's mix in view is Phoenix 2, which has 4,940 charts, and its request is answered in English
- **WHEN** it requests `/Charts?Filter=level >= S20`
- **THEN** the document title is "Charts on Phoenix 2 | PIU Scores"
- **AND** the description opens "4,940 charts on Phoenix 2, with levels,"
- **AND** the canonical address is `https://example.com/Charts`

### Requirement: SEO-019 Two tools and the leaderboards name themselves
The routes below MUST carry the title and description the table gives, in the page's language.

| Route | Title | Description |
|---|---|---|
| `/LifeCalculator` | "Life Calculator" | "What a miss actually costs you, and how much clean combo it takes to earn it back." |
| `/ChartRandomizer` | "Chart Randomizer" | "Draw random charts by type and level, then protect or veto what comes up." |
| `/Leaderboards` | "Leaderboards" | "Where everyone who records their scores here stands, on every board." |
| `/Leaderboards/Rankings` | "Rankings — Leaderboards" | as `/Leaderboards` |
| `/Leaderboards/Challenges` | "Weekly & Daily — Leaderboards" | as `/Leaderboards` |
| `/Leaderboards/Numbers` | "By the Numbers — Leaderboards" | as `/Leaderboards` |
| `/Leaderboards/HowItsCounted` | "How It's Counted — Leaderboards" | as `/Leaderboards` |

#### Scenario: a link pasted into a chat
- **GIVEN** a page in English
- **WHEN** a link preview reads `/LifeCalculator`
- **THEN** `og:title` is "Life Calculator"
- **AND** `og:description` opens "What a miss actually costs you"

### Requirement: SEO-020 A song's head says what it is and what's rare about it
The head of a song's page MUST be titled "{song} by {artist}: {n} charts, {bpm} BPM", and described by the parts of
the table, in this order and in the page's language. What nobody knows MUST be left out of both, never called unknown.
The page where two songs share an address MUST be titled "{song}, two songs", and its description MUST say of each by
whom it is and from which mix to which.

| Part | As in |
|---|---|
| its BPM, its length, how many charts, the lowest and highest single and double on the mix in view, or else on its last mix, and how many mixes since which year, with a comma between them | "175 BPM, 1:53, 26 charts, S4 to S19, D15 to D25, 9 mixes since 2012." |
| the rarest thing that's true of it, where there is one (see SONGPAGE-003) | "No song has more charts." |
| where it stands: on the mix in view with all or some of its charts, or its last mix with the year | "Phoenix 2 has 10 of its 26 charts." |

#### Scenario: a song on Phoenix 2
- **GIVEN** a crawler's mix in view is Phoenix 2, and its request is answered in English
- **WHEN** it requests `/Songs/passacaglia`
- **THEN** the document title is "Passacaglia by SynthWulf: 26 charts, 175 BPM | PIU Scores"
- **AND** the description is the three examples of the table, one behind the other

#### Scenario: a song nobody knows much of
- **GIVEN** the catalog has neither a BPM nor a length for Aleph-0, by LeaF
- **WHEN** a crawler requests its page
- **THEN** the title names no BPM, and the description opens with how many charts it has

### Requirement: SEO-021 An artist's head says how much they made
The heads of the artists' pages MUST be titled and described as the table says, in the page's language. The sentence
is the page's own (see ARTIST-005, ARTIST-006), for everything they made, whatever the address's query.

| Page | Title | Description |
|---|---|---|
| `/Artists/{artist}` | "{artist}: {n} songs and every chart" | the sentence, then "From {first song} on {mix} ({year}) to {last song} on {mix} ({year})." |
| `/StepArtists/{artist}` | "{artist}, step artist: {n} charts" | the sentence, then "The hardest is {song} {difficulty}." |

#### Scenario: BanYa
- **GIVEN** BanYa made 101 songs, and a crawler's request is answered in English
- **WHEN** it requests `/Artists/banya?Mixes=xx`
- **THEN** the document title is "BanYa: 101 songs and every chart | PIU Scores"
- **AND** the canonical address is `https://example.com/Artists/banya`

### Requirement: SEO-022 A mix's head has its numbers, an update's what it brought
The heads of a mix's page and an update's MUST be titled and described as the table says, in the page's language,
whatever the address's query: always from the mix before, and without that part on The 1st Dance Floor and on a mix
beside the main line. The page of a mix whose songs nobody has MUST be titled by its name alone and say "Its songs
aren’t known yet."

| Page | Title | Description |
|---|---|---|
| `/Mixes/{mix}` | "{mix} song list, and what changed" | "{s} songs and {c} charts, since {day}. {n} songs were new, and what was uprated, downrated, added and taken out since {mix before}." |
| `/Mixes/{mix}/{version}` | "{mix} {version}: {s} songs, {c} charts", as in "Phoenix 2 v1.02.0" | the day, then "New songs:" with up to five of those that first came out with it, then "The hardest is {song} {difficulty}." |

#### Scenario: Phoenix 2
- **GIVEN** Phoenix 2 came out on 2026-07-09 and has 686 songs and 4,940 charts, 29 of the songs new, and a crawler's request is answered in English
- **WHEN** it requests `/Mixes/phoenix-2?From=xx`
- **THEN** the document title is "Phoenix 2 song list, and what changed | PIU Scores"
- **AND** the description is "686 songs and 4,940 charts, since Jul 9, 2026. 29 songs were new, and what was uprated, downrated, added and taken out since Phoenix."
