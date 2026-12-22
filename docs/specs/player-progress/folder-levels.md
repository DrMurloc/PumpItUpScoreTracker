---
prefix: FOLDER
---
# Folder levels - how much of a folder you passed, and at what grade

## Purpose

A player's folder level says two things about one folder of one mix: how much of it they have passed, as a completion
percent that climbs five tiers to the Folder Lamp, and the folder grade they hold across that much of it. The two are
never multiplied into one number, so an unplayed chart lowers the completion and is never read as a score. A signed-in
player sees their folder level above a tier list's charts, drawn as one bar of grade colors; the Folder Levels widget
(see PROGWID-013) and the player page (see PLAYER-011) draw the same bar. Each announced score batch also keeps the
folder levels it moved, so that a folder that climbs a tier or a grade earns a milestone, and a folder passed in full
earns its Folder Lamps. How those milestones show on the Sessions page (see SESSION-011) and the session cards (see
CARD-006), and which reach the highlight feeds (see BIGWIN-003), are their own specs' to say.

## Requirements

### Requirement: FOLDER-001 One folder level per player, mix and folder
A player MUST have one folder level for each folder (see CATALOG-008) of each mix, worked out from their records on
that mix alone, so that S18 and D18 are two folder levels, a co-op folder's level is its player count, and a folder
level on one mix MUST NOT move with records on another.

#### Scenario: the same level, two folders
- **GIVEN** PlayerOne has passed both charts of a four-chart S18 folder on Phoenix and one chart of a six-chart D18 folder
- **WHEN** their folder levels are worked out
- **THEN** S18 is 50% complete
- **AND** D18 is 16% complete

### Requirement: FOLDER-002 Only a scored pass counts
A folder level MUST count every chart the mix holds in the folder but a ghost chart (see GHOST-002) toward its size,
played or not, and MUST count a
chart as passed only when the player's record on it is a pass that carries a score, as the table says.

| The player's record on a chart | Size | Passed, and in the grade |
|---|---|---|
| none | counted | no |
| broken, whatever its score | counted | no |
| a pass with a score | counted | yes |
| a pass with no score - which is every pass on an XX or older mix's tier list | counted | no |

#### Scenario: a broken high score
- **GIVEN** a two-chart S22 folder where PlayerTwo holds a passing 930,000 on one chart and a broken 999,999 on the other
- **WHEN** their S22 folder level is worked out
- **THEN** it counts one of two charts passed
- **AND** its grade is read from the 930,000 alone

### Requirement: FOLDER-003 Completion climbs five tiers to the Folder Lamp
A folder level's completion MUST be the passed charts' share of the folder as a whole percent, rounded down, and 0% for
a folder with no charts; its tier MUST be the highest of the tiers below that the completion has reached, with no tier
under 20%. A folder MUST reach the Folder Lamp only when every one of its charts is passed. A folder's size MUST be the
charts the mix holds in it when the folder level is worked out, so a chart added to the folder lowers its completion
once the mix's chart list holds it (see CATALOG-012).

| Tier | Reached at |
|---|---|
| none | under 20% |
| 20 | 20% |
| 40 | 40% |
| 60 | 60% |
| 80 | 80% |
| Folder Lamp | 100%: every chart passed |

#### Scenario: one chart short
- **GIVEN** PlayerThree has passed 96 of a 97-chart S22 folder
- **WHEN** their S22 folder level is worked out
- **THEN** it is 98% complete on the 80 tier
- **AND** it is not a Folder Lamp

### Requirement: FOLDER-004 The folder grade is the grade held across the tier
A folder level below the first tier MUST have no folder grade. Otherwise its folder grade MUST be the letter grade, on
the mix's ladder (see PSCALC-002), of the passed score that sits at the tier's position when the folder's passed scores
are read best first: the position is the tier's share of the folder's size, rounded up. An unplayed chart MUST NOT be
read as a score, but it counts in the size, so the position MUST move with the folder: a climb to a higher tier reads
the grade from deeper in the folder, and a folder that gains charts reads it at the same place or deeper while it stays
on its tier, so in either case the folder grade falls when the score there is lower.

| Folder size | Passed | Completion | Tier | The score the grade reads |
|---|---|---|---|---|
| 10 | 1 | 10% | none | none: no folder grade |
| 10 | 4 | 40% | 40 | the 4th best |
| 10 | 3 | 30% | 20 | the 2nd best |
| 10 | 5 | 50% | 40 | the 4th best |
| 11 | 5 | 45% | 40 | the 5th best |
| 97 | 96 | 98% | 80 | the 78th best |
| 4 | 4 | 100% | Folder Lamp | the lowest |

