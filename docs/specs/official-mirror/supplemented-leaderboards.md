---
prefix: SUPPL
claims:
  jobs: [finish-supplemented-roll-up]
---
# PIU Scores Supplemented - the official boards with PIU Scores players folded in

## Purpose

The Official Leaderboards copy the official PIU site's boards once a week into a sealed week (see SWEEP-001). The
`PIU Scores Supplemented` switch shows a second reading of the same week: the verified scores of public PIU Scores
accounts folded into the boards, so a player the official boards do not list appears where their scores would stand.
The reading is built by a roll-up after each week seals, or when the maintainer asks for one, and one that did not
finish is tried again; it stays weekly: a score saved between seals waits for the next roll-up. Anyone can turn the switch on, signed in or not, and partner
tools ask for the same reading through the API. This spec says where supplemented rows appear and where they never
do; the weekly import, the section's header and tabs, This Week's highlights, who may see a player, and the account
purge have specs of their own. The official PIU site's own boards are not described here.

## Requirements

### Requirement: SUPPL-001 The switch re-reads the page it is on
Turning the `PIU Scores Supplemented` switch at the end of the section's tabs (see OFFICIAL-002) MUST re-read the page
in the reading it names, without leaving the page, for every viewer, signed in or not. While it is off, every page of
the section MUST show the boards as the official site published them.

#### Scenario: a visitor turns the switch on
- **GIVEN** a visitor who is not signed in opens `/OfficialLeaderboards/Rankings` for the first time
- **WHEN** they turn on `PIU Scores Supplemented`
- **THEN** the ranking is read again with PIU Scores players folded in
- **AND** the page's address does not change

### Requirement: SUPPL-002 What the switch changes on each page
With the switch on, each page of the section MUST read as the table says.

| Page | With `PIU Scores Supplemented` on |
|---|---|
| This Week, `/OfficialLeaderboards` | the week's highlights worked out with PIU Scores players folded in (see OFFICIAL-017, SUPPL-010) |
| Rankings, `/OfficialLeaderboards/Rankings` and `/PlayerRankings` | the PUMBILITY rankings with PIU Scores players folded in and every place renumbered (see SUPPL-008, RANKINGS-007); the CO-OP board worked out from the chart boards with PIU Scores players folded in |
| Players, `/OfficialLeaderboards/Players` | the names it offers also take every board tag that holds a supplemented row in the latest sealed week; a player's tiles, placements, PUMBILITY pools and week-by-week history count their supplemented rows (see OPLAYER-016) |
| Popularity, `/OfficialLeaderboards/Popularity` | the same official ranking, with the note POPULAR-015 gives |
| What It Takes, `/OfficialLeaderboards/WhatItTakes` | its tab leaves the section's row (see OFFICIAL-002); opened by its address, the page shows the official cutlines (see RANKINGS-012) |
| a chart's details opened from This Week, Rankings or Players | they open on the chart's Official board with PIU Scores players folded in (see DETAILS-010, SUPPL-007); both readings of it are in their list of boards whatever the switch says (see CHARTLB-020) |

#### Scenario: What It Takes keeps its official cutlines
- **GIVEN** a visitor has the switch on
- **WHEN** they open `/OfficialLeaderboards/WhatItTakes` by its address
- **THEN** the cutlines are the ones the switch off shows

### Requirement: SUPPL-003 What the count line counts
The line OFFICIAL-002 adds under the tabs with the switch on, "{0} players added · {1} scores, rolled up {2}", MUST
count the players with a supplemented row in the mix's latest sealed week once each, and every supplemented row of
that week, chart boards and PUMBILITY boards alike, as its scores, and MUST give the date that week was sealed; a week
with no supplemented row MUST show no line.

#### Scenario: a thin week
- **GIVEN** the latest Phoenix 2 week was sealed on 2026-11-22 and holds 890 supplemented rows from 46 players, 40 of those rows on PUMBILITY boards
- **WHEN** a visitor views `/OfficialLeaderboards` on Phoenix 2 with the switch on
- **THEN** the page says "46 players added · 890 scores, rolled up" followed by 2026-11-22 in the page's date format

### Requirement: SUPPL-004 A supplemented row wears a dashed edge, never a background
A supplemented row MUST be marked as the table says, the edge a dashed one at its left in the mix's secondary color, and
MUST NOT change the row's background, so the glow that marks your own row, a rival's or a community member's still shows
on it. Where the table names the key, the key "Rows with this edge come from the player's PIU Scores account, not the
official board." MUST be shown with the rows whenever one of them is marked, and MUST NOT be shown otherwise.

