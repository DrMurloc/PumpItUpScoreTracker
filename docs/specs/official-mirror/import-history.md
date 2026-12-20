---
prefix: IMPHIST
---
# Import history - Recent imports, the Last import line and imports a restart cut short

## Purpose

Every press of Import, Import and check or Deep scan that starts an official import is recorded as one import run:
when it started, on which mix, how deep it read, how long it took, how many scores it saved and how it ended. A
signed-in player reads their own runs on the Import Scores page, as the Last import line above the form and the
Recent imports table below it. This spec also says what becomes of a run that a restart of the site, a failure at
the official PIU site or a failure inside PIU Scores cuts short: the scores it saved are kept, the run is announced
once so its session card and highlights still follow, and the run is closed - never resumed. When an import may
start, how its scores are read and saved, and when saved scores are announced belong to their own specs (the
official import, the imported scores and the score batches, see BATCH-007 and BATCH-009); the official site's own
behavior is not described here. A purged account's runs are deleted with it (see PURGE-004).

## Requirements

### Requirement: IMPHIST-001 Every import that starts is recorded as a run
Each Import, Import and check or Deep scan that gets past its start (see IMPORT-010, CHECK-004) - the official site
took the sign-in, and no import was already running or cooling down on that mix - MUST open one import run before the
run itself reads anything from the official site, holding the player, the mix, the kind and the time it started, and
MUST point the run at its stored session (see UNDO-001) once that session is opened. A press refused at its start,
and an import through `POST api/phoenixScores/import` (see IMPORT-019), MUST NOT open a run. The run MUST carry on,
and its ending MUST be recorded, whether or not the player keeps the page open.

| Press | Kind the run is recorded as |
|---|---|
| Import, on the page or in the Import Scores widget | `Import` |
| Import and check | `Import and check` |
| Deep scan | `Deep scan` |
| refused at the start: a sign-in the official site turns away at the press, a saved password that cannot be unlocked, an import already running, a mix still cooling down, a deep scan with none left | no run |
| `POST api/phoenixScores/import` | no run |

#### Scenario: the player leaves the page
- **GIVEN** PlayerOne presses Import on Phoenix 2 at 20:00 UTC and the official site takes the sign-in
- **WHEN** they close the tab at 20:01 UTC, while the run is still reading
- **THEN** the run keeps going
- **AND** the next time they open the Import Scores page, Recent imports shows the run with how it ended

#### Scenario: a mistyped password on a first import
- **GIVEN** PlayerTwo has no game card kept on their account, and types a password their PIUGAME account does not take
- **WHEN** they press Import
- **THEN** no run is recorded

### Requirement: IMPHIST-002 How a run ends, and what the player is told
A run MUST record exactly one ending, the first one stamped on it, as the table says; an ending stamped later MUST
NOT replace it. A run's score count MUST be the number of records it wrote across all its passes (see IMPMAP-001), and
a run that failed MUST carry no count. While the page is open, a failed run MUST show the player the line in the
table, as an error line of the import (see IMPORT-011).

| How the run went | Recorded ending | Score count | The line the page shows while open |
|---|---|---|---|
| it saved every score it found, both passes of a check or a deep scan included | `Finished` | the records written; 0 when nothing beat what the player held | none |
| a deep scan the site has no room for (see CHECK-007) | `Finished` | 0 | the line CHECK-007 gives |
| the official site turned the sign-in away once the run had begun | `Sign-in refused` | none | "Invalid Login Information" |
| the account has no game profile yet | `Sign-in refused` | none | "No game profile is associated with this account yet." |
| a failure reaching the official site: a refused or reset connection, an error status, a timeout, a response cut short | the official site's name | none | that the official site stopped responding, so this import couldn't finish, and to try again in a few minutes |
| any other failure | `PIU Scores` | none | "This import couldn't finish. The error has been logged — try again shortly." |
| the site was shutting down | no ending, until the startup pass closes it as `Unfinished` (see IMPHIST-008) | none | none |

#### Scenario: the official site fails part way
- **GIVEN** PlayerThree's Import on Phoenix 2 has saved four records
- **WHEN** the next page it reads from the official site times out
- **THEN** the run ends with the official site's name as its result and no score count
- **AND** the page shows "[Phoenix 2]" before the line saying the official site stopped responding

#### Scenario: an import with nothing new
- **GIVEN** every score on PlayerFour's account is already their record
- **WHEN** their Import finishes
- **THEN** the run ends `Finished` with a score count of 0

