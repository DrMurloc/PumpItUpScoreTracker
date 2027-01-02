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
"Its step charts", under New patch on `/Admin/Charts`, MUST say how the newest update stands, or, once a press of Work
them out has loaded its release, how that press's update stands until step files are looked for again or the site
restarts, as the first row of the table that fits says, and offer the button beside it. It MUST follow an update that
comes in while the page is open.

| The newest update | Says | Button |
|---|---|---|
| a release is being worked out | the steps of STEPREL-003, with their clock | off |
| new step files are there (see STEPREL-002) | "{version}'s step files are published", with how many songs and charts (or, where the catalog lacks one of the songs, how many songs and which are missing), that working them out takes about an hour, and that the page can be left | Work them out |
| none of its charts has a step chart | "{version} has none yet", and that the last ones took two to three weeks | Look for step files |
| some of its charts have one | "{version} has its step charts", with how many songs and charts, and how many charts have none | Look for step files |

When the newest release the site has met was refused (see STEPREL-005), the panel MUST also say that release's number,
why it was refused and that it isn't tried again, and lead to where a release is loaded from a file (see PIUC-017). That
MUST stay until a newer release or a snapshot uploaded by hand has loaded, or a newer release is refused in its turn.
Nothing MUST turn yellow or red for it.

#### Scenario: a week after an update
- **GIVEN** 1.04.0 came in a week ago and nobody has published its step files
- **WHEN** the maintainer opens `/Admin/Charts`
- **THEN** it says "1.04.0 has none yet" and offers Look for step files

#### Scenario: two days after a release was refused
- **GIVEN** release 010927 was refused because 361 charts are missing, and nothing was loaded or uploaded since
- **WHEN** the maintainer opens `/Admin/Charts`
- **THEN** "Its step charts" still says that it wasn't loaded and why, and offers "Load step charts from a file"

### Requirement: STEPREL-002 Looking for step files
Look for step files MUST compare the public collection's Phoenix 2 folder with the maintainer's repository and MUST find
the songs the repository doesn't have; a file it has, changed or not, MUST NOT count, because it was put right by hand.
With none, it MUST say "Nothing newer than", the newest update whose songs the collection has, and the day the
collection's Phoenix 2 folder last changed. The site MUST NOT look by itself.

#### Scenario: seven new songs
- **GIVEN** the public collection got seven songs of 1.03.0 on 15 December, and the repository has none of them
- **WHEN** the maintainer presses Look for step files
- **THEN** it says that 1.03.0's step files are published, with 7 songs and 60 charts

### Requirement: STEPREL-003 One press works them out
Work them out MUST start the work on GitHub and then show the table's steps as they are done (see STATLIB-007), as one
press of the run log (see RUNLOG-001). Nothing on the site MUST change before the last step. When the work fails or
hasn't ended after three hours, the step MUST say so and lead to its page on GitHub, and the press MUST count as
crashed. The press MUST load the release itself, as STEPREL-004 says; when the site restarts in between, the press is
cut short and the release loads with the next hour's run, or the one after it when a load was cut off less than ten
minutes before that run. While GitHub is at that work already, a press MUST start nothing and say so. A press after a
restart MUST look for step files first, and start nothing when there are none. Where the site has no token for that
repository (`StepFiles:GitHubToken`), Work them out MUST be off and say so.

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
every hour whether the repository has a release published later than the latest one the site has loaded, and MUST load
it as a snapshot upload does (see PIUC-001), whoever made it and however it got there. With nothing newer, and while a
press of Work them out is open, it MUST change nothing, and no release MUST be loaded twice. Releases MUST be told apart
by when they were published, not by their number; a snapshot the maintainer uploaded counts as published when it was
uploaded, and a release whose number the site's step charts already carry counts as loaded. Of several new releases it
MUST load the newest alone. When GitHub answers no more questions that hour, it MUST end without a crash and look again
with the next hour's run.

#### Scenario: a release from the maintainer's own computer
- **GIVEN** the site holds release 122526, and the maintainer published 010927, made on their computer, at 14:05 UTC
- **WHEN** the job runs at 14:20 UTC
- **THEN** release 010927 is loaded

### Requirement: STEPREL-005 A release is looked at before it's loaded
A release MUST be loaded only when it can be read as PIUC-017 says, its number is the one its name gives, and it has
every chart the release last loaded or uploaded before it had, or, where the site has no list of that one, every chart
that has a step chart from it; otherwise nothing of it MUST be banked, the run MUST end as crashed with what's wrong,
and that release MUST NOT be tried again, also after a restart. A release whose file isn't attached yet or didn't arrive
whole MUST end as crashed too, and MUST be tried again with the next hour's run. A chart whose page counts as missing
(see STEPS-003) MUST count as one the release doesn't have.

#### Scenario: a release that lost charts
- **GIVEN** the site holds a release of 4,751 charts, and a new one has 4,390
- **WHEN** the job reads it
- **THEN** nothing is banked, and the run says that 361 charts are missing
- **AND** the next hour's run leaves it alone

#### Scenario: a release before its file
- **GIVEN** the maintainer published a release at 14:10 UTC and attached its file at 14:25
- **WHEN** the job runs at 14:20 and at 15:20 UTC
- **THEN** the first run crashes and says that the file isn't there yet, and the second loads the release
