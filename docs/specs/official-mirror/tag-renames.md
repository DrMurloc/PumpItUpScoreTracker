---
prefix: RENAME
claims:
  events: [OfficialPlayerRenamedEvent]
---
# Tags that left the boards - renamed official players and the history merge

## Purpose

A player who renames on the official PIU site turns up on its boards under a new board tag, and nothing the site
shows ties the new tag to the old one. Each week the weekly import explains every tag that left the official boards:
it looks for a tag that arrived carrying the same scores, merges a conclusive match into one board player's history
on its own, and lists every vanished tag, merged or not, under `Tags that left the boards` on
`/Admin/OfficialLeaderboards`, where the maintainer accepts or dismisses what the evidence did not settle. A merge is
announced so that what stored the old tag can follow it. The official site's behavior is not described here, and the
weekly import itself (see SWEEP-003), the week's highlights and the rest of the admin page (see SWEEP-017) have their
own specs.

## Requirements

### Requirement: RENAME-001 Each week worked out explains the tags that left
The weekly import MUST explain the vanished tags of a mix (see RENAME-002) each time a run works out its week (see
SWEEP-003) - a run that reads the boards, or a failed run the maintainer finishes (see SWEEP-015) - comparing the week
with the mix's previous sealed week, and MUST NOT do so for a baseline week (see SWEEP-013). It MUST read only the
official reading of both weeks: rows PIU Scores players were folded in with MUST NOT count as a tag being on a board,
leaving one, or arriving. `Rebuild weekly highlights` MUST NOT explain any tags.

#### Scenario: a folded-in row is not a tag on the boards
- **GIVEN** BOARDONE#1234 is linked to no PIU Scores account, and BOARDTWO#5678 held only rows PIU Scores players were folded in with last week
- **WHEN** BOARDONE#1234 leaves the boards and BOARDTWO#5678 now holds its eight scores exactly on the official boards
- **THEN** BOARDTWO#5678 is BOARDONE#1234's candidate

### Requirement: RENAME-002 Which tags are explained
A board tag MUST be explained as having left the boards when, on the mix, it held a row on at least five chart boards
in the previous sealed week and holds a row on no board at all this week, chart or rating alike. A tag still holding
any row this week, or that held fewer than five chart-board rows the week before, MUST NOT be explained.

| Last week | This week | Explained |
|---|---|---|
| rows on 5 or more chart boards | no row on any board | yes |
| rows on 5 or more chart boards | a row on a PUMBILITY board only | no |
| rows on 4 chart boards | no row on any board | no |

#### Scenario: a PUMBILITY row keeps a tag on the boards
- **GIVEN** BOARDONE#1234 held rows on eight chart boards last week
- **AND** this week it holds no chart-board row but a row on the PUMBILITY board
- **WHEN** the weekly import works out this week
- **THEN** BOARDONE#1234 is not listed under `Tags that left the boards`

### Requirement: RENAME-003 Who can be the vanished tag's candidate
A candidate MUST be a tag that holds a row this week on one of the chart boards the vanished tag held, and held a row
on no board at all the week before. A tag MUST NOT be a candidate when either of these holds:

| Disqualified when | Because |
|---|---|
| on any board both tags hold, its score this week is lower than the vanished tag's score last week | a board player's scores on the boards only rise |
| the vanished tag is linked to a PIU Scores account and the candidate is linked to a different one | two accounts are two players |

#### Scenario: one lower score rules a candidate out
- **GIVEN** BOARDONE#1234 left the boards holding rows on eight chart boards
- **AND** BOARDTWO#5678 arrived on all eight, matching seven scores exactly and lower on the eighth
- **WHEN** the weekly import works out this week
- **THEN** BOARDTWO#5678 is not BOARDONE#1234's candidate

#### Scenario: a tag already on the boards is no candidate
- **GIVEN** BOARDTWO#5678 held a row on one chart board last week
- **WHEN** BOARDONE#1234 leaves the boards and BOARDTWO#5678 now holds its eight scores exactly
- **THEN** BOARDTWO#5678 is not BOARDONE#1234's candidate