### Requirement: IMPHIST-003 Recent imports lists a player's last ten runs
The Import Scores page MUST carry a collapsed Recent imports panel, below the import controls, listing the signed-in
player's own ten most recent runs on every mix, newest start first, with the columns below, and MUST say "No imports
yet." when they have none. No one else's runs MUST be listed. The panel MUST appear only on a mix the official import
reads (see IMPORT-003).

| Column | Shows |
|---|---|
| `Started` | the date and time the run started, written the way the page's language writes them |
| `Mix` | the mix's name |
| `Type` | `Import`, `Import and check` or `Deep scan` |
| `Took` | how long the run lasted, as minutes:seconds, or hours:minutes:seconds from an hour up; "—" while it has no ending |
| `Scores` | the score count (see IMPHIST-002); "—" when there is none |
| `Result` | `Finished`, the official site's name, `Sign-in refused`, `PIU Scores`, or `Unfinished` for a run with no ending or one the startup pass closed |

#### Scenario: a run cut short by a restart
- **GIVEN** PlayerFive's Deep scan on Phoenix was cut short by a restart and the startup pass has closed it
- **WHEN** they open the Recent imports panel
- **THEN** the run's row reads `Deep scan` and `Unfinished`, with "—" under `Scores`

### Requirement: IMPHIST-004 The Last import line says how the latest run went
Above the import form, the Import Scores page MUST show the signed-in player's most recent run, on any mix, as the
Last import line in the table below, and MUST show nothing when they have never imported. Every state but a finished
run MUST also show "Started {start time} · stopped after {how long}", or "Started {start time} · no result recorded"
for a run with no ending, and MUST offer Import again, which starts an import as the Import button would, whenever
no import is running from the page and a saved password, or a typed username and password, is there. How long a
run stopped after MUST be counted from its start to the moment its ending was stamped, which for a run the startup
pass closed is the moment of the pass. A run still going when the page loads MUST read as one with no ending. The line MUST appear
only on a mix the official import reads.