| Where | The mark | The key |
|---|---|---|
| a Rankings row whose player is on that ranking only through supplemented rows | the edge, and a `PIU Scores` chip beside the player's name (see OPLAYER-002) whose tooltip reads "From their PIU Scores account, not the official board" | no |
| a Players placement that is a supplemented row | the edge | yes, above the placements |
| the Players header, when every chart placement the player holds is supplemented | the `PIU Scores` chip | no |
| a supplemented row on a chart's Official board in the chart details dialog | a `PIU Scores` tag beside the player's name, and no edge | no: the line under the rows counts them (see CHARTLB-011) |
| a This Week highlight | none | no |

#### Scenario: your own supplemented row
- **GIVEN** PlayerOne is signed in, is public, and holds a supplemented row on the Phoenix 2 PUMBILITY ranking
- **WHEN** they view `/OfficialLeaderboards/Rankings` with the switch on
- **THEN** their row carries the dashed edge and the `PIU Scores` chip
- **AND** their row still wears the glow that marks it as theirs

### Requirement: SUPPL-005 A roll-up builds the reading after each seal, or when the maintainer asks
A roll-up MUST build the supplemented reading of a mix's latest sealed week each time a week of that mix is sealed
(see SWEEP-012), after the seal, so the official week is visible whether or not its roll-up succeeds; one that did not
finish is tried again (see SUPPL-013). The maintainer MUST be able to start one for the page's mix with `Roll up supplemented leaderboards` on `/Admin/OfficialLeaderboards`
(see SWEEP-017). A roll-up for a mix with no sealed week MUST change nothing.

#### Scenario: the maintainer rolls up between Sundays
- **GIVEN** Phoenix 2's latest sealed week has never been rolled up
- **WHEN** the maintainer chooses `Roll up supplemented leaderboards` with Phoenix 2 picked on `/Admin/OfficialLeaderboards`
- **THEN** the supplemented reading of that week is built
- **AND** the page says "Supplemented roll-up queued - re-attaches to the latest snapshot"

### Requirement: SUPPL-006 Which accounts are folded in
A roll-up MUST fold in each account that, when it runs, is public, has a game tag on its profile that is not blank,
and holds at least one verified record on the mix. A verified record MUST be one that came from an official import or
that carries no source, is not broken, and holds a score; a record entered on the Record Score form, through a
spreadsheet or by any other way in MUST NOT be folded in. Game tags MUST be compared ignoring spaces and letter case,
and where several such accounts carry one tag, the tag MUST go to the account whose newest verified record is the most
recent; an account that is not public takes no part in that choice. A tag the Official Leaderboards do not know yet
MUST be given a board tag of its own so its account can be shown, and each account MUST be folded in under one board
tag, the one its game tag names.

| Account | Folded in |
|---|---|
| public, game tag `MURLOC#1`, records from an official import | yes |
| public, game tag `MURLOC#1`, records entered on the Record Score form only | no |
| public, no game tag | no |
| not public, any game tag and records | no |

#### Scenario: two public accounts on one tag
- **GIVEN** PlayerOne and PlayerTwo are public and both carry the game tag `MURLOC#1`, and PlayerTwo's newest verified record is a week newer than PlayerOne's
- **WHEN** a roll-up runs for Phoenix 2
- **THEN** `MURLOC#1` carries PlayerTwo's scores and none of PlayerOne's

#### Scenario: a player below every board
- **GIVEN** PlayerOne is public, carries the game tag `NEWBIE#7` that no week has listed, and holds an official import's 912,000 on a Phoenix 2 chart that has a mirrored board
- **WHEN** a roll-up runs for Phoenix 2
- **THEN** `NEWBIE#7` appears on that chart's supplemented board with 912,000

### Requirement: SUPPL-007 On a chart board, supplemented rows fill the gaps the official board leaves
For each chart the mirror holds a board for on the mix - the newest board where it holds several - a roll-up MUST add
each folded-in account's verified best on the chart as a supplemented row, unless the week's official board already
lists that account's board tag, and MUST rank the official and supplemented rows together: a higher score places
higher, equal scores share a place and the next place skips, and at an equal score an official row is listed before a
supplemented one. An account the official board lists MUST keep its official row as published, even when its own best
is higher, and a board with no official rows that week MUST carry the supplemented rows alone, ranked from 1st. A best
on a chart the mirror holds no board for MUST NOT be added.

