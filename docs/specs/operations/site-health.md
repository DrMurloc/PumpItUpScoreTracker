---
prefix: HEALTH
---
# Site health - what the site reads about itself, and what it calls trouble

## Purpose

The site's host keeps telemetry: how long pages take, which calls to other servers fail, which errors there were. The
admin pages read it, put it beside what the site writes down itself (see RUNLOG-001), and say what is wrong by its cause
and not by everything it breaks. This spec holds when the telemetry is read, what counts as trouble and how it is shown.
Small things that are probably nothing have a spec beside this one (see ISSUES-001). How the host gathers telemetry is
not described here.

## Requirements

### Requirement: HEALTH-001 Telemetry is read when an admin page opens, and never kept
Where the site knows its telemetry's address (`Telemetry:Resource`), it MUST read it, signed in with the site's own
identity, when the maintainer opens an admin page and what it holds is older than five minutes, everything in one go,
and MUST hold the answers in memory only. No job MUST ask for it, and no other visitor MUST cause a question. The page
MUST show at once what the site knows by itself, and the rest when it comes.

#### Scenario: two pages in a minute
- **GIVEN** the maintainer opened `/Admin` a minute ago
- **WHEN** they open `/Admin/Tools`
- **THEN** the telemetry isn't asked again

### Requirement: HEALTH-002 When the telemetry doesn't answer
Where the telemetry's address isn't set, or it refuses, or it hasn't answered within ten seconds, the admin pages MUST
say "Azure isn't answering", say what isn't known for now, offer to ask again, and MUST go on showing all that the site
writes down itself: runs, crashes, restarts, deliveries to tools and what waits. What isn't known MUST read "Can't tell",
never as fine and never as broken; PIUGAME MUST say how many of today's imports failed on it instead. With a crash on hand, the crash MUST stay the first line.

#### Scenario: Azure is down
- **GIVEN** the telemetry doesn't answer, and nothing has crashed
- **WHEN** the maintainer opens `/Admin`
- **THEN** it says "Azure isn't answering", and that nothing has crashed
- **AND** The site shows that the database answers, and how many restarts there were in 24 hours

### Requirement: HEALTH-003 Shares and times, never totals
The telemetry is a sample, so anything read from it MUST be shown as a share, a middle or a slowest value, a day or an
hour, and MUST NOT be shown as a number of visits, calls or players. The one exception is database timeouts, which MUST
be shown as the number seen.

#### Scenario: the API's calls
- **GIVEN** a week's calls to the API are read
- **WHEN** the maintainer looks at them on `/Admin/Tools`
- **THEN** each call has its share of all calls and the share of them that failed, and no count

### Requirement: HEALTH-004 What counts as trouble
The admin pages MUST count as trouble exactly what the table names, in its order, each with what to do about it. Red
means that something is broken now, yellow that something is losing data or slowing down.

| Trouble | When | Tone |
|---|---|---|
| "The site is out of memory" | an out-of-memory error in the last three hours | red |
| "The database is too slow" | five or more timeouts in one of the last two hours, or a job's or a press's run of the last 24 hours that crashed on a database timeout and hasn't finished since | red from ten timeouts or with such a crash, else yellow |
| "PIUGAME isn't answering" | in the last hour, four or more calls failed, at least 1 in 10 of all, and the slowest 1 in 20 took ten seconds or more | red |
| "{A job or a press} crashed" | its latest run crashed or was cut short (see ADMIN-001), for another reason than a database timeout, or on one more than 24 hours ago | red |
| "Pages are slow" | none of the above, and the slowest 1 in 20 pages of the last hour took five seconds or more | yellow |
| "{A tool} loses {a share} of what it's sent" | at least 20 deliveries in seven days, and a quarter or more of them lost | yellow |

#### Scenario: a bad hour
- **GIVEN** 38 calls to the database timed out between 6 and 7 AM, and `rollup-season-stats` and `process-account-purges` crashed on it
- **WHEN** the maintainer opens `/Admin` at 7:30 AM
- **THEN** it says "The database is too slow", in red, with two things in two parts that crashed on it
- **AND** neither job is named as trouble of its own

#### Scenario: Phoenix's old site
- **GIVEN** 1 in 5 calls to PIUGAME for Phoenix fails, as it always does
- **WHEN** the maintainer opens `/Admin`
- **THEN** nothing is yellow or red for it

### Requirement: HEALTH-005 A trouble marks what it takes with it
On `/Admin` the first red trouble MUST be the sentence of ADMIN-001, with every other under it. Its cause MUST be marked on
the map with every part it takes with it (see STATLIB-003): for the database, each part something crashed in, saying
what crashed and when; for a server of others, what hangs on it (see ADMIN-006); for a tool, Tools. On a part's page the
trouble that reaches it MUST stand at the top, unless the part goes on without what stopped, and a crash that wasn't the
job's own fault MUST say so.

