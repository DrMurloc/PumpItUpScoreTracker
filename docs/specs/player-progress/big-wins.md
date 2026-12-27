---
prefix: BIGWIN
claims:
  jobs: [purge-player-highlights]
  events: [PlayerHighlightsStoredEvent]
---
# Big wins - what reaches the highlight feeds, and for how long

## Purpose

When a player's score batch is captured, its session highlights and milestones say everything the batch did for
that player. A few of those moments are big enough to show other people: a rare Perfect Game, a top-ten PUMBILITY
score, a folder cleared, a title earned. PIU Scores picks out a batch's big wins, at most four, keeps them once for
the player, and offers them to two feeds: a community's feed, read by its members, and a rivals feed, read by the
players who rival the winner. Big wins are kept for 30 days and then deleted by `purge-player-highlights`. This spec
holds what counts as a big win, how a batch's big wins are kept and offered to each feed, how long they stay, and the
maintainer's Backfill Highlights action. How each feed lays a win out and in which language belongs to the feeds
(see COMPWID-013 to COMPWID-015, RIVAL-018); what a session's highlights and milestones are belongs to session
highlights.

## Requirements

### Requirement: BIGWIN-001 A batch's big wins are picked once, when its highlights are captured
Each time a player's score batch has its session highlights and milestones captured (see HILITE-001), quiet
announcements included, PIU Scores MUST pick out that batch's big wins (see BIGWIN-002 to BIGWIN-006) and keep them
together for the player, with the batch's mix, the time it was announced and its session. A batch whose moments hold
no big win MUST keep nothing. A capture MUST be kept at most once, however many times it is delivered; a batch
announced again, such as by Rebuild Latest Sessions (see BATCH-014), is captured anew, so the big wins that capture
finds MUST be kept and offered again, dated when it was announced again. A failure while picking or keeping big wins
MUST NOT affect the import or the batch it came from: the batch's big wins are then missing from the feeds and nothing
else changes.

#### Scenario: a batch with a big win
- **GIVEN** PlayerOne's Phoenix 2 batch holds a Perfect Game on a D24 that fewer than 1% of the players with a Phoenix 2 record have perfected
- **WHEN** the batch's highlights are captured
- **THEN** that Perfect Game is kept for PlayerOne as a big win

#### Scenario: a quiet batch
- **GIVEN** PlayerTwo's batch raised two scores, neither of them a big win, and earned no title
- **WHEN** the batch's highlights are captured
- **THEN** nothing is kept for the feeds

#### Scenario: the capture delivered twice
- **GIVEN** PlayerOne's batch with a big win has already been kept
- **WHEN** the same capture is delivered again
- **THEN** the batch's big wins are not kept a second time

#### Scenario: the latest session rebuilt
- **GIVEN** PlayerOne's latest session cleared the S21 folder, and that Folder cleared big win is in their communities' feeds
- **WHEN** the maintainer chooses Rebuild Latest Sessions
- **THEN** a second Folder cleared big win for S21 is kept, dated at the rebuild

### Requirement: BIGWIN-002 A score on a chart is a big win four ways
A score in the batch MUST be at most one big win: the ways in the table are tried in the table's order, and the first
way that applies MUST decide it; a score on a chart the mix's catalog does not hold, or on a ghost chart (see
GHOST-006), MUST NOT be a big win. A Perfect
Game that is not broken, on a chart of level 20 or above, MUST be judged only as a rare Perfect Game: when it is not
rare enough it MUST NOT be a big win any other way. The share of players holding a Perfect Game MUST be counted over
the players who hold any record on the mix, against the unbroken Perfect Games recorded on the chart, and the count
MUST be at most three hours old. The competitive level a folder debut is measured against MUST be the player's as it
stands after the batch's ratings are worked out (see RATING-008), Singles and Doubles reading their own and every other
type the overall level.

