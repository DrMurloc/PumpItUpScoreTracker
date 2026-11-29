---
prefix: INSIGHT
claims:
  routes: [/Developers/{ToolId:guid}/insights]
  api: [GET Developers/{toolId:guid}/Console]
---
# Insights - what a tool's keys, deliveries and listing are doing

## Purpose

Insights is the last section of a tool's console, at `/Developers/{toolId}/insights`. It tells the tool's maker what
the tool has been doing: how often players open it from the Community Tools directory, how many API calls its keys
carried and how many the v2 rate limit turned away, how its deliveries went, and a short list of the latest activity.
The maintainer can read any tool's Insights too. This spec owns the tool activity tallies - what adds to each one, how
they are grouped by key and hour, what the figures add up, and how long a line is kept. The rest of the console, the
directory, the keys, the rate limit itself, the webhook set-up and what a delivery sends have their own specs.

## Requirements

### Requirement: INSIGHT-001 Only the maker and the maintainer read a tool's Insights
A tool's Insights MUST be open to whoever may open its console (see CONSOLE-001, CONSOLE-002) - the tool's maker and
the maintainer - and its cards, figures and lines MUST be read for no one else: a signed-in player who is neither
MUST be shown none of them.

#### Scenario: another player opens a maker's Insights
- **GIVEN** PlayerOne made the tool "Example Tracker", and PlayerTwo is signed in and is not the maintainer
- **WHEN** PlayerTwo opens `/Developers/{Example Tracker's id}/insights`
- **THEN** the page shows none of the tool's cards, figures or activity

#### Scenario: the maintainer opens it
- **GIVEN** PlayerOne made the tool "Example Tracker"
- **WHEN** the maintainer opens `/Developers/{Example Tracker's id}/insights`
- **THEN** the page shows the tool's cards as PlayerOne would see them

### Requirement: INSIGHT-002 A card appears only when the tool has what it measures
Insights MUST show the cards the table gives, each only while its condition holds, and `Latest` always. A card that
does not apply MUST NOT be shown at all, rather than shown with zeroes.

| Card | Shown while | Holds |
|---|---|---|
| `Directory` | the tool is Public (see REVIEW-002) | `Players` (a tool that reads scores only, not a listing-only tool), `Clicks`, `Listed since` (the day it was last approved for listing, as "d MMM") |
| `API` | the tool holds at least one live key - not revoked and not past its expiry | `Calls`, `Rate limited` |
| `Webhooks` | the tool's delivery mode is not Nothing | `Delivered`, `Failed` |
| `Recent deliveries` | the tool's delivery mode is not Nothing | the delivery lines (see INSIGHT-008) |
| `Latest` | always | the latest activity lines (see INSIGHT-008) |

#### Scenario: a listing-only tool
- **GIVEN** the Public listing-only tool "Example Charts" has no keys and the delivery mode Nothing
- **WHEN** its maker opens its Insights
- **THEN** the page shows `Directory`, with `Clicks` and `Listed since` but no `Players`, and `Latest`
- **AND** no `API`, `Webhooks` or `Recent deliveries` card

#### Scenario: a private tool with a key
- **GIVEN** the tool "Example Tracker" is Private, holds one live key and has the delivery mode Nothing
- **WHEN** its maker opens its Insights
- **THEN** the page shows `API` and `Latest` and no `Directory` card

### Requirement: INSIGHT-003 What adds to each tally
Each tally in the table MUST add one for each event it names, and MUST add nothing for anything else. A tally is
counted under the name of the key that caused it, except directory clicks, which belong to the tool. A request the
rate limit refuses MUST be counted only when its key authenticated a request within the five minutes before and has
not been found revoked or expired since; a key never issued, a request carrying no key and a request to v1 MUST add to
no tally.

| Tally | Adds one when | Its line in `Latest` |
|---|---|---|
| API calls | a request to `api/v2/*` is authenticated by one of the tool's live keys, whatever the endpoint then answers | "Key {name}: {count} API calls" |
| Rate limit hits | the v2 rate limit refuses a request carrying one of the tool's keys (see APIAUTH-008), as above | "Key {name}: rate limit hit {count} times" |
| Expired key | a request to `api/v2/*` presents one of the tool's keys that is past its expiry and not revoked, the request itself being refused (see APIAUTH-004) | "Key {name} expired: {count} requests rejected" |
| Directory clicks | a player presses the tool's "Read the source" link, or a listing-only tool's "Visit", on the Community Tools directory (see TOOLDIR-007) while the tool is Public, each press counting | "{count} directory clicks" |

#### Scenario: a key carries traffic
- **GIVEN** the tool "Example Tracker" holds a live key named "production"
- **WHEN** the tool calls `GET api/v2/mixes` with that key
- **THEN** the hour's API-calls tally for "production" goes up by one

#### Scenario: a click on a tool no longer Public
- **GIVEN** the tool "Example Tracker" went back to Awaiting review after a rename
- **WHEN** a click on it reaches PIU Scores from a directory page opened earlier
- **THEN** no directory click is counted

### Requirement: INSIGHT-004 A tally is one line per key and clock hour
A tally MUST be kept as one line for each tally kind, key name and clock hour (UTC): the first event of the hour
starts the line, and every later event in that hour MUST add to the same line, whose time MUST be the time of its
latest event. Two keys used in the same hour MUST be two lines, and the same key's next hour MUST start a new line.
Directory clicks MUST be one line per hour for the tool.