#### Scenario: not its own fault
- **GIVEN** Season ratings crashed because the database was too slow
- **WHEN** the maintainer opens `/Admin/Ratings`
- **THEN** it says "Season ratings crashed", that it's not its own fault, and leads to the database

### Requirement: HEALTH-006 The servers of others say how they answer
Beside the map each server of ADMIN-006 MUST say how it stands, as the table says. Pressing one the site measures MUST
also show its last 24 hours, by the hour: the share of calls that failed and the slowest 1 in 20.

| Server | Says |
|---|---|
| PIUGAME, AM.PASS, Discord | "Answers", or "1 in {n} fails" within the limits HEALTH-004 has for PIUGAME; only PIUGAME is trouble then |
| PIUGAME, Phoenix | "Answers", or "1 in {n} fails, as ever" over 24 hours, never in yellow or red |
| The tools' servers | "All take it", or "{n} of {m} too slow" when tools lose what they're sent |
| PIU Center, the translator | "Not measured" |

#### Scenario: PIUGAME at night
- **GIVEN** PIUGAME has failed 1 in 4 calls since 5 AM, with slow ones waiting 30 seconds
- **WHEN** the maintainer presses it on `/Admin`
- **THEN** it says "PIUGAME isn't answering", since when, what that takes with it, and the last 24 hours as bars

### Requirement: HEALTH-007 The site's own line and its page
The site under the map MUST say its slowest 1 in 20 pages of the last full hour, its database timeouts and its restarts
in 24 hours. `/Admin/Site` MUST show under the wall of jobs, for 24 hours or two weeks, by the hour and on one scale:
database timeouts, the slowest 1 in 20 pages, restarts and crashes (see STATLIB-005), and the six slowest pages of two
weeks, each with its usual and its slowest time. The wall MUST have a row with each day's database timeouts.

#### Scenario: what a restart did
- **GIVEN** the site restarted at 6:12 AM, and 38 calls to the database timed out in the hour after
- **WHEN** the maintainer presses that hour on `/Admin/Site`
- **THEN** one line gives its timeouts, its slowest pages, the processor, the memory and the restart at 6:12 AM

### Requirement: HEALTH-008 The database's own page
`/Admin/Site/database` MUST show, while HEALTH-004 counts the database as trouble, the last 24 hours by the hour, each
thing that crashed on it with its part, when, after how long and its raw errors, whether it has run since, a button to
run it again, what to do, and a restart that came up to two hours before the worst hour. At any other time it MUST show
the site's page.

#### Scenario: after the storm
- **GIVEN** two jobs crashed on the database, and one of them was run again and finished
- **WHEN** the maintainer opens `/Admin/Site/database`
- **THEN** that one says "Ran since", and the other offers "Run again"

### Requirement: HEALTH-009 Every tool, and what it was sent
`/Admin/Tools` MUST list every tool that was sent something or asked for something in two weeks, with its state (see
REVIEW-002), what it gets, how many players share with it, the share of deliveries it lost on each of the fourteen days
and in seven days, how long its server takes at the slowest, and for its calls to the API the share that failed and the
slowest 1 in 20. The tools that were quiet MUST be named in one line. Deliveries MUST come from the site's own records,
which are whole (see DELIVERY-015), and what is lost is a delivery that was abandoned (see DELIVERY-010) or a PIUGame
session that wasn't taken (see PGSESS-009).

#### Scenario: a server that takes too long
- **GIVEN** Example Tracker was handed 134 sessions in seven days and took 58 of them
- **WHEN** the maintainer opens `/Admin/Tools`
- **THEN** Example Tracker stands there with "Loses over half", and a yellow line at the top says why

### Requirement: HEALTH-010 The API, call by call
`/Admin/Tools` MUST show the nine calls the API got most in seven days, each with its share of all calls, the share that
failed, its usual time and its slowest 1 in 20, the slowest over three seconds in yellow. A call that failed every single
time is left to the transient issues (see ISSUES-005).

#### Scenario: a slow call
- **GIVEN** 1 in 20 calls to `GET api/v2/charts` took over four seconds this week
- **WHEN** the maintainer looks at the API on `/Admin/Tools`
- **THEN** that call's slowest time is yellow

### Requirement: HEALTH-011 "I know" puts a tool's trouble away until it's worse
The yellow line of a tool MUST offer "I know", which MUST put it away on every device: it then lights no part, no menu
and no avatar, and `/Admin` MUST say in one line what the maintainer knows about, with "Show it again". It MUST come back
by itself when the tool loses at least a tenth more of what it's sent than it did then, or once it was fine for a day and
isn't any more.

#### Scenario: worse than before
- **GIVEN** the maintainer put away that Example Tracker loses 40 % of what it's sent
- **WHEN** it loses 52 %
- **THEN** the yellow line is back
