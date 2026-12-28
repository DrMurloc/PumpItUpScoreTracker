---
prefix: ACTIVITY
---
# Community activity - what a place or a community did lately

## Purpose

The Communities pages say who has been playing and what they reached: how many played, how many titles they earned,
how much PUMBILITY they gained, how many new passes, folders and levels, over the last 7 days and on each of the last
28. This spec says what is counted, for whom, over which hours, and who may read whose sessions and big wins. Where
the numbers are shown is the map's and the community page's (see CBOARD-001). A session is the session-list spec's
(see SESSION-001), a big win the big wins spec's (see BIGWIN-001).

## Requirements

### Requirement: ACTIVITY-001 A player played when a session was recorded
On the mix in view, a player MUST count as having played at the time of a session's last activity, whatever the
session came from. The pages MUST NOT say that somebody is online or playing now, because a session is known only once
it is recorded.

#### Scenario: an import of yesterday's plays
- **GIVEN** PlayerOne imports at 21:00 UTC on 2026-12-22 and the import records new scores
- **WHEN** the numbers of 2026-12-22 are read
- **THEN** PlayerOne played that day

### Requirement: ACTIVITY-002 The last 7 days, and days in UTC
"Last 7 days" MUST be the last 168 hours. A day MUST be a day in UTC, the same for every reader, "today" the one that
is running, and 28 days back MUST be offered.

#### Scenario: a morning in Korea
- **GIVEN** it is 08:30 on 2026-12-23 in Seoul, which is 23:30 UTC on 2026-12-22
- **WHEN** a reader in Seoul asks for today
- **THEN** they get the numbers of 2026-12-22

### Requirement: ACTIVITY-003 Five stats, each a gain
The pages MUST offer the five stats in the table, each summed over the players counted and written with a plus. A stat
nobody earned over the last 7 days MUST NOT be offered, and on a mix without PUMBILITY only passes and folders MUST
be.

| Stat | What it sums |
|---|---|
| titles | the titles the players earned, title levels among them (see TITLE-004) |
| PUMBILITY | how much each player's PUMBILITY rose |
| passes | the New Passes of their sessions |
| folders cleared | the folders in which they came to hold a pass on every chart |
| levels reached | the PUMBILITY levels they came to (see TITLE-005) |

#### Scenario: a week without folders
- **GIVEN** nobody in Example Crew cleared a folder in the last 168 hours
- **WHEN** its page is opened
- **THEN** titles, PUMBILITY, passes and levels are offered, and no folders

### Requirement: ACTIVITY-004 A first session adds to no stat
A player's first session on a mix MUST count as having played and MUST NOT add to any of the five stats.

#### Scenario: years of scores in one import
- **GIVEN** PlayerTwo's first import on Phoenix 2 records 900 passes and 40 titles
- **WHEN** their community's last 7 days are read
- **THEN** PlayerTwo is among those who played
- **AND** the passes and titles are not in its numbers

### Requirement: ACTIVITY-005 Whom a number counts
A place's numbers MUST count the players who live there (see PLACE-002), a community's its members but the banned
ones, and World's everybody who lives in a place, each once. Private players MUST be counted. A big region's numbers
MUST be the sum of its countries'.

#### Scenario: a private player in Peru
- **GIVEN** PlayerThree, private, lives in Peru and played yesterday
- **WHEN** a visitor reads Peru's last 7 days
- **THEN** PlayerThree is in the number, and nothing says who it is

### Requirement: ACTIVITY-006 Numbers are ten minutes old at most
The numbers MUST be at most ten minutes old, and MUST be the same for every reader.

#### Scenario: a session just recorded
- **GIVEN** PlayerFour's session was recorded at 18:00
- **WHEN** the map is opened at 18:10
- **THEN** PlayerFour's light is on

### Requirement: ACTIVITY-007 Whose sessions a reader sees
The faces and the latest sessions on a community's or a place's page MUST be of its public members, and to its members
of its private ones too (see CMTY-006). On the map of the whole world they MUST be of public players alone; inside a
place and on the card of a place or a community they MUST be of its public members, and to its members of its private
ones too. A session of a private player MUST show its big wins and nothing else of it (see SESSION-001). Which big wins
a reader gets is BIGWIN-009's; without them a reader MUST get the numbers alone, and never which title or chart.

#### Scenario: a visitor
- **GIVEN** PlayerFive, public, earned a title in Example Crew this week
- **WHEN** a visitor who is not signed in opens Example Crew's page
- **THEN** they see PlayerFive's face and "+1 title", and not which title

### Requirement: ACTIVITY-008 The place a week ago
A player's place on a ranking a week ago MUST be the one they would have with every member's PUMBILITY of the board
less what it rose in the last 7 days. A board without such a rise, co-op and net score, MUST have no place a week ago.

#### Scenario: up two places
- **GIVEN** PlayerSix is #3 with 16,100 and gained 400 in the last 7 days, and two others with 15,900 and 15,800 gained nothing
- **WHEN** the ranking is opened
- **THEN** PlayerSix is shown as up 2 places