### Requirement: RENAME-004 The best candidate and the evidence kept for it
The vanished tag's candidate MUST be the one matching the most of its scores exactly, not counting perfect games
(1,000,000), then the one present on the most of its boards, and each vanished tag MUST keep the evidence in the
table. Whether the two tags wear the same avatar MUST be kept as evidence and MUST NOT decide a verdict.

| Evidence | What it counts |
|---|---|
| boards held | the chart boards the vanished tag held last week |
| boards present | the vanished tag's boards the candidate holds a row on this week |
| scores identical | those boards where the candidate's score equals the vanished tag's, below 1,000,000 |
| shared perfect games | those boards where both scores are 1,000,000 |
| next best candidate | the scores identical of the candidate ranked second |
| scores should still be ranking | boards the candidate is not on, holding rows this week, where the vanished tag's score would still place 20 or more places above the board's last row |
| avatar match | both tags wear an avatar, and it is the same one |

#### Scenario: a new avatar does not hide a rename
- **GIVEN** BOARDONE#1234 left the boards holding rows on eight chart boards
- **AND** BOARDTWO#5678 arrived on all eight with every score identical, wearing a different avatar
- **WHEN** the weekly import works out this week
- **THEN** BOARDTWO#5678 is BOARDONE#1234's candidate with 8 scores identical and no avatar match
- **AND** the verdict is conclusive

### Requirement: RENAME-005 The verdict
Each vanished tag MUST be given the first verdict in the table whose condition holds.

| Verdict | When | Heading on the admin page |
|---|---|---|
| vanished while still ranking | one or more scores should still be ranking | `Vanished while still ranking` |
| dropped off | no candidate | `Dropped off the boards` |
| conclusive | 5 or more scores identical, and at least five times the next best candidate's | `Conclusive, but not merged yet` while it waits, `Merged automatically` once settled |
| more than one candidate fits | 5 or more scores identical, and less than five times the next best candidate's | `More than one candidate fits` |
| possible rename | present on 3 or more of its boards, with at least 1 score identical | `Possible rename` |
| dropped off | anything else; the candidate is still named | `Dropped off the boards` |

#### Scenario: an absence mid-board goes to the maintainer
- **GIVEN** BOARDONE#1234's score on a 60-row board would still place eleventh this week, and nobody holds it there
- **AND** BOARDTWO#5678 arrived on its five other boards with every score identical
- **WHEN** the weekly import works out this week
- **THEN** the verdict is vanished while still ranking
- **AND** nothing is merged

#### Scenario: perfect games alone identify nobody
- **GIVEN** BOARDONE#1234 left six chart boards with a 1,000,000 on each
- **AND** BOARDTWO#5678 arrived on the same six with a 1,000,000 on each
- **WHEN** the weekly import works out this week
- **THEN** the verdict is dropped off, with 0 scores identical and 6 shared perfect games

#### Scenario: an overwhelming leader settles it
- **GIVEN** BOARDTWO#5678 matches 25 of BOARDONE#1234's scores exactly and the next best candidate matches 5
- **WHEN** the weekly import works out this week
- **THEN** the verdict is conclusive

### Requirement: RENAME-006 A vanished tag is listed once per candidate
Every vanished tag MUST be kept with its verdict and evidence, waiting for the maintainer until it is merged or
dismissed, which settles it. A vanished tag already kept on the mix with the same candidate, or with no candidate when
it has none, MUST NOT be kept again, whatever became of the first: a later week finding the same pair keeps the first
one's verdict and evidence.

#### Scenario: a pair found again
- **GIVEN** BOARDONE#1234 was kept last week with BOARDTWO#5678 as its candidate, and the maintainer dismissed it
- **WHEN** this week's import finds the same pair
- **THEN** no second BOARDONE#1234 is listed

### Requirement: RENAME-007 The weekly import merges conclusive renames itself, before the week's highlights
Each time it explains the tags that left (see RENAME-001), the weekly import MUST merge (see RENAME-008) every vanished
tag on the mix that is conclusive, names a candidate and is still waiting for the maintainer - those left from an
earlier week included - and mark each merged by the sweep unless the merge is refused (see RENAME-009). A merge that
fails MUST NOT stop the others or the week's seal. The merges MUST land before the week's highlights are worked out,
and the highlights MUST read the merged history, so a renamed tag carries its old history in: it is no debut, and its
rank change counts from the old tag's place.

