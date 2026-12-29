---
prefix: DRAWSET
---
# Draw settings - how the API's and the bot's random draws pick their charts

## Purpose

The API's random charts and the Discord bot's `/piu random` draw a handful of charts at random from one mix. Their
settings say which charts a draw may pick - levels per folder, song types, channels, versions -, how many cards it
deals and which groups it must deal at least some of. How each of them turns what it's asked into settings is their
own spec's (see RANDAPI-001); this one owns how a draw then picks. A player's own draw, a tournament's match and a
preset follow a plan instead (see DRAWPLAN-001).

## Requirements

### Requirement: DRAWSET-001 Every draw picks from one mix, by these rules
Every draw in the table MUST pick its charts by the rules in this spec, from one mix only: the charts that mix holds
(see CATALOG-004), each at that mix's level, and never a chart the mix does not hold.

| Draw | Its mix |
|---|---|
| `GET api/charts/random` and `GET api/v2/charts/random` | the mix the request names, Phoenix when a v1 request names none (see RANDAPI-001) |
| `/piu random` without a preset | the mix the command names, Phoenix 2 when it names none (see RANDAPI-009) |

#### Scenario: a chart the mix dropped
- **GIVEN** a D24 is on Phoenix and not on Phoenix 2
- **WHEN** PlayerOne runs `/piu random` with `type` Doubles, `min-level` 24 and `max-level` 24
- **THEN** that D24 is not among the Phoenix 2 charts drawn

### Requirement: DRAWSET-006 Singles, Doubles and Co-Op pick the levels
A draw's settings MUST name the levels it may deal from for each folder (see CATALOG-008), and a chart MUST be
drawable only when its folder has its level: a Singles level covers Single and Single Performance charts, a Doubles
level covers Double, Double Performance and Half-Double charts, and a co-op's level is its number of players, 2 to 5.

#### Scenario: a half-double counts as a double
- **GIVEN** Rise's doubles are Half-Doubles
- **WHEN** PlayerTwo runs `/piu random` with `mix` Rise, `type` Doubles, `min-level` 20 and `max-level` 20
- **THEN** every card is a level-20 Half-Double chart

### Requirement: DRAWSET-009 Which charts a draw may pick
A chart MUST be drawable only when every row of the table lets it through.

| Setting | A chart is left out when |
|---|---|
| Levels (DRAWSET-006) | its folder doesn't have its level |
| Song types | its song type isn't one of those asked for |
| Channels | channels are asked for and its song sits in none of them on the mix (see CHANNEL-008) |
| Versions | versions are asked for and it was added in none of them, or in no known version (see VERSION-005) |
| `debut` | it does not match the debut asked for (see VERSION-005) |

#### Scenario: arcade cuts alone
- **GIVEN** the S20s of Phoenix 2 include one Remix chart
- **WHEN** a tool calls `GET api/v2/charts/random?mix=Phoenix2&chartTypes=Single&minLevel=20&maxLevel=20&songTypes=Arcade`
- **THEN** the Remix S20 is not among the charts

### Requirement: DRAWSET-010 How likely each chart is
Each card MUST be picked at random among the charts still drawable for it, each of them as likely as any other,
however many charts its level or its song type has.

#### Scenario: a level with more charts
- **GIVEN** a mix has 200 S20s and 50 S21s
- **WHEN** PlayerThree runs `/piu random` with `min-level` 20, `max-level` 21 and `count` 1
- **THEN** the card is four times as likely to be an S20 as an S21

### Requirement: DRAWSET-013 No chart twice, and a small pool is dealt whole
A draw MUST NOT deal a chart twice by one minimum or by the fill (DRAWSET-016 says how minimums and the fill meet).
When fewer charts are drawable than the draw is to deal, it MUST be every drawable chart once, in the order the mix's
catalog holds them and without its minimums. A draw with no drawable chart MUST come back empty.

#### Scenario: a pool smaller than the draw
- **GIVEN** a mix has four drawable charts for what a tool asks
- **WHEN** it calls `GET api/v2/charts/random` with a `count` of 7
- **THEN** the draw holds the four charts, once each

### Requirement: DRAWSET-015 How each minimum is drawn
Each minimum MUST deal its count from the charts the table names, with every other setting of the draw - song types,
channels and versions - still applying, the way DRAWSET-013 deals a draw.

| Minimum | Deals its count from |
|---|---|
| a folder | that folder's levels in the settings |
| a level | the charts at that level in every folder the settings name it for, and the co-op charts for that many players |
| one folder's level | that one, whether or not the settings name it |
| several of them together | those, whether or not the settings name them |

#### Scenario: two doubles guaranteed
- **GIVEN** a tool asks for five charts from 18 to 22, Singles and Doubles, with a minimum of 2 Double
- **WHEN** the draw is made
- **THEN** at least two of the five cards are doubles

#### Scenario: a minimum outside the levels asked for
- **GIVEN** a tool asks for three charts from S15 to S18, with a minimum of 1 at `S20`
- **WHEN** the draw is made
- **THEN** one of the cards is an S20

### Requirement: DRAWSET-016 Minimums count toward the draw
The minimums MUST be dealt first, and the rest of the draw MUST then be filled from every drawable chart until it
holds as many cards as were asked for. The fill MUST be able to pick a chart a minimum already dealt, and two minimums
that share a folder's level MUST each be able to deal the same chart; minimums that add up to the count or more MUST
leave no fill, so the draw holds every card they dealt, more than the count included; and a minimum with no chart to
deal MUST deal nothing without stopping the draw.

#### Scenario: minimums past the count
- **GIVEN** dozens of singles and doubles are drawable
- **WHEN** a tool asks for 3 charts with minimums of 2 Single and 2 Double
- **THEN** the draw holds four cards

#### Scenario: a minimum with nothing to deal
- **GIVEN** Rise has no co-op charts
- **WHEN** a tool asks for 3 Rise charts from 15 to 18 with a minimum of 1 CoOp
- **THEN** the draw holds three cards from the rest of what it asked for
