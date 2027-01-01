---
prefix: STEPREL
claims:
  jobs: [load-step-chart-release]
---
# Step chart releases - how an update's step charts get here

## Purpose

An update's songs come without step charts. Two or three weeks later the players who transcribe them publish step
files, and PIU Center's analysis turns those into step charts, badges, skills and lookalikes. That work runs on GitHub,
in the maintainer's own repository of step files, over every chart there is, and ends in a release: a snapshot as PIUC-017
describes it. This spec holds how the maintainer starts that work from the admin home and how a finished release gets into
the site. What a snapshot banks is stated by the PIU Center analysis and step chart specs (see PIUC-001, STEPS-003);
GitHub and the public collection of step files are not described here.

## Requirements

### Requirement: STEPREL-001 Its step charts
"Its step charts", under New patch on `/Admin/Charts`, MUST say how the newest update stands, as the first row of the
table that fits says, and offer the button beside it.

| The newest update | Says | Button |
|---|---|---|
| a release is being worked out | the steps of STEPREL-003, with their clock | off |
| new step files are there (see STEPREL-002) | "{version}'s step files are published", with how many songs and charts, that working them out takes about an hour, and that the page can be left | Work them out |
| none of its charts has a step chart | "{version} has none yet", and that the last ones took two to three weeks | Look for step files |
| some of its charts have one | "{version} has its step charts", with how many songs and charts, and how many charts have none | Look for step files |

#### Scenario: a week after an update
- **GIVEN** 1.04.0 came in a week ago and nobody has published its step files
- **WHEN** the maintainer opens `/Admin/Charts`
- **THEN** it says "1.04.0 has none yet" and offers Look for step files

### Requirement: STEPREL-002 Looking for step files
Look for step files MUST compare the public collection's Phoenix 2 folder with the maintainer's repository and MUST find
the songs the repository doesn't have; a file it has, changed or not, MUST NOT count, because it was put right by hand.
With none, it MUST say "Nothing newer than", the last update taken in and its day. The site MUST NOT look by itself.

#### Scenario: seven new songs
- **GIVEN** the public collection got seven songs of 1.03.0 on 15 December, and the repository has none of them
- **WHEN** the maintainer presses Look for step files
- **THEN** it says that 1.03.0's step files are published, with 7 songs and 60 charts

### Requirement: STEPREL-003 One press works them out
Work them out MUST start the work on GitHub and then show the table's steps as they are done (see STATLIB-007), as one
press of the run log (see RUNLOG-001). Nothing on the site MUST change before the last step. When the work fails or
hasn't ended after three hours, the step MUST say so and lead to its page on GitHub, and the press MUST count as crashed.
The press MUST load the release itself, as STEPREL-004 says; when the site restarts in between, the press is cut short and
the release loads with the next hour's run.
Where the site has no token for that repository (`StepFiles:GitHubToken`), Work them out MUST be off and say so.

| Step | What it says when done |
|---|---|
| Take the new step files | how many songs and charts |
| Work out feet, skills and lookalikes | that it was done on GitHub, over how many charts |
| Compare with the release before | how many charts are unchanged, and that none is missing |
| Load it | that the update has its step charts, badges and skills |

#### Scenario: an hour later
- **GIVEN** the maintainer pressed Work them out and closed the page
- **WHEN** they open `/Admin` two hours later
- **THEN** it says that it finished, when and after how long
- **AND** the seven songs show their step charts

### Requirement: STEPREL-004 A new release loads by itself
Where recurring jobs are not parked (`PreventRecurringJobs`), `load-step-chart-release` MUST look at 20 minutes past
every hour whether the repository has a release published later than the latest one the site has loaded, and MUST load it
as a snapshot upload does (see PIUC-001), whoever made it and however it got there. With nothing newer, and while a press
of Work them out is open, it MUST change nothing, and no release MUST be loaded twice. Releases MUST be told apart by when
they were published, not by their number; a snapshot the maintainer uploaded counts as published when it was uploaded, and
a release whose number the site's step charts already carry counts as loaded.

#### Scenario: a release from the maintainer's own computer
- **GIVEN** the site holds release 122526, and the maintainer published 010927, made on their computer, at 14:05 UTC
- **WHEN** the job runs at 14:20 UTC
- **THEN** release 010927 is loaded

### Requirement: STEPREL-005 A release is looked at before it's loaded
A release MUST be loaded only when it can be read as PIUC-017 says, its number is the one its name gives, and it has
every chart the release before it had; otherwise nothing of it MUST be banked, the run MUST end as crashed with what's
wrong, and that release MUST NOT be tried again, also after a restart.

#### Scenario: a release that lost charts
- **GIVEN** the site holds a release of 4,751 charts, and a new one has 4,390
- **WHEN** the job reads it
- **THEN** nothing is banked, and the run says that 361 charts are missing
- **AND** the next hour's run leaves it alone
