---
prefix: CHECK
claims:
  jobs: [reset-deep-scans]
---
# Score check - Import and check, and the deep scan

## Purpose

An official import reads the newest part of a player's best scores, so a chart it never reached can stay missing
from PIU Scores and leave their PUMBILITY short of the official site's. The Score check panel on Import Scores
finds and adds those scores two ways. **Import and check** runs an official import, then counts the player's
passes on the official site level by level, grade by grade (or plate by plate where the site shows no grades),
against what PIU Scores holds, and re-reads every level that disagrees. A **deep scan** runs an official import,
then reads every page of the player's best scores with no count first: slower, and limited by a monthly allowance
per account, but the only way to find a score improved without changing grade or plate. Anything either finds is
saved as part of the same official import. This spec says when the panel's buttons work, what each run reads and
compares, what it can and cannot find, how the allowance is spent and refilled, and what the panel says. When an
official import may start (see IMPORT-010), what it reads from the official site (see IMPMAP-016) and how its
failures and history are shown (see IMPHIST-002) have their own specs. The official PIU site's behavior is not
described here.

## Requirements

### Requirement: CHECK-001 The Score check panel
Import Scores MUST show the Score check panel, headed "Score check", where IMPORT-003 places it: below the import
controls on Phoenix and Phoenix 2, and on no other mix. Before any run on the open page the panel MUST say "Find
scores PIUGAME has that never made it here, and add them.", and whenever no run from the panel is in progress it MUST
offer the two buttons Import and check and Deep scan, the deep scan's allowance under its own button (see CHECK-005),
and below them the sentence "A check counts your scores level by level. A deep scan reads every page instead —
slower, and the only way to find a score you improved without changing grade or plate."

#### Scenario: a Phoenix 2 player opens Import Scores
- **GIVEN** PlayerOne is signed in, and their mix in view is Phoenix 2
- **WHEN** they open Import Scores
- **THEN** below the import controls the Score check panel offers Import and check and Deep scan

#### Scenario: a Rise player opens Import Scores
- **GIVEN** PlayerOne's mix in view is Rise
- **WHEN** they open Import Scores
- **THEN** no Score check panel is shown

### Requirement: CHECK-002 The buttons need a password and a free page
The panel's buttons MUST use the PIUGAME password saved on this device when there is one, and otherwise the
username and password typed into the import form above. Both buttons MUST be disabled while neither exists and
while the page's own import is running, and Deep scan MUST also be disabled while the account has no deep scans
left (see CHECK-005); while a run started from the panel is running, the panel MUST show its progress in place of
the buttons (see CHECK-014).

| State of the page | Import and check | Deep scan |
|---|---|---|
| a password saved on this device, or a username and password typed | enabled | enabled while a deep scan is left |
| no saved password, and the username or the password blank | disabled | disabled |
| the page's Import is running | disabled | disabled |
| a run from the panel is running | not shown | not shown |

#### Scenario: nothing typed yet
- **GIVEN** PlayerOne has no PIUGAME password saved on this device and has typed nothing
- **WHEN** Import Scores renders the Score check panel
- **THEN** Import and check and Deep scan are both disabled

### Requirement: CHECK-003 Import and check and a deep scan are an official import that reads further
Import and check and a deep scan MUST each run one official import, as the Import button runs it, and then a second
pass that reads further, as the table says. Both passes MUST be one run: one session (see UNDO-001), one
announcement once the second pass has saved (see BATCH-007), scores saved only where they beat the record (see
BEST-003), and the player's Record broken scores as your best choice applied to both passes (see BEST-008). The run
MUST be recorded as an `Import and check` or a `Deep scan` (see IMPHIST-001). A check MUST run only when a player
presses one of the panel's buttons: an Import, from the page or anywhere else, MUST NOT run one.

| Button | First pass | Second pass |
|---|---|---|
| Import (on the page, not the panel) | the official import | none |
| Import and check | the official import | count every level (see CHECK-008 to CHECK-010), then re-read each level that disagrees (see CHECK-011) |
| Deep scan | the official import | read every page of the best scores, with no count (see CHECK-012) |

#### Scenario: a check finds a missing chart
- **GIVEN** PlayerOne's Phoenix best scores on PIU Scores lack one passed level 18 chart the official site holds, too far down their best scores for an Import to reach
- **WHEN** they press Import and check
- **THEN** the import's new scores and the level 18 score the re-read found are saved in one session
- **AND** one announcement carries all of them

