---
prefix: PURGE
claims:
  jobs: [process-account-purges]
  events: [AccountPurgeStartedEvent]
---
# Account purge - permanently deleting merged-away and deleted accounts

## Purpose

Two things end an account: a merge keeps one account and leaves the other behind, and a player can delete their own
account on Your Data: Delete. Neither deletes anything on the spot. The account is hidden at once and given a
deletion date - thirty days after a merge, seven days after a deletion request - and the daily
`process-account-purges` job does the deleting once that date has passed. This spec holds the purge itself: which
accounts it takes and when, the announcement every part of PIU Scores answers by deleting its own data about the
account, what is deleted and what outlives the account, the repeated passes, the removal of the account itself once a
week is over and its scores are gone, and what becomes of scores a removed account left behind; where an area's own
spec states its part of the deletion, the table in PURGE-004 cites it. What a merge moves to the account kept and its
undo (see MERGE-015), how a deletion is asked for and cancelled (see DELDATA-013, DELDATA-016), and the refusal to
delete an account that created a community it has not handed over (see DELDATA-011) belong to the merge and
delete-my-data specs. PIU Scores takes back the Discord title roles a purged account was granted; Discord's own
behavior is not described here.

## Requirements

### Requirement: PURGE-001 Which accounts the purge takes
The purge MUST take exactly the accounts in the table, from the first run of `process-account-purges` at or after the
account's deletion date, and MUST NOT take an account whose merge was undone or whose deletion was cancelled before
that run comes to it.

| The account | Its deletion date | Taken while |
|---|---|---|
| the account a merge did not keep | the date `/Account` gives in "Merged account data is deleted on {0}" (see MERGE-014), thirty days after the merge | the merge has not been undone and the account has not yet been removed (see PURGE-008) |
| an account its player asked to delete | the date the account's deletion notice gives (see DELDATA-015), seven days after the request | the deletion has not been cancelled and the account has not yet been removed (see PURGE-008) |

#### Scenario: a merge past its date
- **GIVEN** PlayerTwo merged a second account into theirs on 2026-10-01 at 09:00 UTC, and the merge was never undone
- **WHEN** `process-account-purges` runs at 11:30 UTC on 2026-10-31
- **THEN** the purge takes the account PlayerTwo did not keep

#### Scenario: a deletion cancelled in time
- **GIVEN** PlayerFour's deletion date is 2026-11-09 at 14:00 UTC, and they cancelled the deletion at 16:00 UTC that day
- **WHEN** `process-account-purges` runs at 11:30 UTC on 2026-11-10
- **THEN** PlayerFour's account is not taken, and none of its data is deleted

#### Scenario: a deletion cancelled while the run is at work
- **GIVEN** a run is at work on the accounts before PlayerTwentyThree's, whose deletion date has passed
- **WHEN** PlayerTwentyThree cancels their deletion before the run comes to their account
- **THEN** their account is not taken, and none of its data is deleted

### Requirement: PURGE-002 The purge runs once a day, at 11:30 UTC
Where recurring jobs are not parked (`PreventRecurringJobs`), `process-account-purges` MUST run every day at
11:30 UTC (see JOBS-002), and each run MUST make one pass over every account PURGE-001 takes: first the accounts
their players asked to delete, then the ones merged away, each kind in the order of its deletion dates, oldest first.
A pass that fails MUST NOT keep the run from the accounts after it, and the account it failed on MUST have its next
pass on the next run. An account's first pass MUST be the first run at or after its deletion date, so the deleting
MUST begin up to a day after the date the page gave. A run by hand from the job dashboard (see JOBS-007) MUST make the
same pass at once.

#### Scenario: a date that falls after the morning run
- **GIVEN** recurring jobs are not parked, and PlayerSix's deletion date is 2026-11-09 at 14:00 UTC
- **WHEN** `process-account-purges` runs at 11:30 UTC on 2026-11-09
- **THEN** PlayerSix's account is not taken
- **AND** its first pass is the run at 11:30 UTC on 2026-11-10