#### Scenario: a tie at the tail
- **GIVEN** a chart's official board ends with `ACE#1` at place 300 on 951,000
- **WHEN** a roll-up adds PlayerOne's verified best of 951,000 on that chart
- **THEN** the board lists `ACE#1` and then PlayerOne's tag, both at place 300

#### Scenario: an official row is never refreshed
- **GIVEN** `ACE#1` is at place 8 on a chart's official board with 988,495, and its account is folded in with its own best on the chart at 988,600
- **WHEN** a roll-up runs
- **THEN** `ACE#1` stays at place 8 with 988,495, and no supplemented row is added for it

### Requirement: SUPPL-008 On a PUMBILITY board, PIU Scores' own number fills the gaps
For each PUMBILITY board the mirror holds for the mix - PUMBILITY, and PUMBILITY Singles and PUMBILITY Doubles where it
holds them - a roll-up MUST add each folded-in account the week's board does not list, valued at that account's
PUMBILITY, singles or doubles total as PIU Scores works it out (see RATING-003), and MUST leave out an account whose
total is zero. Rankings MUST rank the merged board as a chart board is ranked (see SUPPL-007), so supplemented rows
land among the official ones and the official rows below them move down. Phoenix's per-level rating boards MUST NOT be
supplemented.

#### Scenario: a player between two official rows
- **GIVEN** the official PUMBILITY board lists `ACE#1` at 19,400.5 and `DEUCE#2` at 19,100.25, and PlayerOne, folded in, has a PUMBILITY of 19,250.75
- **WHEN** a visitor reads the PUMBILITY ranking with the switch on
- **THEN** `ACE#1` is first, PlayerOne second and `DEUCE#2` third

### Requirement: SUPPL-009 A roll-up replaces its own reading of the latest week
A roll-up MUST write only the mix's latest sealed week, replacing the supplemented rows and supplemented highlights an
earlier roll-up wrote on that week, so a second roll-up replaces the first rather than adding to it, and MUST leave every official row, the official highlights and the record books as they were. A roll-up's reading MUST
show from the next read of the section after it finishes.

#### Scenario: a second press
- **GIVEN** Phoenix 2's latest sealed week already carries a roll-up's rows
- **WHEN** the maintainer chooses `Roll up supplemented leaderboards` again
- **THEN** the week carries one set of supplemented rows, not two
- **AND** the official rows on it are unchanged

### Requirement: SUPPL-010 Only a roll-up works out This Week's supplemented highlights
Each roll-up MUST replace the latest week's supplemented highlights with ones worked out, as OFFICIAL-017 says, over
the boards it has just built, against the previous sealed week's supplemented reading; a mix none of whose earlier
weeks was ever rolled up MUST get none. They MUST NOT be worked out anywhere else: `Rebuild weekly highlights` removes them with
the official ones (see OFFICIAL-018) and rebuilds the official ones alone, so This Week with the switch on reads "This
week's snapshot is the baseline - week-over-week highlights begin next import." until the next roll-up.

#### Scenario: a supplemented debut
- **GIVEN** Phoenix 2 has been rolled up before, and PlayerOne, newly public, appears on chart boards for the first time in the latest roll-up
- **WHEN** a visitor views `/OfficialLeaderboards` with the switch on
- **THEN** PlayerOne's board tag is under Debuted this week

#### Scenario: the first roll-up
- **GIVEN** Phoenix 2 has never been rolled up, and a roll-up has just run for its latest sealed week
- **WHEN** a visitor views `/OfficialLeaderboards` with the switch on
- **THEN** the page says "This week's snapshot is the baseline - week-over-week highlights begin next import."

#### Scenario: a rebuild of the weekly highlights
- **GIVEN** Phoenix 2's latest sealed week carries supplemented highlights
- **WHEN** the maintainer chooses `Rebuild weekly highlights` with Phoenix 2 picked
- **THEN** This Week with the switch on says "This week's snapshot is the baseline - week-over-week highlights begin next import."
- **AND** This Week with the switch off shows the rebuilt official highlights

### Requirement: SUPPL-011 Where supplemented rows never appear
Every read in the table MUST use the official rows only, whatever the switch says.