| Big win | When a score is one | What it keeps |
|---|---|---|
| Rare Perfect Game | a Perfect Game, not broken, on a chart of level 20 or above, held by fewer than 1% of the players with a record on the mix | the chart, the score and the share of players holding the Perfect Game |
| Top PUMBILITY score | the score earned PUMBILITY top 50 (see HILITE-005) at place 10 or better | the chart, the score and its place |
| Among the best of your peers | the score earned Top scores among peers (see HILITE-007), its standing counts at least 10 peer scores (see HILITE-006), and at most 5% of them are higher | the chart, the score, its place among the peers (1 when none is higher) and that place's share of the peers |
| Among the first passes in a folder | the score earned Folder debut (see HILITE-009) as one of the first three, on a chart whose level is at least the player's competitive level for that chart type, rounded down | the chart, the score and which pass it was (first, second or third) |

#### Scenario: a common Perfect Game is not also a peer win
- **GIVEN** PlayerThree's Perfect Game on a D21 chart is held by 4% of the players with a Phoenix 2 record
- **AND** it earned Top scores among peers against 20 peer scores, none of them higher
- **WHEN** the batch's big wins are picked
- **THEN** the Perfect Game is not a big win

#### Scenario: a top-ten PUMBILITY score
- **GIVEN** PlayerFour's new score entered their PUMBILITY top 50 at place 2
- **WHEN** the batch's big wins are picked
- **THEN** it is a top PUMBILITY score at place 2

#### Scenario: a folder debut the batch outgrew
- **GIVEN** PlayerFive's S20 pass earned Folder debut as their second S20 pass, measured at their singles competitive level of 20.9
- **AND** the same batch raised that level to 21.2
- **WHEN** the batch's big wins are picked
- **THEN** the pass is not a big win

### Requirement: BIGWIN-003 A folder is a big win when it is cleared or reaches the top
A folder milestone in the batch (see FOLDER-009, FOLDER-010) MUST be a big win as the table says, and any other folder
movement MUST NOT be one; the Folder Lamps for every chart at a grade and every chart at a plate MUST NOT be big wins.
A folder that stands at 100% complete MUST NOT be Folder progress, even when its grade rose: it is a big win only in
the batch that cleared it, as Folder cleared.

| Folder milestone | Big win | What it keeps |
|---|---|---|
| the Folder Lamp for every chart in the folder passed | Folder cleared | the folder |
| the folder's tier climbed to 60% or 80% | Folder progress | the folder and the tier reached |
| the folder's grade rose from a lower grade to S or above, and its tier did not climb to 60% or 80% in the batch | Folder progress | the folder, its tier and the grade reached |
| the folder's tier climbed to 20% or 40%, its grade rose to a grade below S, or a grade appeared where there was none, and nothing else above applies | none | nothing |

#### Scenario: a deep completion tier
- **GIVEN** PlayerSix's S20 folder went from 40% to 60% complete
- **WHEN** the batch's big wins are picked
- **THEN** it is a Folder progress big win for S20 at 60%

#### Scenario: a shallow tier
- **GIVEN** PlayerSix's D18 folder went from 0% to 20% complete, and its grade is AA
- **WHEN** the batch's big wins are picked
- **THEN** the D18 folder is not a big win

### Requirement: BIGWIN-004 Every title earned is a big win
Every title the batch completed MUST be a big win, apart from the default title every account starts with, and a
title completed twice in one batch MUST count once. On a mix with PUMBILITY title ladders (see TITLE-004: Phoenix 2,
Rise and Rise Arcade), a batch that crossed two or more rungs of one ladder MUST keep them as one big win from the
lowest rung crossed to the highest, one per ladder, and so MUST a batch that completed two or more titles of one of
Rise's skill tracks, its `EXPERT` the highest (see TITLE-023); a lone rung, and every other title, MUST be kept as a
big win of its own.