#### Scenario: a pass that fails
- **GIVEN** the deletion dates of PlayerThree and PlayerFive have passed, PlayerThree's first, and PlayerThree's sign-in data cannot be deleted
- **WHEN** `process-account-purges` runs at 11:30 UTC on 2026-11-10
- **THEN** PlayerFive's account has its pass
- **AND** PlayerThree's account has its next pass at 11:30 UTC on 2026-11-11

#### Scenario: who goes first
- **GIVEN** an account merged away was due on 2026-10-31, and PlayerSeven's own deletion on 2026-11-09
- **WHEN** `process-account-purges` runs at 11:30 UTC on 2026-11-10
- **THEN** PlayerSeven's account has its pass before the one merged away

### Requirement: PURGE-003 Each pass announces the purge and deletes the sign-in data
Each pass over an account MUST publish `AccountPurgeStartedEvent` naming it, and MUST delete the account's data in the
table; every area of PIU Scores that keeps data about a player MUST answer the event by deleting its own (see
PURGE-004).

| `AccountPurgeStartedEvent` field | Value |
|---|---|
| `RetiredUserId` | the account being purged, whether it was merged away or deleted by its player |

| Deleted by the pass itself |
|---|
| every sign-in method the account holds: Discord, Google, Facebook and PIUGAME |
| its personal API token |
| the choices kept on the account (see ACCOUNT-014) |
| its Favorites and To Do lists (see CHARTS-021) |
| what PIU Scores needs to unlock a PIUGAME login a device remembers for the account (see IMPORT-015), so no device can use one again |

#### Scenario: the first pass
- **GIVEN** PlayerEight's account is taken on its first pass, and it signs in with Discord and holds a personal API token
- **WHEN** the pass runs
- **THEN** `AccountPurgeStartedEvent` is published naming PlayerEight's account
- **AND** a Discord sign-in with that Discord account no longer reaches PlayerEight's account
- **AND** PlayerEight's personal API token no longer works

### Requirement: PURGE-004 What each pass deletes, area by area
On each `AccountPurgeStartedEvent`, each area in the table MUST delete what the table gives for the account named,
on every mix and every season, and MUST NOT delete any other account's data beyond what the table names: the
relationships it deletes from both ends, and what other players left on the account's own comments and tools.

| Area | What is deleted |
|---|---|
| Scores | every record on every mix and season, its per-score stats, every legacy record, the whole play history and every stored session |
| Player numbers | every number kept for the account (see NUMBERS-002), and the figures kept of it on Monday (see NUMBERS-009) |
| Ratings and titles | rating history, ratings and stats on every mix, titles earned, the highest title, folder levels, the stored Phoenix Recap and feedback on Suggested Charts |
| Highlights | every session highlight and milestone (see HILITE-020), and every big win in the highlight feeds |
| Weekly Charts and Daily Step | every entry and placement (see WEEKLY-023) |
| Tier lists | every chart difficulty vote, co-op difficulty vote and preference vote |
| Communities | every membership, every highlight the account put in a community's feed, the record of its Discord title roles, and its choice to take no title roles from a community |
| Rivals | every rival the account holds and every rival holding it, every block it made and every block made against it, and its invite code |
| Chart comments | the account's comments, replies and personal notes with every edit and translation of them, every vote it cast and every vote cast on what it wrote except a comment PURGE-005 keeps, every report it filed and every report on what it wrote, its mutes, its comments kept from a deleted community and its agreement to the comment rules; queued translations of its words are discarded |
| Community Tools | every tool the account made, whole, with its keys, invite codes, shares, deliveries and activity (see SHARE-012); its shares with tools and its blocks of tools, its choice of sharing with all tools, and every webhook delivery carrying its data |
| Tournaments and March of Murlocs | every tournament session, registration, staff role, photo verification and qualifier entry, and every March of Murlocs session with its charts |
| Official imports | every import in the account's import history, and every row the account added to a PIU Scores Supplemented board |
| Chart Randomizer | its draws and its saved settings |
| Home page | every page and every widget on it |