#### Scenario: a merge an earlier week left undone
- **GIVEN** last week's import found BOARDONE#1234 conclusive with BOARDTWO#5678 and failed before merging it
- **WHEN** this week's import works out its week
- **THEN** BOARDONE#1234's history is merged onto BOARDTWO#5678
- **AND** the vanished tag reads "merged by the sweep"

#### Scenario: a renamed tag is no debut
- **GIVEN** BOARDTWO#5678 is BOARDONE#1234 under a new name, and the evidence is conclusive
- **WHEN** the weekly import works out this week
- **THEN** BOARDTWO#5678 appears in no debut of the week's highlights

### Requirement: RENAME-008 What a merge does
A merge MUST move the vanished tag's whole history onto its candidate, as the table says, a little at a time (see
RENAME-014), and MUST NOT be taken back: nothing restores the old tag once it is merged. The vanished tag stays listed
under `Tags that left the boards`, both tags named.

| What the vanished tag held | After the merge |
|---|---|
| a board row in a week the candidate holds no row on that board | moved to the candidate |
| a published row on a board where, the same week, the candidate holds only a row PIU Scores players were folded in with | moved to the candidate; the candidate's folded-in row is removed |
| any other row on a board the candidate also holds that week | removed; the candidate's row stays |
| the weekly highlights naming it, as the player or as the one dethroned | name the candidate |
| a link to a PIU Scores account | kept by the candidate when the candidate has none |
| the board player itself | removed |

#### Scenario: the week both tags were on one board
- **GIVEN** BOARDONE#1234 and BOARDTWO#5678 both hold a published row on the same chart board in one week
- **WHEN** BOARDONE#1234 is merged onto BOARDTWO#5678
- **THEN** that week's board holds BOARDTWO#5678's row alone
- **AND** BOARDONE#1234's rows from earlier weeks belong to BOARDTWO#5678

### Requirement: RENAME-009 A merge that cannot stand is refused
A merge MUST be refused, moving nothing, when either tag's board player is gone or the two are linked to
different PIU Scores accounts as it starts, and the vanished tag MUST then be marked dismissed and announce nothing. A
link made while a merge works MUST NOT stop it: the candidate keeps its own.

#### Scenario: the candidate was merged away first
- **GIVEN** BOARDONE#1234 waits with BOARDTWO#5678 as its candidate
- **AND** BOARDTWO#5678 has since been merged onto BOARDTHREE#9012
- **WHEN** the maintainer accepts BOARDONE#1234
- **THEN** nothing moves
- **AND** BOARDONE#1234 reads "dismissed"

### Requirement: RENAME-010 A merge is announced after it lands
A merge MUST publish `OfficialPlayerRenamedEvent`, carrying the mix, the old tag and the new tag, once the merge has
landed, whether the weekly import or the maintainer made it. A dismissal, a refused merge and a tag that left with no
merge MUST publish nothing: what stored a tag that left unmerged hears nothing of it. What a rival held on the old tag
becomes is RIVAL-016's.

| `OfficialPlayerRenamedEvent` field | Value |
|---|---|
| `Mix` | the mix the boards belong to |
| `OldTag` | the vanished tag |
| `NewTag` | the candidate it was merged onto |

#### Scenario: the maintainer's merge is announced
- **GIVEN** BOARDONE#1234 waits on Phoenix 2 as a possible rename of BOARDTWO#5678
- **WHEN** the maintainer accepts it
- **THEN** `OfficialPlayerRenamedEvent` is published with Phoenix 2, BOARDONE#1234 and BOARDTWO#5678

### Requirement: RENAME-011 The maintainer's list of tags that left the boards
`/Admin/OfficialLeaderboards`, the maintainer's alone (see NAV-017), MUST list under `Tags that left the boards` the
vanished tags of the page's mix - Phoenix 2 unless the maintainer picks Phoenix - every one still waiting for the
maintainer and the 200 most recently found of the rest. The list MUST be grouped under the headings of RENAME-005,
in the order of the table, each heading followed by its count in brackets and shown only when it holds one; within a
heading, those still waiting come first, newest first, then the rest, newest first.