#### Scenario: one folder, two ladders
- **GIVEN** PlayerFour's passed scores in a ten-chart S22 folder are 990,000, 960,000, 950,000 and 930,000
- **WHEN** their folder level is worked out on Phoenix and on Phoenix 2
- **THEN** both are 40% complete on the 40 tier
- **AND** the folder grade is AA+ on Phoenix and AA on Phoenix 2

### Requirement: FOLDER-005 How a folder level reads
Wherever a folder level is shown with its completion and its grade, the completion MUST read "Folder Lamp" for a
lamped folder and "{n}% complete" otherwise, and the folder grade MUST wear its grade's color (see THEME-011) and glow
by the folder's tier, as the table says. A folder level with no folder grade MUST show no letter.

| Tier | The grade's glow |
|---|---|
| none, 20 or 40 | none |
| 60 | a soft glow |
| 80 | a stronger glow |
| Folder Lamp | the strongest glow |

#### Scenario: a deep folder
- **GIVEN** PlayerFive's D21 folder level is 83% complete with an AAA folder grade
- **WHEN** it is shown
- **THEN** it reads "83% complete" and AAA
- **AND** the AAA is silver with the stronger glow

### Requirement: FOLDER-006 The folder bar
A folder bar MUST draw the folder's passed charts best first along its length, each in its grade's color (see
THEME-011), and the unpassed rest of the folder in grey, so that the filled length is the completion. Where the bar
shows tier ticks they MUST sit at 20%, 40%, 60% and 80%, never at 100%. A lamped folder's bar MUST have no grey and
MUST glow in the color of the folder's lowest grade, and a partial bar MUST NOT glow. A folder with no charts MUST
draw all grey.

#### Scenario: a lamp held at AA
- **GIVEN** PlayerSix has passed all four charts of an S24 folder, two at SSS+ and two at AA
- **WHEN** the folder bar is drawn
- **THEN** it is half ice blue and half copper with no grey
- **AND** it glows copper

### Requirement: FOLDER-007 A tier list shows the signed-in player's folder level
A signed-in player MUST find, above a tier list's charts, their folder level on the folder in view (see FOLDER-005)
and its folder bar with tier ticks (see FOLDER-006), worked out from their records on the mix in view as the page loaded
them, worked out again on every change of folder, and worked out again from their records read afresh after they record
a score from a chart's details on the page. A visitor who is not signed in MUST NOT see a folder level there, and a
folder with no charts on the mix MUST show none.

#### Scenario: a signed-out visitor
- **GIVEN** a visitor is not signed in
- **WHEN** they open the S22 tier list
- **THEN** no folder level or folder bar is shown

### Requirement: FOLDER-008 Each announced batch keeps the folder levels it moved
When a score batch on a Phoenix-scored mix is announced with score changes (see BATCH-001), PIU Scores MUST work out
again and keep the player's folder level for every folder that holds a changed chart the mix's catalog holds and the
player has a record on, and MUST leave every other folder's kept level as it was. An announcement with no score
changes, such as the one an undo, a deletion on Your Data: Delete or a withdrawal of broken bests makes, and any score
on an XX or older mix MUST NOT change a kept folder level, so a kept level stays as it was until a later batch touches
its folder; only the account purge deletes kept folder levels (see PURGE-004).

#### Scenario: one folder touched
- **GIVEN** PlayerOne holds kept folder levels for S22 and D18 on Phoenix 2
- **WHEN** a batch announcing a New Pass on an S22 chart arrives
- **THEN** their S22 folder level is kept anew
- **AND** their D18 folder level is left as it was

#### Scenario: an undo keeps the old level
- **GIVEN** PlayerOne's kept S22 folder level reads 60% complete after tonight's session
- **WHEN** they undo that session
- **THEN** their kept S22 folder level still reads 60% complete

### Requirement: FOLDER-009 A folder that climbs earns a Folder milestone
A batch MUST earn a Folder milestone for a folder whose folder level, against the one kept before the batch, reached a
higher tier or a higher folder grade, as the table says; the milestone MUST carry the folder, its tier and folder grade
after the batch, and the tier or grade it climbed from for each that climbed, and it MUST belong to the batch's session.
A folder with no kept level MUST be kept without earning a milestone, so the first batch to touch a folder earns no
Folder milestone for it.