#### Scenario: three rungs of one ladder
- **GIVEN** PlayerSeven's Phoenix 2 batch completed [S] ADVANCED LV.6, LV.7 and LV.8
- **WHEN** the batch's big wins are picked
- **THEN** one big win is kept, from [S] ADVANCED LV.6 to [S] ADVANCED LV.8

#### Scenario: five rungs of a skill track
- **GIVEN** PlayerSeven's Rise batch completed [RUN & STAIR S] LV.3 to LV.7 and [MIX HD] LV.1
- **WHEN** the batch's big wins are picked
- **THEN** two big wins are kept, one from [RUN & STAIR S] LV.3 to [RUN & STAIR S] LV.7 and one for [MIX HD] LV.1

#### Scenario: the default title
- **GIVEN** PlayerEight's first import completed BEGINNER
- **WHEN** the batch's big wins are picked
- **THEN** BEGINNER is not a big win

### Requirement: BIGWIN-005 Crossing a PUMBILITY level is a big win unless its gem title came with it
On Phoenix 2, Rise and Rise Arcade, a batch whose PUMBILITY moved up into a higher level of the PUMBILITY level ladder
(see TITLE-005) MUST keep the level reached and the new PUMBILITY as a big win, unless the same batch completed one of
the [P.B] gem titles, which is then the big win instead (see BIGWIN-004). A gain that stays inside one level, and any
gain on another mix, MUST NOT be a big win.

#### Scenario: a level without its gem
- **GIVEN** PlayerNine's Phoenix 2 PUMBILITY rose from DIAMOND LV.3 to DIAMOND LV.4 and no title was completed
- **WHEN** the batch's big wins are picked
- **THEN** reaching DIAMOND LV.4 is a big win, with the new PUMBILITY

#### Scenario: a gem title in the same batch
- **GIVEN** PlayerNine's Phoenix 2 PUMBILITY crossed into a new gem, and the batch completed that gem's [P.B] title
- **WHEN** the batch's big wins are picked
- **THEN** the [P.B] title is a big win
- **AND** the level crossing is not

### Requirement: BIGWIN-006 Hardmode is a big win only for a player who switched it on
Where the player's Hardmode switch is on (`Universal__HardmodeOptIn`, see HARDMODE-014) when the batch is captured, a
Phoenix 2 batch whose combined Hardmode pool rose MUST yield the big wins in the table. For a player whose switch is
off, and whenever the switch cannot be read, the batch's Hardmode moments MUST be left out before its big wins are
picked, so they never take the place of another big win; the feeds MUST NOT gain them later if the player switches
Hardmode on (see HARDMODE-015). The singles and doubles Hardmode pools MUST NOT yield a big win, a level crossed inside
one gem MUST NOT be one, and no other mix MUST yield a Hardmode big win.

| Big win | When | What it keeps |
|---|---|---|
| Hardmode board | the player's place among the public players' Hardmode totals and their own is 10 or better | the place and the combined Hardmode pool |
| Hardmode title | the combined Hardmode pool crossed one of the [P.B] rungs (see TITLE-004) | the highest rung crossed and the combined Hardmode pool |

#### Scenario: Hardmode switched off
- **GIVEN** PlayerTen has not switched Hardmode on, and their batch moved their combined Hardmode pool past the BRONZE rung
- **WHEN** the batch's big wins are picked
- **THEN** no Hardmode big win is kept

#### Scenario: Hardmode switched on
- **GIVEN** PlayerTen has switched Hardmode on, and their batch moved their combined Hardmode pool past the BRONZE rung
- **WHEN** the batch's big wins are picked
- **THEN** a Hardmode title big win is kept for that rung

### Requirement: BIGWIN-007 A batch keeps its four most impressive big wins
A batch MUST keep at most four big wins, chosen and listed in the order of the table; within one row, a win with a
smaller share of players MUST come first, then one with a smaller number - a better place, an earlier pass in a
folder, or a lower tier, so a Folder progress at 60% comes before one at 80% - and otherwise the order they were found
in.

