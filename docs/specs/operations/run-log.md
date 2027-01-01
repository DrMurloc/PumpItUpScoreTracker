---
prefix: RUNLOG
---
# The run log - what ran, and how it ended

## Purpose

Most of the site's work happens in the background: a recurring job hands it over (see JOBS-009), or the maintainer
presses a button. The run log writes down each of those runs and how it ended, so that work that fails is seen. It also
writes down each start of the site, because a restart cuts off whatever was running. It keeps nothing about players: the
only place a player's id can stand is in an error's own text, and that is gone after 90 days. Where the maintainer reads it is stated by the page that shows it.

## Requirements

### Requirement: RUNLOG-001 A run is a job or a press, and everything it sets in motion
Each firing of a recurring job, on its schedule or by hand from the job dashboard (see JOBS-007), and each press of an
admin button that starts work in the background, or does its work from a part's page (see ADMIN-010), MUST be written
down as one run when it begins, with its name, whether it is the job or a press, and the time. Whatever the run sets in
motion MUST belong to it, however many steps later and in however many features. A message a step leaves for a later
time MUST NOT belong to it.

#### Scenario: a crash two steps on
- **GIVEN** `process-account-purges` handed over its work, which announced that one account's deletion had started
- **WHEN** the feature that follows that announcement crashes
- **THEN** the crash is written down with that run of `process-account-purges`

#### Scenario: a season put off for months
- **GIVEN** a run of `try-schedule-mom` left a message for the first day of the next quarter
- **WHEN** the rest of its work is done
- **THEN** the run has finished

### Requirement: RUNLOG-002 How a run ends
A run MUST end when nothing it set in motion is being worked on or waiting any more, and MUST end as the first row of the
table that fits, with the time it ended.

| What happened | It ended |
|---|---|
| the site stopped before the run was over (see RUNLOG-006) | cut short |
| an error stopped one of its steps, or it couldn't hand its work over at all | crashed |
| anything else | finished |

#### Scenario: one mix of three
- **GIVEN** a run of `process-pass-tier-list` handed over the lists of three mixes
- **WHEN** one of them crashes after 30 seconds and the others are done after four minutes
- **THEN** the run ends after four minutes, as crashed

### Requirement: RUNLOG-003 What is kept of an error
A crashed run MUST keep, for each of up to twenty errors that stopped one of its steps, the time, the name of the step,
how long it had run, the kind of error, its message and where in the code it was, at most 8,000 characters in all, and
how many more there were. An error the work wrote to the log and went on after MUST be kept with the run the same way,
marked as one it went on after, and MUST NOT make the run a crashed one. Work that gives up as a whole MUST count as
crashed, also when it saved its error somewhere first. A crash MUST also be written to the site's own
log in one line that names the job or the button.

#### Scenario: a weekly import that gives up
- **GIVEN** PIUGAME stops answering while `start-phoenix2-leaderboard-import` reads the boards
- **WHEN** the import saves its error among the import runs and ends
- **THEN** its run ended as crashed

#### Scenario: a failure the work swallows
- **GIVEN** the nightly ratings meet one player whose records can't be priced, write that to the log and go on
- **WHEN** the run is over
- **THEN** it ended as finished
- **AND** it keeps that error, marked as one it went on after

### Requirement: RUNLOG-004 A crash that belongs to no run is a run of its own
When work crashes that no job and no press set in motion, such as what follows a player's import, the crash MUST be
written down as a run of its own that began when that step began, named after the work, and as neither a job nor a
press. Such work that doesn't crash MUST NOT be written down.

#### Scenario: a feed after an import
- **GIVEN** PlayerOne's import is saved, and a community's feed picks it up
- **WHEN** the feed's step crashes on the database
- **THEN** the run log has a crashed run named after that step, as neither a job nor a press
- **AND** it doesn't say whose import it was

### Requirement: RUNLOG-005 A job that runs all the time keeps one line a day
For a job scheduled more than once an hour, the runs of a day (UTC) that finished MUST be kept as one line, with how many
there were, when the last one ended and how long the longest took. Each of its runs that crashed or was cut short MUST
be kept by itself, as any other run is.

#### Scenario: every five minutes
- **GIVEN** `retry-webhook-deliveries` ran 288 times on 2026-12-30 and one of those runs crashed
- **WHEN** the day is over
- **THEN** the run log has two lines for it: 287 finished, and the crash

### Requirement: RUNLOG-006 Each start of the site is written down, and closes what was left open
Each time the site starts, the start MUST be written down with its time and the version of the code it runs, and every
run still open MUST end as cut short, at the time of that start. A start with another version than the one before it is
a deploy. A copy of the site that waits in reserve (`Standby`) MUST write down no start and close no run.

#### Scenario: a restart mid-morning
- **GIVEN** a run of `recalculate-chart-similarity` began at 12:00 UTC, and the site restarted at 12:03 with the same code
- **WHEN** the site has started
- **THEN** the run ended at 12:03 as cut short
- **AND** the start is no deploy

### Requirement: RUNLOG-007 The run log looks back 90 days
Runs and starts older than 90 days MUST be deleted, once a day, as part of the first run of the day that ends.

#### Scenario: the spring clean
- **GIVEN** a run of 2026-12-24
- **WHEN** the first run of 2027-03-26 (UTC) has ended
- **THEN** that run is no longer in the log

### Requirement: RUNLOG-008 The run log never stands in the way
Writing a run down MUST NOT slow, stop or fail the work it is about: when the database can't take it, the run goes on,
the line is tried again until it's written or the site stops, and the site's own log says so.

#### Scenario: the database is busy
- **GIVEN** the database doesn't answer when `rebuild-leaderboards` begins
- **WHEN** it answers again before the run is over
- **THEN** the leaderboards are rebuilt
- **AND** the run is in the log with the time it really began