#### Scenario: a purged rival
- **GIVEN** PlayerTen holds PlayerEleven as a rival, and PlayerEleven's account is purged
- **WHEN** the purge's first pass runs
- **THEN** PlayerEleven is no longer on PlayerTen's rivals
- **AND** PlayerTen's own rivals and scores are untouched

### Requirement: PURGE-005 What outlives a purged account
A purge MUST leave in place, or change as the table says, each thing in the table, and MUST NOT delete it.

| Kept | What the purge does to it |
|---|---|
| a community the account created | nothing; the community and its other members stay |
| an official board player the account was linked to | the link to the account is removed; the board player and the official boards' own rows stay |
| a comment of the account's that has any reply, its own replies included | it stays in its thread as a deleted comment (see COMMENT-017) with no author and no words, with the votes cast on it; every other account's reply stays and the account's own replies go |
| a community seat the purged account granted to another member | that member keeps it; only the record of who granted it is cleared |
| a mute the account imposed as a community moderator | it stays on the muted player |
| a ban that keeps the account from making tools | it stays |

#### Scenario: an answered comment
- **GIVEN** PlayerTwelve commented on Conflict S20 and PlayerThirteen replied to that comment
- **WHEN** PlayerTwelve's account has its first pass
- **THEN** Conflict S20's thread still holds PlayerThirteen's reply under a comment with no author and no words

### Requirement: PURGE-006 Discord title roles are taken back before the community data goes
On each pass, the account's Discord title roles MUST be taken back from every community server that granted them
before the account's community data is deleted. A pass that cannot take a role back from a server MUST still delete
the community data and the rest of the account's data, MUST NOT stop the purge, and MUST forget that grant with the
rest, so no later pass takes that role back.

#### Scenario: a server that answers
- **GIVEN** PlayerFourteen holds a title role in Example Club's Discord server through PIU Scores
- **WHEN** their account's first pass runs
- **THEN** the role is taken back from their Discord account in that server
- **AND** their Example Club membership is gone by the end of the pass

#### Scenario: Discord is down
- **GIVEN** PlayerFourteen holds a title role in Example Club's Discord server, and Discord cannot be reached
- **WHEN** their account's first pass runs
- **THEN** their Example Club membership and the rest of their data are deleted
- **AND** no pass takes the role back

### Requirement: PURGE-007 The pass repeats daily until the account is removed
Every run of `process-account-purges` from an account's deletion date until the account is removed (see PURGE-008)
MUST make a whole pass over it again, announcing `AccountPurgeStartedEvent` each time, so that an area whose deletion
did not finish on one pass MUST finish it on a later one. What a pass deleted MUST stay deleted however the pass ends,
so the next one carries on from there, and a pass over data an earlier pass already deleted MUST change nothing. The
scores MUST be deleted one account at a time and in small pieces, with a rest after each piece as long as the piece
took, so that people can use the site meanwhile.

#### Scenario: a pass cut short
- **GIVEN** PlayerSixteen's first pass ran on 2026-11-10, and the site restarted before their chart comments were deleted
- **WHEN** `process-account-purges` runs at 11:30 UTC on 2026-11-11
- **THEN** PlayerSixteen's chart comments are deleted
- **AND** nothing an earlier pass deleted is touched again

#### Scenario: a pass cut short among the scores
- **GIVEN** PlayerSeventeen had 3,000 records, and the site restarted in their first pass when 1,200 of them were deleted
- **WHEN** `process-account-purges` runs at 11:30 UTC the next day
- **THEN** the 1,800 records left are deleted

### Requirement: PURGE-008 The account is removed after a week, once its scores are gone
The first run of `process-account-purges` at or after seven days past the account's deletion date that finds nothing
left of the account's scores, as the Scores row of PURGE-004 lists them, MUST make one last pass (see PURGE-003) and
remove the account itself, after which no run takes it again. An account with any of its scores left MUST have its pass
and stay, however long its week has been over.

| Day of the run, counted from the deletion date | What the run does |
|---|---|
| before the deletion date | nothing to the account |
| the first run at or after the deletion date, and each run in the seven days after it | a pass (see PURGE-003) |
| each run at or after seven days past the deletion date | a pass, then the account is removed if none of its scores are left |
| any run after the account is removed | nothing, unless it left scores behind (see PURGE-011) |

