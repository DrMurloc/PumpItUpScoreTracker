---
prefix: INSIGHT
claims:
  routes: [/Developers/{ToolId:guid}/insights]
  api: [GET Developers/{toolId:guid}/Console]
---
# What ran - what a tool's keys, deliveries and listing are doing

## Purpose

A tool's page says what the tool has been doing (see CONSOLE-011): on each line of its picture, and under it in "What
ran", which is at `/Developers/{toolId}/insights` too. It tells how often players press the tool's links in the
Community Tools directory, how many API calls its keys carried and how many the v2 rate limit turned away, and how its
deliveries went. The maintainer can read it for any tool. This spec owns the tool activity tallies - what adds to each
one, how they are grouped by key and hour, what the figures add up, how a line is drawn for them, and how long one is
kept. The rest of the page, the directory, the keys, the rate limit itself, the webhook set-up and what a delivery
sends have their own specs.

## Requirements

### Requirement: INSIGHT-001 Only the maker and the maintainer read what ran on a tool
What ran on a tool MUST be open to whoever may open its page (see CONSOLE-001, CONSOLE-002) - the tool's maker and the
maintainer - and its figures and lines MUST be read for no one else: a signed-in player who is neither MUST be shown
none of them.

#### Scenario: another player opens a maker's tool
- **GIVEN** PlayerOne made the tool "Example Tracker", and PlayerTwo is signed in and is not the maintainer
- **WHEN** PlayerTwo opens `/Developers/{Example Tracker's id}/insights`
- **THEN** the page shows none of the tool's figures or activity
#### Scenario: the maintainer opens it
- **GIVEN** PlayerOne made the tool "Example Tracker"
- **WHEN** the maintainer opens `/Developers/{Example Tracker's id}/insights`
- **THEN** the page shows what PlayerOne would see

### Requirement: INSIGHT-003 What adds to each tally
Each tally in the table MUST add one for each event it names, and MUST add nothing for anything else. A tally is
counted under the name of the key that caused it, except directory clicks, which belong to the tool. A request the
rate limit refuses MUST be counted only when its key authenticated a request within the five minutes before and has
not been found revoked or expired since; a key never issued, a request carrying no key and a request to v1 MUST add to
no tally.

| Tally | Adds one when | Its line in "What ran" |
|---|---|---|
| API calls | a request to `api/v2/*` is authenticated by one of the tool's live keys, whatever the endpoint then answers | "{name}: {count} API calls" |
| Rate limit hits | the v2 rate limit refuses a request carrying one of the tool's keys (see APIAUTH-008), as above | "{name}: turned away {count} times" |
| Expired key | a request to `api/v2/*` presents one of the tool's keys that is past its expiry and not revoked, the request itself being refused (see APIAUTH-004) | "{name} has expired: turned away {count} times" |
| Directory clicks | a player presses the tool's "Its source code" link, or a listing-only tool's "Visit", on the Community Tools directory (see TOOLDIR-007) while the tool is Public, each press counting | "{count} clicks in the directory" |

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
- **THEN** "What ran" holds "production: 1 API call" and "staging: 1 API call" as two lines

#### Scenario: one key twice in an hour
- **GIVEN** the key "production" authenticated a request at 12:05 UTC
- **WHEN** it authenticates another request at 12:15 UTC
- **THEN** the hour has one line, "production: 2 API calls", timed at 12:15

### Requirement: INSIGHT-005 A tally never fails the request it counts
A tally that cannot be written MUST be lost without changing the answer to the request it counts: an authenticated
request MUST still be answered, and a rate-limited request MUST still be answered `429`.

#### Scenario: the tally cannot be written
- **GIVEN** the tool's API-calls tally cannot be written at the moment
- **WHEN** the tool calls `GET api/v2/mixes` with a live key
- **THEN** the call is answered as usual
- **AND** that request is not counted

### Requirement: INSIGHT-006 What the figures on a tool's lines add up
The figures and small bars (see WIRE-005) on the lines of a tool's picture MUST be worked out as the table says, from
the tool's 500 most recent activity lines - its tally lines and its delivery lines together, newest first - with one
bar for each day, midnight to midnight UTC, and today the last of fourteen. When those lines don't reach back fourteen
whole days, a day they don't hold whole MUST be left out of every figure, and the words MUST say how many days are
counted: "in 3 days", or "today" for one.

| Line | Its bars | Its words |
|---|---|---|
| Directory, for a Public tool | clicks | "Since {date}", the day it was last approved, and "{n} clicks in all", every click ever counted for the tool, across every time it was Public |
| a key | the calls it carried | when it was last used, and "{n} times in 14 days", or "Nothing in 14 days" |
| deliveries | delivered, with failed on top | when the newest was sent, and "{n} delivered, {n} failed in 14 days" |

Where something is wrong or hasn't begun, the line says that instead: "Expired", "Expires in {n} days", "Not saved
yet", "Never used", or "Turned away {n} times in 24 hours" for a key; "Nothing is sent", "Not verified", "Nothing sent
yet", or "Failing" with what the server did for the deliveries.