### Requirement: CHECK-004 What a press checks before anything starts
A press MUST be checked in the order of the table, the first that applies deciding, and a refused press MUST show
its message on the page, start nothing, spend no deep scan and leave the panel's last result on screen. Whether an
official import may start, and the deep scan's exemption from the wait between imports, are IMPORT-010's.

| Order | Case | The message |
|---|---|---|
| 1 | Deep scan pressed with no deep scans left | "None left — next on {0}" |
| 2 | an official import is already running for the account (see IMPORT-010) | "An import is already running" |
| 3 | Import and check pressed while the wait after the last import on this mix lasts (see IMPORT-010) | "You can import again in {0} min.", the minutes left rounded up |
| 4 | the password saved on this device cannot be unlocked, or the official site refuses the sign-in | a message, and nothing starts |
| 5 | Deep scan pressed, and the account's last deep scan was spent by another press first | "None left — next on {0}" |
| - | none of these | the run starts (see CHECK-014) |

#### Scenario: a check inside the wait
- **GIVEN** PlayerOne's last Phoenix 2 import began a short while ago and the wait has not passed
- **WHEN** they press Import and check on Phoenix 2
- **THEN** the page says how many minutes are left before they can import again
- **AND** nothing starts

#### Scenario: the last deep scan, already running from another page
- **GIVEN** PlayerOne's Import Scores page showed "1 left this month" when it opened, and since then another of their open pages started a deep scan with it, which is still running
- **WHEN** they press Deep scan on the first page
- **THEN** the page says "None left — next on" and the first day of next month, not "An import is already running"

### Requirement: CHECK-005 Deep scans are limited per account each month
Each account MUST have a monthly allowance of deep scans, and a new account MUST start with the full allowance. A
deep scan MUST be spent only once its sign-in at the official site has succeeded, so a refused press (see CHECK-004)
costs nothing, and two presses racing for the account's last deep scan MUST spend it once and refuse the other.
Under Deep scan the panel MUST show "{0} left this month" while any are left and "None left — next on {0}" when none
are, the date being the first day of next month; the count MUST be read when the panel loads and updated by every
press.

#### Scenario: after the last deep scan
- **GIVEN** PlayerOne spent their last deep scan of November 2026, and it has finished
- **WHEN** they open Import Scores
- **THEN** Deep scan is disabled
- **AND** the panel shows "None left — next on" 2026-12-01, written as the page's language writes a short date

#### Scenario: a mistyped password
- **GIVEN** PlayerOne has one deep scan left, and types a password the official site refuses
- **WHEN** they press Deep scan
- **THEN** nothing starts
- **AND** the panel still shows "1 left this month"

### Requirement: CHECK-006 The allowance refills on the first of each month
Where recurring jobs are not parked (`PreventRecurringJobs`), `reset-deep-scans` MUST run at 00:00 UTC on the first
day of each month, and each run MUST set every account's deep scans to the full allowance: an allowance left unused
MUST NOT roll over.

#### Scenario: an unused month
- **GIVEN** PlayerOne spent no deep scans in October 2026
- **WHEN** `reset-deep-scans` runs at 00:00 UTC on 2026-11-01
- **THEN** PlayerOne has the full allowance for November, and no more

### Requirement: CHECK-007 A deep scan the site has no room for ends at once, already spent
PIU Scores MUST run only a limited number of deep scans at once across the site. A deep scan that starts when none
is free MUST read nothing more from the official site, open no session and start no wait before the next import on
the mix, and MUST end with the error "Another deep scan is running — try again in a few minutes" on Import Scores,
recorded as IMPHIST-002 says; the deep scan it spent MUST NOT be given back.

#### Scenario: no room for another deep scan
- **GIVEN** the site is running as many deep scans as it allows, and PlayerOne has two deep scans left
- **WHEN** PlayerOne's deep scan starts
- **THEN** Import Scores shows "Another deep scan is running — try again in a few minutes"
- **AND** PlayerOne has one deep scan left

### Requirement: CHECK-008 What a check counts on the official site
Import and check MUST read the official site's play data page for the mix once with no level, to learn which levels
it offers, and then once for each level offered, reading each page as the table says, every count read as a count of
passes.