| Latest run | Label | What the line says |
|---|---|---|
| `Finished` | none | one line: "Last import finished {start time} — {score count} scores." |
| the official site's failure | `Couldn't finish` | that the official site stopped responding partway through the last import; "Your game tag and avatar may have been updated, but no scores were read. Nothing was lost — try again in a few minutes." |
| `Sign-in refused` | `Couldn't finish` | that the official site turned the sign-in away, and to check the username and password for it, then import again |
| PIU Scores' failure | `Couldn't finish` | "PIU Scores hit an error finishing your last import." "The error is logged and your existing scores are untouched. Try again shortly." |
| closed by the startup pass | `Unfinished` | "PIU Scores restarted while your last import was running." "Everything it saved is already in — but anything it hadn't reached yet is still missing. Importing again picks up whatever didn't land." |
| no ending | `Unfinished` | "Your last import started but never reported back." "It was probably interrupted by a site update. Anything it saved is already on your account — importing again picks up the rest." |

#### Scenario: a page reload during a run
- **GIVEN** PlayerSix's Import on Phoenix 2 is still reading
- **WHEN** they reload the Import Scores page
- **THEN** the Last import line reads "Your last import started but never reported back."

#### Scenario: the import before was cut short
- **GIVEN** PlayerSeven's latest run started at 05:58:00 UTC and the startup pass closed it at 06:03:12 UTC
- **WHEN** they open the Import Scores page
- **THEN** the line is labelled `Unfinished` and says "PIU Scores restarted while your last import was running."
- **AND** under it is "Started {start time} · stopped after 5:12"

### Requirement: IMPHIST-005 The Last import line stands down for a run on the page
The Last import line MUST be hidden while an import pressed on the page is running, and once that import has finished
saving, until the page is next loaded; an import refused at its start MUST leave the page showing what it showed
before.

#### Scenario: an import that just finished
- **GIVEN** PlayerEight's previous run ended `Unfinished`
- **WHEN** their new Import finishes saving while the page is open
- **THEN** no Last import line is shown until they next load the page

### Requirement: IMPHIST-006 A startup pass runs once, three minutes after the site starts
Each time the site starts it MUST note the moment it started, and three minutes later MUST run one startup pass over
the import runs (see IMPHIST-007 and IMPHIST-008), whether or not recurring jobs are parked
(`PreventRecurringJobs`). The pass MUST NOT be a recurring job and MUST NOT run again until the next start. A site
stopped within the three minutes MUST run no pass, leaving the runs to the next start; a pass that cannot be begun
MUST be logged and MUST NOT stop the site serving pages.

#### Scenario: a deploy
- **GIVEN** the site is deployed and starts at 06:00 UTC
- **WHEN** it is 06:03 UTC
- **THEN** the startup pass runs once, judging runs against the 06:00 start

### Requirement: IMPHIST-007 Runs older than a day are closed without a notice
The startup pass MUST close every run with no ending that started more than one day before the site started as
`Unfinished`, count its notice as already shown (see IMPHIST-012) and announce nothing for it.

#### Scenario: a run from last week
- **GIVEN** PlayerNine's run started on Monday 2026-11-16 at 20:00 UTC and never recorded an ending
- **WHEN** the startup pass runs after the site starts on Monday 2026-11-23
- **THEN** the run reads `Unfinished`
- **AND** no notice is shown for it and nothing is announced

### Requirement: IMPHIST-008 Runs a restart cut short are announced, then closed
The startup pass MUST take every run with no ending that started within the one day before the site started,
newest first, offer its stored session for replay when it has one (see IMPHIST-010), and then close it as
`Unfinished`. A run with no stored session MUST be closed with nothing replayed. Runs that started after the site
started, and runs that recorded an ending of their own, MUST be left alone. When one run's replay or closing fails,
that run MUST be left with no ending, and the pass MUST go on with the others.

#### Scenario: a deploy mid-import
- **GIVEN** PlayerTen's Import on Phoenix 2 started at 05:58 UTC and had saved six New Passes when the site restarted at 06:00 UTC
- **WHEN** the startup pass runs at 06:03 UTC
- **THEN** the six New Passes are announced once
- **AND** the run reads `Unfinished`

#### Scenario: an import pressed during the wait
- **GIVEN** the site started at 06:00 UTC and PlayerEleven pressed Import at 06:01 UTC
- **WHEN** the startup pass runs at 06:03 UTC
- **THEN** PlayerEleven's run is left to finish on its own

### Requirement: IMPHIST-009 A failed run that saved is announced by the five-minute run
Each run of `flush-overdue-score-batches` (see BATCH-012), once its score batches are announced, MUST offer for
replay (see IMPHIST-010) the stored session of every run that started within the day before, has a stored session and
recorded any ending but `Finished`. This MUST NOT close or change any run.

#### Scenario: an announcement that failed on the way out
- **GIVEN** PlayerTwelve's Import saved three Upscores, then failed at 20:02 UTC, and announcing what it saved failed too
- **WHEN** `flush-overdue-score-batches` runs at 20:05 UTC
- **THEN** the three Upscores are announced once
- **AND** the run keeps its recorded ending

### Requirement: IMPHIST-010 A recovered run is announced at most once, without titles
A run offered for replay by either pass MUST be announced only as a replayed session is (see BATCH-011), so a run
offered any number of times MUST be announced at most once, and its announcement MUST carry no titles.

#### Scenario: a run offered by both passes
- **GIVEN** PlayerThirteen's interrupted run was announced by the startup pass
- **WHEN** `flush-overdue-score-batches` offers it again
- **THEN** nothing more is announced

### Requirement: IMPHIST-011 An interrupted import is never resumed
A run that a restart or a failure cut short MUST NOT be resumed, retried or started again by PIU Scores: the scores it
saved MUST stay saved, and only the player's next import MUST read what it had not reached.

#### Scenario: after the restart
- **GIVEN** PlayerFourteen's Import was cut short by a restart before it reached their D24 score
- **WHEN** the startup pass closes the run
- **THEN** no import is started for them
- **AND** the D24 score arrives only with their next import

### Requirement: IMPHIST-012 A one-time notice tells the player to import again
When a signed-in player opens any page under the app bar (see NAV-001) and their most recent run, on any mix, was
closed by the startup pass and its notice has not been shown, the page MUST show, once its live connection is up, the
notice "Your import didn't finish" - "PIU Scores restarted while
your scores were still importing. Everything it saved is already in — but anything it hadn't reached yet is still
missing. Importing again picks up whatever didn't land." - with Dismiss, which closes it, and Import again, which goes
to the Import Scores page without starting an import; a click beside it MUST NOT close it. The notice MUST count as
shown as soon as it opens, so it MUST NOT come back for that run. No notice MUST be shown to a visitor who is not
signed in, for a run whose ending the run recorded itself, or once any later run has started.

#### Scenario: the next page after a restart
- **GIVEN** PlayerFifteen's latest run was closed by the startup pass and they have not seen its notice
- **WHEN** they open `/Charts`
- **THEN** the notice "Your import didn't finish" is shown
- **AND** it is not shown again on the next page they open

#### Scenario: imported again first
- **GIVEN** PlayerSixteen's run was cut short by a restart, and they pressed Import again before the startup pass closed it
- **WHEN** they open a page after the pass has run
- **THEN** no notice is shown