#### Scenario: calls across two keys
- **GIVEN** the tool's lines hold 40 API calls of the key "production" and 2 of the key "staging", all of this week
- **WHEN** its maker opens its page
- **THEN** the line of "production" reads "40 times in 14 days", and that of "staging" "2 times in 14 days"
#### Scenario: a busy tool
- **GIVEN** the 500 most recent lines of "Example Tracker" reach back to the middle of the fourth day
- **WHEN** its maker opens its page
- **THEN** its figures are those of the three days that are whole, and say "in 3 days"

### Requirement: INSIGHT-007 How a delivery reads
Each delivery the tool was sent MUST be one line, timed when the delivery was queued, test deliveries included, and
MUST read and count as the table says; a webhook delivery that is retried MUST stay one line, showing its latest
outcome. A delivery line MUST show the status code the tool's server answered with, when it answered one, and MUST
show none otherwise.

| Delivery | Line reads | Counts as |
|---|---|---|
| a webhook delivery that succeeded | "Delivered" | delivered |
| a webhook delivery that failed with `Timeout` | "Delivery timed out" | failed |
| a webhook delivery that failed with `DnsFailure` or `TlsFailure` | "Couldn't reach your server" | failed |
| a webhook delivery that failed for any other reason (`ClientError`, `ServerError`, `InvalidResponse`, `RefusedTarget`) | "Delivery rejected" | failed |
| a webhook delivery queued and never answered yet | "On its way" | neither |
| a PIUGame session delivery that succeeded | "Delivered", with no status code | delivered |
| a PIUGame session delivery that failed, for any reason | "Delivery rejected", with no status code | failed |

#### Scenario: a server error
- **GIVEN** the tool's server answered a webhook delivery with `500`, and no retry has succeeded since
- **WHEN** its maker opens its page
- **THEN** "What ran" holds "Delivery rejected" with `500`
- **AND** that delivery counts as failed
#### Scenario: waiting for the first answer
- **GIVEN** every delivery of "Example Tracker" got through, and one was queued a second ago and hasn't been answered
- **WHEN** its maker opens its page
- **THEN** "What ran" begins with "On its way"
- **AND** the line of its deliveries is not red

### Requirement: INSIGHT-008 What ran
"What ran" MUST list the tool's 10 most recent activity lines, of every kind, newest first, each with how long ago it
was, and a list with no lines MUST read "Nothing yet." Under it "Day by day" MUST open a table of the days counted
(see INSIGHT-006), newest first, under a row that adds them up: the calls of each key, the calls turned away, what was
delivered, what failed, and clicks, each column only when it holds something.

#### Scenario: a brand-new tool
- **GIVEN** the tool "Example Tracker" was registered a minute ago and nothing has used it
- **WHEN** its maker opens its page
- **THEN** "What ran" reads "Nothing yet."

### Requirement: INSIGHT-009 How long a line is kept
A webhook delivery's line MUST leave the tool's page, and its share of what was delivered and failed with it, when
`prune-webhook-deliveries` deletes its record (see DELIVERY-015). Tally lines and PIUGame session delivery lines MUST
be kept for the life of the tool, and every line of a tool MUST be deleted when the tool is deleted.

#### Scenario: an old delivery
- **GIVEN** recurring jobs are not parked, and a webhook delivery was queued at 07:00 UTC on 2026-11-10
- **WHEN** the daily prune runs at 08:00 UTC on 2026-11-25
- **THEN** that delivery's line is no longer on the tool's page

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

### Requirement: INSIGHT-011 How a line of the picture is drawn
Each line of a tool's picture MUST be drawn as the first row of the table that holds for it says (see WIRE-002).

| The line | Broken, in red | In yellow | Drawn whole | Could be drawn |
|---|---|---|---|---|
| Directory | the listing was turned down | the tool awaits review | the tool is Public | any other |
| Sharing with all tools | - | - | the tool accepts the all-tools share (see SHARE-005) | it doesn't, or is in PIUGame session mode |
| Invite links | - | - | at least one unrevoked link | none |
| a key | past its expiry | it expires within 14 days, or the rate limit refused it in the last 24 hours, or it's new and not saved yet (see CONSOLE-020), drawn as waiting | it has been used | never used, or no key at all |
| deliveries | the mode isn't Nothing, and the webhook URL is not verified or the newest delivery that was answered failed | - | the newest one got through | nothing was sent yet, or the mode is Nothing, whatever became of the newest delivery |

While the tool may not take players (see SHARE-003), or its maker is banned, a way in that would be drawn whole MUST
be cut and say what it waits for, but the Directory line of a banned maker's Public tool MUST stay whole, because the
tool stays listed (see REVIEW-012).

#### Scenario: a delivery fails, then one gets through
- **GIVEN** the newest delivery of "Example Tracker" failed, and its line is red
- **WHEN** the next one is answered `200` and its maker opens the page again
- **THEN** the line is drawn whole