| Order | Big wins |
|---|---|
| 1 | titles, ladder spans and Hardmode titles (see BIGWIN-004 and BIGWIN-006) |
| 2 | a PUMBILITY level crossed (see BIGWIN-005) |
| 3 | Folder cleared |
| 4 | Folder progress |
| 5 | among the first passes in a folder |
| 6 | top PUMBILITY score and Hardmode board |
| 7 | rare Perfect Game |
| 8 | among the best of your peers |

#### Scenario: a big batch
- **GIVEN** PlayerEleven's batch earned two titles, cleared the S21 folder, holds a top PUMBILITY score at place 4 and a rare Perfect Game
- **WHEN** the batch's big wins are picked
- **THEN** the two titles, Folder cleared for S21 and the top PUMBILITY score are kept, in that order
- **AND** the rare Perfect Game is not kept

### Requirement: BIGWIN-008 Keeping a batch's big wins is announced once
When a batch's big wins are newly kept, PIU Scores MUST publish `PlayerHighlightsStoredEvent` once, as the table says;
a batch that keeps nothing, and a capture delivered again for a batch already kept, MUST publish nothing. The event
MUST NOT carry the big wins themselves.

| `PlayerHighlightsStoredEvent` field | Value |
|---|---|
| `EventId` | the captured batch |
| `UserId` | the player |
| `Mix` | the batch's mix |
| `OccurredAt` | when the batch was announced |

#### Scenario: a batch kept for the first time
- **GIVEN** PlayerOne's Phoenix 2 batch holds a big win and has not been kept before
- **WHEN** its big wins are kept
- **THEN** `PlayerHighlightsStoredEvent` is published once with that batch, PlayerOne and Phoenix 2

### Requirement: BIGWIN-009 A community's feed holds the wins of its members at the time
When `PlayerHighlightsStoredEvent` is published, the batch's big wins MUST be offered to every community the winner is
a member of at that moment, on that mix, and to no community they join later. A private winner's big wins MUST be read
only by members of a community or a place they share. A public winner's MUST be read by members of a community they
share and, on the Communities pages, by every signed-in player whose profile is public. A win offered to several
communities a reader shares with the winner MUST reach that reader once. A winner who leaves a community MUST NOT take
back the wins already offered to it; deleting a community MUST remove everything offered to it (see MEMBERS-015). A
failure while offering a win MUST NOT affect anything else: the win is then missing from the community feeds.

#### Scenario: joining after the win
- **GIVEN** PlayerTwelve's big win was kept on Monday, and on Tuesday they join the community Example Crew
- **WHEN** a member of Example Crew reads its feed on Wednesday
- **THEN** Monday's big win is not in it

#### Scenario: a win in two shared communities
- **GIVEN** PlayerTwelve and PlayerThirteen are both members of Example Crew and Sample Club, and PlayerTwelve has one kept big win
- **WHEN** PlayerThirteen reads the feed of both communities together
- **THEN** PlayerTwelve's big win appears once

#### Scenario: a public reader who is not a member
- **GIVEN** PlayerFourteen is public and signed in, and not a member of Example Crew, where PlayerTwelve, public, has a kept big win
- **WHEN** they open Example Crew's page
- **THEN** they see PlayerTwelve's big win

#### Scenario: a private winner
- **GIVEN** PlayerFifteen, private, is a member of Example Crew and has a kept big win
- **WHEN** PlayerFourteen, who is not a member, opens Example Crew's page
- **THEN** PlayerFifteen's big win is not shown

### Requirement: BIGWIN-010 A rivals feed holds the kept wins of the players you rival
A rivals feed MUST hold the kept big wins, on the mix asked for, of every PIU Scores player the reader rivals, read
when the feed is read, so a rival added today brings at once every big win they still have kept (see BIGWIN-012). A
board-only rival (see RIVAL-002) MUST bring no big wins. A visitor who is not signed in MUST receive an
empty rivals feed.