| Source field on the play data page | Read as | Dropped, defaulted or filtered |
|---|---|---|
| the `lv` select's option values, on the page with no level | the levels compared, in the order the page lists them, `27over` and `coop` among them | the whole-page value and `10over` are read but never counted, since they overlap the levels |
| the `clear_w` headline's first number, as in `2,776/3,646` | the level's passes | where the page has no headline: on Phoenix 2 the largest tile count, on Phoenix 0 |
| a `play_log_btn` tile's `t_num` count, where `data-division` is `grade` | the passes at the grade its `data-type` names (`SSS_PLUS` to `F`) | on Phoenix 2 each count less the count of the tile before it; a tile with no number or no `data-type` is dropped |
| any other `play_log_btn` tile's `t_num` count | the passes at the plate its `data-type` names (`pg` to `rg`) | on Phoenix 2 reduced the same way; on Phoenix taken as it is |
| the best-score list's total, read only when the lowest level offered is above 1 | the passes below the lowest level offered: that total less the passes at every level the page offers | kept only when above 0; never split by grade or plate |
| the PUMBILITY page's total | read, never compared | - |

#### Scenario: Phoenix below level 10
- **GIVEN** PlayerOne's Phoenix play data page offers levels from 10, their best-score list totals 2,851 charts, and the levels offered count 2,700 passes
- **WHEN** Import and check counts their Phoenix account
- **THEN** the official side holds 151 passes below level 10

### Requirement: CHECK-009 What a check counts on PIU Scores
Import and check MUST count the player's records on the mix, read after the run's first pass has saved, into the
official site's levels as the table says, each counted record adding one pass, one at its letter grade on the mix
being checked, and one at its plate when it has one.

| A record | Counted in |
|---|---|
| a broken record, a record with no score, or one on a chart the mix does not hold | nothing |
| on a CO-OP chart, at any level | `coop` |
| at a level above the highest level offered | `27over` when offered, otherwise with the levels below the lowest |
| at a level below the lowest level offered | the levels below the lowest |
| at any other level | its own level |

#### Scenario: broken records are not passes
- **GIVEN** PlayerOne holds 40 passing records and 3 broken ones on Phoenix 2 level 20 charts
- **WHEN** Import and check counts their Phoenix 2 account
- **THEN** level 20 counts 40 passes on PIU Scores

### Requirement: CHECK-010 A level is re-read when the official site has more of it
Import and check MUST compare the two counts level by level, never on the account's whole total, and MUST mark each
level to be re-read or not as the table says. The spread compared MUST be the grades where the official site's level
shows any grade counts, and the plates where it shows none; it MUST be compared only where the passes agree.

| At a level | Re-read |
|---|---|
| the official site counts more passes than PIU Scores | yes |
| the passes agree, and the official site counts more passes at some grade (or plate) than PIU Scores | yes |
| PIU Scores counts more passes than the official site | no |
| the passes agree, and no grade (or plate) has more on the official site | no |

#### Scenario: totals that hide two gaps
- **GIVEN** PlayerOne's Phoenix account and PIU Scores both count 2,851 passes, but the official site has one more at level 18 and PIU Scores one more below level 10
- **WHEN** Import and check compares them
- **THEN** level 18 is marked to be re-read

#### Scenario: a score that crossed a grade
- **GIVEN** both sides count 12 passes at Phoenix 2 level 22, and the official site has one more at `SS` and one fewer at `S_PLUS`
- **WHEN** Import and check compares them
- **THEN** level 22 is marked to be re-read

### Requirement: CHECK-011 A check re-reads each marked level, whole
Import and check MUST re-read every level marked to be re-read (see CHECK-010) by reading the player's best-score list
at that level as IMPMAP-016 reads it, and MUST save what it finds that beats the record (see BEST-002); the levels
below the lowest level offered MUST NOT be re-read, since the best-score list cannot be read for them. A level MUST be
read whole, and once, however many of its counts differ. When no level is to be re-read, the check MUST read nothing
more from the official site.

#### Scenario: an account that agrees
- **GIVEN** no level of PlayerOne's Phoenix 2 account is marked to be re-read
- **WHEN** Import and check finishes counting
- **THEN** no level is re-read