| Heading, in order | Holds |
|---|---|
| `Vanished while still ranking` | vanished while still ranking |
| `Conclusive, but not merged yet` | conclusive, still waiting for the maintainer |
| `More than one candidate fits` | more than one candidate fits |
| `Possible rename` | possible rename |
| `Merged automatically` | conclusive, and settled |
| `Dropped off the boards` | dropped off |

| The mix has | The section says |
|---|---|
| no vanished tags | "No tags have left the boards since the last sweep." |
| vanished tags | "Every tag that vanished, including the ones that merged themselves. A rule that has stopped finding renames looks like a quiet week unless you can see all of it." |

#### Scenario: a merge the sweep left undone is not reported as done
- **GIVEN** BOARDONE#1234 is conclusive and still waiting because last week's merge failed
- **WHEN** the maintainer opens `/Admin/OfficialLeaderboards`
- **THEN** BOARDONE#1234 is listed under `Conclusive, but not merged yet`

### Requirement: RENAME-012 What each vanished tag shows
Each vanished tag MUST show its old tag, then "→" and its candidate when it has one, and the evidence of RENAME-004
joined by " · ", as the table says; one settled MUST also say what became of it: "merged by the sweep",
"merged by you" or "dismissed".

| Evidence | Shown |
|---|---|
| boards held | always, as "{0} boards held" |
| scores identical, of boards present | with a candidate, as "{0} of {1} scores identical" |
| shared perfect games | with a candidate and one or more, as "{0} shared perfect games" |
| next best candidate | with a candidate and one or more, as "next best candidate {0}" |
| avatar match | with a candidate and a match, as "avatar match" |
| scores should still be ranking | one or more, as "{0} scores should still be ranking" |

#### Scenario: a possible rename
- **GIVEN** BOARDONE#1234 held six chart boards and BOARDTWO#5678 is on three of them, one score identical
- **WHEN** the maintainer opens `/Admin/OfficialLeaderboards`
- **THEN** it reads "BOARDONE#1234 → BOARDTWO#5678" and "6 boards held · 1 of 3 scores identical"

### Requirement: RENAME-013 The maintainer accepts or dismisses what waits
A vanished tag still waiting for the maintainer MUST offer `Dismiss`, and MUST offer `Accept - merge history` only
when it names a candidate with at least one score identical. `Accept - merge history` MUST merge the vanished tag onto
its candidate (see RENAME-008), mark it merged by you and say "<old tag> → <candidate>"; `Dismiss` MUST mark it
dismissed and change nothing else. A settled vanished tag MUST offer neither, and accepting one that names no
candidate or is settled MUST merge nothing.

#### Scenario: a dropped-off tag sharing no score
- **GIVEN** BOARDONE#1234 is dropped off, its candidate BOARDTWO#5678 with 0 scores identical
- **WHEN** the maintainer opens `/Admin/OfficialLeaderboards`
- **THEN** BOARDONE#1234 offers `Dismiss` and no `Accept - merge history`

#### Scenario: dismissing a possible rename
- **GIVEN** BOARDONE#1234 waits as a possible rename of BOARDTWO#5678
- **WHEN** the maintainer presses `Dismiss`
- **THEN** BOARDONE#1234 reads "dismissed"
- **AND** both tags keep their own history

### Requirement: RENAME-014 A merge moves a little at a time, the newest week first
A merge MUST move the vanished tag's board rows in small pieces, the newest week first, each piece landing whole
together with the rows it removes, and MUST rest after each as long as the piece took, so that other work gets through.
The weekly highlights, the link and the board player MUST change with the last piece. A merge that a restart or an error
cuts off MUST keep the pieces that landed, so the candidate holds the newest part of the history and the vanished tag
still holds the older part; the vanished tag MUST go on waiting for the maintainer, and merging it again MUST carry on
from there. Only one merge MUST work at a time across the site, and none while a supplemented roll-up works (see
SUPPL-013): another waits, and does nothing when the tag it was asked for has been settled meanwhile.

#### Scenario: a merge cut off halfway
- **GIVEN** BOARDONE#1234 held rows in fourteen weeks, and a restart cut its merge onto BOARDTWO#5678 off when the newest nine had moved
- **WHEN** the maintainer accepts BOARDONE#1234 again
- **THEN** the rows of the other five weeks belong to BOARDTWO#5678 too
- **AND** BOARDONE#1234 reads "merged by you"