#### Scenario: a rival added today
- **GIVEN** PlayerFifteen kept a big win ten days ago, and PlayerSixteen adds PlayerFifteen as a rival today
- **WHEN** PlayerSixteen reads their rivals feed
- **THEN** PlayerFifteen's big win from ten days ago is in it

### Requirement: BIGWIN-011 A feed shows newest first, under the winner's current name
Both feeds MUST be read newest first, by when each batch was announced, each big win under the winner's current name
and the avatar they wear (see AVATAR-002) however long ago it was kept; a win whose player's account has been deleted
MUST NOT be shown. How many of the newest a feed lists is the feed's own.

#### Scenario: a rename
- **GIVEN** PlayerSeventeen kept a big win a week ago and has since renamed themselves PlayerEighteen
- **WHEN** a rival reads their rivals feed
- **THEN** the week-old big win shows under PlayerEighteen

### Requirement: BIGWIN-012 Big wins are kept for 30 days and purged every Sunday
Where recurring jobs are not parked (`PreventRecurringJobs`), `purge-player-highlights` MUST run every Sunday at
09:00 UTC, and each run MUST delete every kept big win, and everything offered to a community from it, whose batch was
announced more than 30 days before the run. The feeds MUST NOT hide a win by its age between runs, so a big win MUST
stay readable by the feeds for at least 30 days and at most 37, unless BIGWIN-013 takes it out sooner. A run that
finds nothing older MUST change nothing.

#### Scenario: the Sunday purge
- **GIVEN** PlayerOne's big win was announced at 12:00 UTC on 2026-10-26
- **WHEN** `purge-player-highlights` runs at 09:00 UTC on Sunday 2026-11-29
- **THEN** that big win is deleted
- **AND** it no longer appears in any community feed or rivals feed

#### Scenario: a win not yet 30 days old
- **GIVEN** PlayerOne's big win was announced at 12:00 UTC on 2026-10-31
- **WHEN** `purge-player-highlights` runs at 09:00 UTC on Sunday 2026-11-29
- **THEN** that big win is kept until the next Sunday's run

### Requirement: BIGWIN-013 What else takes a big win out of the feeds
A kept big win MUST leave the feeds before its 30 days only as the table says.

| What happens | Effect on the player's kept big wins |
|---|---|
| the player's account is purged (see PURGE-004) | every one is deleted, from both feeds |
| the player deletes "Community memberships" on Your Data: Delete (see CMTY-015) | every one leaves every community feed, and stays in rivals feeds |
| the player undoes the session a big win came from | none: it stays in both feeds |
| the player deletes "Best scores", "Play history" or "Session roundups & highlights" on Your Data: Delete (see DELDATA-005) | none: they stay in both feeds |

#### Scenario: an undone session
- **GIVEN** PlayerNineteen's session yielded a rare Perfect Game big win yesterday
- **WHEN** they undo that session
- **THEN** the rare Perfect Game stays in their communities' feeds and their rivals' feeds

### Requirement: BIGWIN-014 Backfill Highlights copies big wins the community feeds still hold
On the admin home, which is for the maintainer (see NAV-017), Backfill Highlights MUST copy into the player's kept big
wins each batch's big wins that a community's feed still holds in its own copy and that are not kept for the player
yet, taking each batch once however many communities hold it. A copy in an older shape, one that cannot be read, one
with no big win and one on a mix PIU Scores does not know MUST be skipped. A copy MUST NOT be offered to the
communities again or announced, and a second run MUST change nothing.

#### Scenario: nothing left to copy
- **GIVEN** no community's feed holds a copy of its own of any big win
- **WHEN** the maintainer chooses Backfill Highlights
- **THEN** the page says "Copying existing highlights into the new feed store."
- **AND** no big win is added