| Read | Stated in |
|---|---|
| What It Takes' cutlines and their history | RANKINGS-012 |
| where a PUMBILITY pool would rank on an official PUMBILITY board | RANKINGS-018 |
| where a score would place on a chart's official board, and a board-only rival's score on a chart | OPLAYER-006, RIVAL-017 |
| a board player's PUMBILITY pool, board players as peers, and a chart's official board depth | RANKINGS-020, PEERS-008 |
| the official highlights, the record books behind World firsts and New #1s, and the weekly digest posted to Discord | OFFICIAL-005, OFFICIAL-019 |
| the tags that left the boards | RENAME-001 |
| the Official Scores tier list | CTIER-011 |
| Hardmode's Official Boards list, its rows and its playstyles | BOARDS-013, RANKINGS-021 |
| a player's place in the world, the boards that had a newcomer's name first, and the world's boards a flag or a community is on, in a recap | DECK-011, Y26OTHER-004, Y26FLAG-011 |
| "Official board" in the chart details dialog's list, beside "Official board, with PIU Scores" | CHARTLB-020 |
| every `api/v2/official/*` read that is not asked for the supplemented reading | SUPPL-012 |

#### Scenario: the digest stays official
- **GIVEN** Phoenix 2's latest roll-up added PlayerOne to forty chart boards
- **WHEN** the weekly digest for that week is posted
- **THEN** PlayerOne appears in it only where the official boards list them

### Requirement: SUPPL-012 The API asks for the reading with `supplemented`
`GET api/v2/official/rankings`, `GET api/v2/official/players/{gameTag}`, `GET api/v2/official/charts/{chartId}/board`
and `GET api/v2/official/weekly-highlights` MUST take a `supplemented` query parameter. `true`, in any letter case,
MUST answer with the supplemented reading the switch shows; left out, `false`, or a value that is not `true` or
`false` (see APICONV-010) MUST answer with the official reading. Every player object in those answers MUST carry
`isSupplemented`, true where the site marks the player (see SUPPL-004) and always false in the official reading and in
`weekly-highlights`; each placement on a player's profile MUST carry `isSupplemented`, and the profile MUST carry
`pumbilityIsSupplemented`, true when its PUMBILITY value is a supplemented row. No other `api/v2/official/*` read takes
the parameter.

| Call | Reading |
|---|---|
| `GET api/v2/official/rankings?mix=Phoenix2` | official |
| `GET api/v2/official/rankings?mix=Phoenix2&supplemented=true` | supplemented |
| `GET api/v2/official/rankings?mix=Phoenix2&supplemented=yes` | official |

#### Scenario: a tool asks for a player the boards do not list
- **GIVEN** `NEWBIE#7` holds only supplemented rows on Phoenix 2
- **WHEN** a tool calls `GET api/v2/official/players/NEWBIE%237?mix=Phoenix2&supplemented=true`
- **THEN** the profile lists `NEWBIE#7`'s placements, each with `isSupplemented` true
- **AND** its `player.isSupplemented` is true

### Requirement: SUPPL-013 A roll-up works a little at a time, and an unfinished one is tried again
A roll-up MUST read and write a little at a time and rest after each piece as long as the piece took, so that other work
gets through. It MUST swap a player's row on a board for the new one in one step, a row that is already right left alone,
and MUST replace the week's supplemented highlights last, in one step: until its step comes, the board keeps the row it
had, so a week that was rolled up before is never without them. A roll-up that fails or that a restart cuts off MUST keep
what it changed, and the next one carries on with the rest. Roll-ups, and the merges of renamed
tags (see RENAME-014), MUST work one at a time. `finish-supplemented-roll-up` MUST run
at 50 minutes past every hour for Phoenix and for Phoenix 2, and MUST start a roll-up of the mix when its latest sealed
week carries no supplemented highlights and an earlier week was rolled up; otherwise it MUST change nothing.

#### Scenario: a Sunday whose roll-up failed
- **GIVEN** Phoenix 2's week was sealed at 17:33 UTC on a Sunday, and its roll-up failed at 17:36 UTC
- **WHEN** `finish-supplemented-roll-up` runs at 17:50 UTC
- **THEN** the week is rolled up

#### Scenario: a second roll-up cut off halfway
- **GIVEN** Phoenix 2's latest sealed week carries a roll-up's rows, and a restart cut a second roll-up off when half its boards were done
- **WHEN** a visitor opens a chart's Official board from Rankings with the switch on
- **THEN** the board lists its supplemented rows, whichever half it is in