#### Scenario: two keys in one hour
- **GIVEN** the tool "Example Tracker" holds the live keys "production" and "staging"
- **WHEN** each key authenticates one request between 12:00 and 12:59 UTC
- **THEN** `Latest` holds "Key production: 1 API calls" and "Key staging: 1 API calls" as two lines

#### Scenario: one key twice in an hour
- **GIVEN** the key "production" authenticated a request at 12:05 UTC
- **WHEN** it authenticates another request at 12:15 UTC
- **THEN** the hour has one line, "Key production: 2 API calls", shown at 12:15

### Requirement: INSIGHT-005 A tally never fails the request it counts
A tally that cannot be written MUST be lost without changing the answer to the request it counts: an authenticated
request MUST still be answered, and a rate-limited request MUST still be answered `429`.

#### Scenario: the tally cannot be written
- **GIVEN** the tool's API-calls tally cannot be written at the moment
- **WHEN** the tool calls `GET api/v2/mixes` with a live key
- **THEN** the call is answered as usual
- **AND** that request is not counted

### Requirement: INSIGHT-006 What the figures add up
The figures on the cards MUST be worked out as the table says, `Calls`, `Rate limited`, `Delivered` and `Failed` from
the tool's 500 most recent activity lines - its tally lines and its delivery lines together, newest first.

| Figure | Is |
|---|---|
| `Calls` | the API-calls tallies among those lines, added together, across every key |
| `Rate limited` | the rate-limit-hit tallies among those lines, added together, across every key |
| `Delivered` | the delivered lines among those lines (see INSIGHT-007) |
| `Failed` | the failed lines among those lines (see INSIGHT-007) |
| `Clicks` | every directory click ever counted for the tool, across every time it was Public |
| `Players` | the tool's connected players, its maker left out (see CONSOLE-023) |

#### Scenario: calls across two keys
- **GIVEN** the tool's recent lines hold "Key production: 40 API calls" and "Key staging: 2 API calls"
- **WHEN** its maker opens its Insights
- **THEN** `Calls` reads 42

### Requirement: INSIGHT-007 How a delivery reads
Each delivery the tool was sent MUST be one line, timed when the delivery was queued, test deliveries included, and
MUST read and count as the table says; a webhook delivery that is retried MUST stay one line, showing its latest
outcome. A delivery line MUST show the status code the tool's server answered with, when it answered one, marked as a
success below 300 and as a failure from 300 up; a line whose server answered no status code MUST show none.

| Delivery | Line reads | Counts as |
|---|---|---|
| a webhook delivery that succeeded | "Delivered" | `Delivered` |
| a webhook delivery that failed with `Timeout` | "Delivery timed out" | `Failed` |
| a webhook delivery that failed with `DnsFailure` or `TlsFailure` | "Couldn't reach your server" | `Failed` |
| a webhook delivery that failed for any other reason (`ClientError`, `ServerError`, `InvalidResponse`, `RefusedTarget`) | "Delivery rejected" | `Failed` |
| a webhook delivery queued and not yet answered | "Delivery rejected" | `Failed` |
| a PIUGame session delivery that succeeded | "Delivered", with no status code | `Delivered` |
| a PIUGame session delivery that failed, for any reason | "Delivery rejected", with no status code | `Failed` |

#### Scenario: a server error
- **GIVEN** the tool's server answered a webhook delivery with `500`, and no retry has succeeded since
- **WHEN** its maker opens its Insights
- **THEN** `Recent deliveries` holds "Delivery rejected" with `500` marked as a failure
- **AND** that delivery adds one to `Failed`

### Requirement: INSIGHT-008 Latest and Recent deliveries
`Latest` MUST list the tool's 10 most recent activity lines, of every kind, newest first, and `Recent deliveries`
MUST list the delivery lines among the tool's 50 most recent activity lines, newest first, at most 15. Each line MUST
show its day and time as "d MMM HH:mm" (UTC) beside its text, and a list with no lines MUST read "Nothing yet.".

#### Scenario: a brand-new tool
- **GIVEN** the tool "Example Tracker" was registered a minute ago and nothing has used it
- **WHEN** its maker opens its Insights
- **THEN** `Latest` reads "Nothing yet."

### Requirement: INSIGHT-009 How long Insights keeps a line
A webhook delivery's line MUST leave Insights, and its share of `Delivered` and `Failed` with it, when
`prune-webhook-deliveries` deletes its record (see DELIVERY-015). Tally lines and PIUGame session delivery lines MUST
be kept for the life of the tool, and every line of a tool MUST be deleted when the tool is deleted.

#### Scenario: an old delivery
- **GIVEN** recurring jobs are not parked, and a webhook delivery was queued at 07:00 UTC on 2026-11-10
- **WHEN** the daily prune runs at 08:00 UTC on 2026-11-25
- **THEN** that delivery's line is no longer on the tool's Insights

#### Scenario: an old tally
- **GIVEN** the key "production" carried calls at 12:00 UTC on 2026-09-01
- **WHEN** the daily prune runs at 08:00 UTC on 2026-11-25
- **THEN** that hour's API-calls line is still kept

### Requirement: INSIGHT-010 The old Console address moves here
`GET /Developers/{toolId}/Console` MUST answer `301`, pointing at `/Developers/{toolId}/insights` for the same tool,
whoever asks.

#### Scenario: an old bookmark
- **GIVEN** a maker bookmarked `/Developers/{Example Tracker's id}/Console`
- **WHEN** they open the bookmark
- **THEN** the answer is `301` to `/Developers/{Example Tracker's id}/insights`
