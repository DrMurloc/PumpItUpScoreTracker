---
prefix: ISSUES
---
# Transient issues - small errors that are probably nothing, alike ones together

## Purpose

Any busy site has errors that hurt nobody much: a browser that left, a server that was slow once, a program asking for
pages that don't exist. The admin pages show them in one section under the site, alike ones together, the new and the
unusual first, so that the maintainer sees when something small begins to matter. What is trouble isn't among them (see
HEALTH-004).

## Requirements

### Requirement: ISSUES-001 The section, and what lands in it
`/Admin` MUST show "Transient issues" under the site, with the last two weeks of what the table names, except what
HEALTH-004 counts as trouble right now. A part's page MUST show the ones that belong to it, and leave the section out
when there are none.

| Source | What |
|---|---|
| the host's telemetry | every error the site logged with an exception, but for what the message bus logs of it a second time, and every refused request ISSUES-005 names |
| the run log | "Work crashed, and hasn't since": every run that crashed or was cut short and whose next one finished, and every crash of work that is a run of its own (see RUNLOG-004); of more than 500 the latest 500 |

While the telemetry doesn't answer, the section MUST say that the list of errors isn't known, also on the page of a part
that can have some.

#### Scenario: fixed by itself
- **GIVEN** `process-pass-tier-list` crashed on 25 December and finished on the 26th
- **WHEN** the maintainer opens `/Admin` on the 27th
- **THEN** the crash is among the transient issues, and the first line says that everything is fine

### Requirement: ISSUES-002 Alike errors are one line
Errors MUST be put together by their cause, by the first row of the table that fits an error's kind, its place or how its
words begin. An error that fits none MUST stand by its own words, together with those that differ from it only in their
numbers and ids. Of those, at most the 200 most frequent of the two weeks MUST be listed, and at most 50 drawn in one
list, with how many more there are. Where more than 200 came, the section MUST say that only the most frequent are listed,
and how many lines are new, rare or everyday MUST be said as "At least {n}"; what comes of the causes below MUST be whole.
Each line MUST say on how many of the fourteen days it came and when last, or the hours of its one day, have a bar for
each day, and open on what it means, its raw errors and where in the code each came from, six at most with how many more
there are.

| Line | Fits | Part |
|---|---|---|
| Somebody left while a page was still working | a connection that was closed, work that was called off | The site |
| The site ran out of memory | an out-of-memory error | The site |
| A question to the database took over 30 s | a database timeout or a broken database connection | The site |
| PIUGAME didn't answer | an error of a call to PIUGAME | Imports |
| The mix link was opened without a page to go back to | `/Mix/Set` without its address | The site |
| A press arrived for something no longer on the page | a press the page can't place any more | The site |
| A script didn't load in somebody's browser | an error in the reader's browser | The site |
| A page asked for a player's own things, and nobody was signed in | a read that needs a signed-in player | The site |
| Discord asked the bot to reconnect | a closed connection to Discord | Discord |
| Discord refused the bot | a permission Discord says is missing | Discord |

#### Scenario: an error nobody has seen before
- **GIVEN** a new error says "The jacket of song 4711 is empty", and then the same of song 4712
- **WHEN** the maintainer looks at the transient issues
- **THEN** one line has the first one's own words, and both are inside

### Requirement: ISSUES-003 New and unusual first, everyday noise folded away
Each line MUST have the first row of the table that fits it, and the lines MUST stand in the order of its numbers; how much came on a day is measured as a
share of all the site was asked that day, because the telemetry is a sample (see HEALTH-003). "New" and "More than usual" MUST say so on the line, and the first line of
`/Admin` MUST then say how many small things are new or more than usual, leading there. Nothing in the section MUST be
yellow or red, and nothing in it MUST light a part, the menu or the avatar.