#### Scenario: the week ends
- **GIVEN** recurring jobs are not parked, PlayerSix's deletion date is 2026-11-09 at 14:00 UTC, and an earlier pass deleted the last of their scores
- **WHEN** `process-account-purges` runs at 11:30 UTC on 2026-11-17
- **THEN** a last pass runs and PlayerSix's account is removed
- **AND** PlayerSix's account is never taken again

#### Scenario: scores left when the week ends
- **GIVEN** PlayerNineteen's deletion date passed eight days ago, and 300 of their plays are left
- **WHEN** `process-account-purges` runs
- **THEN** a pass runs, and PlayerNineteen's account is not removed
- **AND** the first run after that to find none of their scores left removes it

#### Scenario: a first run late in the week
- **GIVEN** recurring jobs are parked, PlayerEighteen's deletion date passed ten days ago, and they never recorded a score
- **WHEN** the maintainer runs `process-account-purges` by hand
- **THEN** that one run makes a single pass over PlayerEighteen's account and removes it

### Requirement: PURGE-009 A merge stays undoable until its account's first pass
A merge MUST stay undoable by the account kept (see MERGE-015) until the account it left behind has its first pass,
the deletion date having passed or not, and MUST NOT be undone once that pass has begun, whether or not it finished.

#### Scenario: undoing after the date, before the run
- **GIVEN** PlayerTwenty's merge reached its deletion date at 09:00 UTC on 2026-10-31
- **WHEN** PlayerTwenty undoes the merge at 10:00 UTC that day
- **THEN** the merge is undone, and the 11:30 UTC run does not take the account PlayerTwenty had left behind

#### Scenario: undoing after the first pass
- **GIVEN** the account PlayerTwenty left behind had its first pass at 11:30 UTC on 2026-10-31
- **WHEN** PlayerTwenty tries to undo the merge
- **THEN** the merge is not undone

#### Scenario: undoing after a first pass that failed
- **GIVEN** the first pass of the account PlayerTwentyOne left behind began at 11:30 UTC on 2026-10-31 and failed halfway
- **WHEN** PlayerTwentyOne tries to undo the merge
- **THEN** the merge is not undone

### Requirement: PURGE-010 Nothing a pass deleted comes back
Data a pass has deleted MUST NOT come back: a merge MUST NOT be undone once its account's first pass has begun (see
PURGE-009), and a sign-in with a sign-in method the purged account held MUST reach the account the table gives, never
the purged one.

| The purged account | A sign-in, after its first pass, with a method it held |
|---|---|
| the account a merge did not keep | reaches the account kept, which the merge gave that method (see MERGE-010) |
| an account its player asked to delete | makes a new private account (see SIGNIN-005) |

#### Scenario: signing in again after a deletion
- **GIVEN** PlayerTwentyTwo's account, which signed in with Discord, had its first pass yesterday
- **WHEN** they sign in with that Discord account
- **THEN** a new private account is created for them and they land on `/Setup`
- **AND** none of the old account's records are on it

### Requirement: PURGE-011 Scores a removed account left behind are deleted
Each run of `process-account-purges` MUST also look for scores left under the id of every account an earlier run
removed, whether it was merged away or deleted by its player, and MUST publish `AccountPurgeStartedEvent` for each
account that has any, so that every area deletes what it still keeps of it (see PURGE-004). It MUST NOT publish it for
an id an account still has.

#### Scenario: plays left behind
- **GIVEN** PlayerTwentyFour's account was removed on 2026-09-14, and 900 of its plays were left behind
- **WHEN** `process-account-purges` runs at 11:30 UTC on 2026-11-10
- **THEN** `AccountPurgeStartedEvent` is published naming that account
- **AND** the 900 plays are deleted

#### Scenario: an account that is there again
- **GIVEN** the maintainer put PlayerTwentyFive's account back after it was removed, and it holds records
- **WHEN** `process-account-purges` runs
- **THEN** `AccountPurgeStartedEvent` is not published for it, and its records stay