| Against the kept level | Folder milestone |
|---|---|
| no kept level for the folder | none |
| a higher tier | yes, carrying where the tier climbed from |
| a higher folder grade | yes, carrying where the grade climbed from |
| a folder grade where there was none | yes, carrying no grade it climbed from |
| both | yes, carrying both |
| a lower completion from charts added to the folder, a lower folder grade, or no change | none |

#### Scenario: a tier crossing
- **GIVEN** PlayerTwo's kept D22 folder level is 59% complete
- **WHEN** a batch brings their D22 to 61% complete with the same folder grade
- **THEN** they earn a Folder milestone for D22 from 40% to 60%, carrying its unchanged grade

#### Scenario: a first import
- **GIVEN** PlayerThree has no kept folder levels on Phoenix 2
- **WHEN** their first official import's batch passes 90% of the S20 folder
- **THEN** their S20 folder level is kept
- **AND** no Folder milestone is earned

### Requirement: FOLDER-010 Folder Lamps for a folder passed in full
A batch MUST earn the Folder Lamp milestones the table says for each folder it touched in which, after the batch,
every chart's record is a pass with a score, and none for any other folder, whatever its kept folder level says, so a
first import that passes a folder in full earns its Folder Lamps. A folder that was already passed in full before the
batch MUST earn a grade or plate Folder Lamp only when a changed chart sits on the folder's lowest grade or plate, as
the table says; a chart that improves its score at the same lowest plate MUST earn the plate Folder Lamp again, and a
batch that lifts the folder's lowest chart above another chart's grade or plate MUST earn none for it.

| Folder Lamp | It carries | Earned when |
|---|---|---|
| every chart passed | the folder | the batch passes the folder's last unpassed chart |
| every chart at a grade | the folder and its lowest grade | the batch passes the last chart, or a changed chart now sits on the lowest grade after being newly passed, having no earlier score, or having had a lower grade |
| every chart at a plate | the folder and its lowest plate | every chart's record carries a plate, and the batch passes the last chart or a changed chart's record carries the lowest plate |

#### Scenario: completing a two-chart folder
- **GIVEN** PlayerFour has passed one chart of a two-chart D23 folder with 981,000 and a Talented Game
- **WHEN** a batch passes the other chart with 970,500 and a Fair Game on Phoenix
- **THEN** they earn the Folder Lamps for every D23 chart passed, every chart at S, and every chart at Fair Game

#### Scenario: the lowest chart climbs past the other
- **GIVEN** PlayerFive's two-chart Phoenix S24 folder is passed in full, one chart at 920,000 and the other at 972,000
- **WHEN** a batch lifts the 920,000 to 982,000
- **THEN** no Folder Lamp for every S24 chart at a grade is earned, though every chart is now at S

### Requirement: FOLDER-011 Phoenix 2 seasons keep their own folder levels
On Phoenix 2, while a season is running (see SEASON-005), every folder a batch touches (see FOLDER-008) MUST also be
kept for that season, worked out by the same rules from the player's seasonal personal bests in place of their all-time
records. A season's folder levels MUST NOT earn a milestone or a Folder Lamp, and no page or API shows them (see
SEASON-011). No other mix keeps a season's folder levels.

#### Scenario: a batch in the running season
- **GIVEN** a Phoenix 2 season is running, and PlayerFive's seasonal personal bests hold two passes in the S21 folder
- **WHEN** a batch announcing a New Pass on an S21 chart arrives
- **THEN** their all-time S21 folder level is kept
- **AND** their S21 folder level for the season is kept from their seasonal personal bests

### Requirement: FOLDER-012 What a failure costs
A failure while keeping folder levels MUST cost only what the table says, and the batch's announcement MUST still go
out, unless writing the batch's Folder Lamps and Folder milestones fails, which ends the capture with no announcement
(see HILITE-003).

| What fails | What is lost |
|---|---|
| reading the kept folder levels | the batch's Folder milestones; its folder levels are still kept and its Folder Lamps still earned |
| keeping the all-time folder levels | those folder levels; the batch's milestones and Folder Lamps are still earned |
| keeping a season's folder levels | the season's folder levels; the all-time ones are unaffected |
| anything else while the batch's scores are weighed | the batch's folder levels, all-time and season, its Folder milestones and its Folder Lamps |

#### Scenario: the kept levels cannot be read
- **GIVEN** reading PlayerSix's kept folder levels fails
- **WHEN** a batch that lifts their S23 from 60% to 80% complete is announced
- **THEN** no Folder milestone is earned for S23
- **AND** their S23 folder level is kept at 80% complete