#### Scenario: only the levels below 10 differ
- **GIVEN** PlayerOne's Phoenix counts differ only below level 10
- **WHEN** Import and check finishes counting
- **THEN** no level is re-read

### Requirement: CHECK-012 A deep scan reads every page of the best scores
A deep scan MUST count nothing, and MUST read the player's whole best-score list on the mix as IMPMAP-016 reads it,
from its first page until a page adds no score not already read, a score seen again (the same song, chart type,
level, score and date) counting once, and MUST save what it finds that beats the record (see BEST-002).

#### Scenario: a deep scan on a clean account
- **GIVEN** no level of PlayerOne's Phoenix account would be marked to be re-read
- **WHEN** their deep scan's second pass runs
- **THEN** it reads every page of their Phoenix best scores

### Requirement: CHECK-013 What each run can find
Each run MUST find, and add, a gap between PIU Scores and the official site as the table says. A run MUST NOT
compare PUMBILITY with the official site's, and MUST NOT change or remove a score PIU Scores holds that the official
site lacks.

| A gap | Import and check | Deep scan |
|---|---|---|
| a passed chart PIU Scores lacks, at a level the play data page offers | finds it when its level is re-read (see CHECK-010) | finds it |
| a passed chart PIU Scores lacks below the lowest level the play data page offers | never finds it | finds it |
| a score PIU Scores holds below a better grade, or plate, it has since reached, at a level the play data page offers | finds it when its level is re-read | finds it |
| a score improved without changing grade or plate | finds it only when its level is re-read for another gap | finds it |
| a broken best PIU Scores lacks, where Record broken scores as your best applies (see BEST-008) | finds it only when its level is re-read for another gap | finds it |
| a chart PIU Scores holds and the official site does not | leaves it | leaves it |

#### Scenario: an improved score inside its grade
- **GIVEN** PlayerOne's Phoenix 2 record reads 975,000 and the official site holds 978,000, both the same grade and plate, too far down for an Import to reach, and every count agrees
- **WHEN** PlayerOne presses Import and check
- **THEN** the score stays 975,000

### Requirement: CHECK-014 While a run works
From the press, the panel MUST show a spinner with "Checking your scores", replaced by each progress line the run
reports for the panel's mix, and "You can leave — anything found is added to your scores."; leaving the page MUST NOT
stop the run. The progress lines MUST be shown in English, whatever the page's language, and MUST include those in
the table besides the official import's own.

| While | The panel shows |
|---|---|
| reading the play data page with no level | "Reading your play data" |
| reading each level | "Reading your play data ({n} of {total})" |
| about to re-read the levels that disagree | "Reading the levels that don't match" |
| re-reading a level | "Re-reading level {level} (page {page})", the level as the page names it |
| a deep scan's walk | "Reading every page of your best scores (page {page})" |

#### Scenario: a check re-reads level 18
- **GIVEN** PlayerOne pressed Import and check, and level 18 disagrees
- **WHEN** the check reads the first page of level 18
- **THEN** the panel shows "Re-reading level 18 (page 1)"

### Requirement: CHECK-015 The result is shown on the open page and kept nowhere
When a run's second pass finishes, the panel MUST stop its spinner and show the result on every Import Scores page
the player has open on that mix, as the table says, with Added counting only the scores the second pass saved and
Checked being the official site's passes (Import and check) or the best scores read (deep scan). The result MUST be
kept nowhere: a page opened afterwards MUST show the panel as before any run. A run that fails or ends in an error
MUST stop the spinner and show no result.

| The second pass | The panel shows |
|---|---|
| saved one or more scores | "Added {0} scores PIUGAME had that were missing here." and a link, "See them on your sessions page", to the player's sessions |
| saved nothing | "Nothing missing — all {0} scores match PIUGAME.", the count with thousands separators |

#### Scenario: a check that adds three scores
- **GIVEN** PlayerOne pressed Import and check, and its re-read saves three scores
- **WHEN** the run finishes
- **THEN** the panel says "Added 3 scores PIUGAME had that were missing here."
- **AND** links to their sessions page

#### Scenario: a clean account
- **GIVEN** no level of PlayerOne's Phoenix account is marked to be re-read, and the official site counts 2,851 passes
- **WHEN** their Import and check finishes
- **THEN** the panel says "Nothing missing — all 2,851 scores match PIUGAME."
- **AND** shows no sessions link