| Order | What | When |
|---|---|---|
| 1 | New | it came for the first time in the last three days |
| 2 | More than usual | at least eight on a day that counts: today in UTC, and until noon UTC also yesterday; when that's three times its middle day, over at least four earlier days it came on, or when it has no known cause and came on at most three days |
| 4 | everyday, folded into one line: "{n} things that happen nearly every day" | it came on ten of the fourteen days or more, and isn't a call that is refused every time |
| 5 | rare, folded into one line: "{n} errors that came once or twice" | no known cause, on at most three days, and fewer than eight on each day that counts |
| 3 | now and then | anything else |

#### Scenario: a burst of an old acquaintance
- **GIVEN** strangers try doors that don't exist about ten times a day, and today it was 60 times
- **WHEN** the maintainer opens `/Admin`
- **THEN** that line says "More than usual" and stands above the ones that come now and then
- **AND** nothing on the page is yellow or red for it

#### Scenario: a flood of something nobody knows
- **GIVEN** an error that fits no known cause came once ten days ago, and today it was 500 times
- **WHEN** the maintainer opens `/Admin`
- **THEN** it has a line of its own that says "More than usual", and the first line counts it

### Requirement: ISSUES-004 "I know" puts one away until there's more of it
Each line MUST offer "I know", which MUST put it away on every device. The section MUST say how many are put away, with
"Show again". A line MUST come back by itself on a day it is "More than usual" by ISSUES-003, or after fourteen days
without it. One that was put away for being so MUST stay away on the days that counted then, until it has come three times
as often on one of them as it had on the busier one when it was put away. One that is "New" MUST come back once it has
come on any day three times as often as on its busiest day when it was put away, and at least eight times, and for
nothing less. Both are counted, not measured as a share. One that isn't among the errors ISSUES-002 lists MUST stay put
away.

#### Scenario: put away
- **GIVEN** the maintainer pressed "I know" on "Discord asked the bot to reconnect"
- **WHEN** they open `/Admin` on their phone
- **THEN** that line isn't there, and the section says "1 put away. It comes back when there's more of it."

#### Scenario: three times as many by the afternoon
- **GIVEN** "PIUGAME didn't answer" came 100 times this morning, more than usual, and the maintainer pressed "I know"
- **WHEN** it has come 300 times by the afternoon
- **THEN** its line is back the same day, and says "More than usual"

#### Scenario: a new error that explodes
- **GIVEN** a new error came 10 times by 14:00 UTC on Monday, the maintainer pressed "I know", and by midnight it was 310 times
- **WHEN** they open `/Admin` at 14:00 UTC on Tuesday
- **THEN** its line is back, and says "New"

### Requirement: ISSUES-005 Refused requests, by what they were after
Requests the site refused MUST be put together as the table says, and nothing else that was refused MUST be shown. When
at least seven in ten came from one country, the line MUST say so, because that means a program rather than players. One
that is refused every single time MUST never be folded away.

| Line | Requests | Part |
|---|---|---|
| {the call} is refused every time | a call to the API of which at least 20 came in seven days and every one was refused, with the tool or the kind of key that asked, five at most with how many others | Tools |
| Files from before a deploy were asked for | a script or a stylesheet of the site that isn't there | The site |
| Step charts were asked for that aren't there | a chart's steps, for a chart without any | Charts |
| Strangers tried doors that don't exist | an address strangers look for, such as `/wp-login.php` or `/.env`, or any other that wasn't there and whose first part never answered anybody in 30 days; the icons a browser asks for by itself don't count | The site |

#### Scenario: a program goes through every chart
- **GIVEN** the steps of 1,500 charts without any were asked for in four hours, all from one country
- **WHEN** the maintainer looks at the transient issues
- **THEN** one line says "Step charts were asked for that aren't there" with those hours and that country

### Requirement: ISSUES-006 A browser that left is no error
Work that ends because the reader closed the page or lost the connection MUST NOT be written to the log as an error. A
refused call to the API MUST be logged with why it was refused, in the words the caller got, and with no key, token or
name.

#### Scenario: a tab closed too early
- **GIVEN** PlayerOne opens a chart page and closes the tab while its comments load
- **WHEN** the site cleans up after them
- **THEN** no error is logged
