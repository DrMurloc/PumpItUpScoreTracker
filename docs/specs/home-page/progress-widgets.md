---
prefix: PROGWID
---
# Progress widgets - Account Stats, Competitive Level and Folder Levels

## Purpose

Three home page widgets show a signed-in player how they stand. `Account Stats` shows their PUMBILITY, its Singles
and Doubles pools and their competitive levels, and from 1x2 up lists their peers nearest their own level.
`Competitive Level` draws their Singles and Doubles competitive levels over time, on the mixes they pick.
`Folder Levels` shows how far through the folders they picked they are, and at what folder grade. The numbers are
the ratings, history and folder levels their own specs define (see RATING-008, RATING-011, FOLDER-003); this spec
says which ones each widget reads, how it draws them and how it is configured. How a home page is built, sized and
rearranged, how a widget is added, renamed or removed, the sizes and mixes each type takes (see HOME-009) and when it
reloads (see HOME-019), belong to the home page's own spec.

## Requirements

### Requirement: PROGWID-001 The three widgets in the Add Widgets panel
The Add Widgets panel MUST list the three widgets under Progress, on the mixes and in the sizes HOME-009 gives them,
each card carrying the description the table gives; the Folder Levels description MUST read in English in every
language (see LANG-011).

| Widget | Its card's description |
|---|---|
| `Account Stats` | "Your Pumbility and competitive level, plus your closest matches." |
| `Competitive Level` | "Competitive Level over time for your selected mixes." |
| `Folder Levels` | "How far through your folders you are, and how well." |

#### Scenario: the Folder Levels card in Spanish
- **GIVEN** PlayerOne's page is written in Spanish and shows Phoenix 2
- **WHEN** they open the Add Widgets panel
- **THEN** the Folder Levels card reads "How far through your folders you are, and how well."

### Requirement: PROGWID-002 The mix each widget reads
Each widget MUST read the mix the table gives, the page's mix still deciding whether it renders (see HOME-006,
HOME-012). `Account Stats` MUST show the name of a pinned mix with PUMBILITY as a pill in its title bar, outside edit
mode (see HOME-007), when it differs from the mix its page shows, and MUST show no pill otherwise; the other two widgets
MUST show no pill.

| Widget | Its setting | The mix it reads |
|---|---|---|
| `Account Stats` | `Mix`: "Follow current mix", Phoenix or Phoenix 2 | a pinned mix with PUMBILITY; otherwise the mix its page shows |
| `Competitive Level` | a box each for Phoenix, Phoenix 2, Rise and Rise Arcade | each ticked mix, the page's mix first; with none ticked, the mix its page shows |
| `Folder Levels` | `Mix`: "Follow current mix", Phoenix, Phoenix 2, Rise or Rise Arcade | a pinned mix; otherwise the mix its page shows |

#### Scenario: a pinned Phoenix 2 on a Phoenix page
- **GIVEN** PlayerTwo's `Account Stats` is pinned to Phoenix 2 and their home page shows Phoenix
- **WHEN** they open the home page
- **THEN** the widget shows their Phoenix 2 PUMBILITY
- **AND** its title bar carries a "Phoenix 2" pill

### Requirement: PROGWID-003 A resize loads two of them again
Besides the loads HOME-019 gives every widget, `Account Stats` and `Folder Levels` MUST load again when their size
changes, so the peer list and the number of folders follow the new size, while `Competitive Level` MUST NOT load
again for a size change.

#### Scenario: a resize brings the peer list
- **GIVEN** PlayerThree's 1x1 `Account Stats` shows no peer list
- **WHEN** they pick 1x2 from its `Size` menu
- **THEN** the widget loads again and lists their peers

### Requirement: PROGWID-004 Account Stats shows PUMBILITY and the competitive levels
`Account Stats` MUST show, for the mix it reads, the player's PUMBILITY under the heading "PUMBILITY", glowing, with
their Singles and Doubles PUMBILITY beside it marked S and D, all three as whole numbers (see RATING-015), and under
"Competitive Level" their Singles and Doubles competitive levels (see RATING-008) to two decimals, the one its
`Match players on` setting names stressed and neither stressed under Combined. On a mix that plays by Phoenix 2's
PUMBILITY rules it MUST also show the PUMBILITY level gem of the merged pool (see TITLE-005), whose hover reads
"PUMBILITY level {level}", and on Phoenix it MUST show no gem. A player whose PUMBILITY is 0 and who holds no pass on
the mix MUST instead see "No scores yet — Pumbility starts with your first import." and an `Import Scores` link to
`/UploadPhoenixScores`.

#### Scenario: a Phoenix 2 account
- **GIVEN** PlayerFour's Phoenix 2 PUMBILITY is 17,195.42, with Singles 16,402.6 and Doubles 15,987.2, and their Singles and Doubles competitive levels are 21.334 and 20.5
- **WHEN** their `Account Stats` shows Phoenix 2
- **THEN** it reads 17,195 with S 16,403 and D 15,987
- **AND** the competitive levels read S 21.33 and D 20.50
- **AND** the DIAMOND LV.1 gem stands beside the total

#### Scenario: no scores yet
- **GIVEN** PlayerFive has never recorded a Phoenix score
- **WHEN** their `Account Stats` shows Phoenix
- **THEN** it reads "No scores yet — Pumbility starts with your first import." with an `Import Scores` link

### Requirement: PROGWID-005 Account Stats settings
The `Account Stats` settings MUST offer `Mix` - "Follow current mix", Phoenix or Phoenix 2 - and `Match players on` -
"Singles competitive level", "Doubles competitive level" or "Combined competitive level" - with the note "Your closest
matches show at 1×2 and taller.", and a widget never configured MUST follow the current mix and match on the combined
level. Save MUST keep both choices on that widget alone, and Cancel MUST keep neither.

| `Match players on` | The level the peer list prints and sorts on |
|---|---|
| Singles competitive level | the Singles competitive level, read on the mix's singles type (see RATING-003) |
| Doubles competitive level | the Doubles competitive level, read on the mix's doubles type, Rise's half-doubles included |
| Combined competitive level | the competitive level |

#### Scenario: matching on doubles
- **GIVEN** PlayerSix's `Account Stats` matches on the combined level
- **WHEN** they choose "Doubles competitive level" and Save
- **THEN** the peer list prints and sorts on Doubles competitive levels
- **AND** the stressed number under "Competitive Level" is D

### Requirement: PROGWID-006 Who the Account Stats peer list holds
At 1x2 and 1x3, and only there, `Account Stats` MUST list the player's peers under "Your peers · {n}", or "Your
peers" while the sources hold nobody, beside "You" and the player's own level on the `Match players on` dimension.
The peers MUST be everyone in the sources the player ticked (`Universal__PeerSources`, see PEERS-003, PEERS-004),
each once and never the player, read for the mix and the dimension as the table says. Of the site players among them
that VISIBLE-002 lets the player see, the list MUST hold the 25 nearest the player's own level, closest first and then
by name; `{n}` MUST count every peer the sources hold, the ones the list cannot show and board players included. A
peer's level MUST be up to 15 minutes old.

| Source | Who it adds to the list on Singles or Doubles | On Combined |
|---|---|---|
| Rivals | every rival the player holds, board-only rivals closing the list (see PROGWID-007) | the same |
| Competitive level | the players within half a level of the player's own on that dimension (see RATING-009) | the players within half a level of the player's own competitive level, rounded to the nearest half as RATING-009 rounds |
| PUMBILITY peers | the PUMBILITY peers of that type's pool (see PMBPLAY-007), on a mix that plays by Phoenix 2's PUMBILITY rules | the PUMBILITY peers of both pools |
| a community | its members, as PEERS-003 says | the same |

#### Scenario: a private peer
- **GIVEN** PlayerSeven ticks Competitive level alone, and PlayerEight, whose profile is private and who shares no community and no rival edge with PlayerSeven, sits 0.1 from PlayerSeven's level
- **WHEN** PlayerSeven's 1x2 `Account Stats` lists their peers
- **THEN** PlayerEight is not in the list
- **AND** PlayerEight is counted in "Your peers · {n}"

#### Scenario: the nearest first
- **GIVEN** PlayerNine's combined competitive level is 20.61, and their peers PlayerTen and PlayerEleven sit at 20.70 and 20.40
- **WHEN** their 1x2 `Account Stats` lists their peers
- **THEN** PlayerTen is listed first, then PlayerEleven

### Requirement: PROGWID-007 What a peer row shows
Each site player in the peer list MUST show their place in the list, their name and avatar, their level on the
`Match players on` dimension to two decimals, and a tag for each reason they are a peer, as the table says. A row
MUST be marked as VISIBLE-005 says, only through the sources the player ticked: red for a rival only while Rivals is
ticked, green for a member of a user-created community only while that community is ticked, both when both, and a
peer who shares only World or the player's country MUST wear that community's tag and no mark. Pressing a row outside
the page's edit mode MUST open that player's `/Player/{id}/Sessions`. Board-only rivals MUST close the list after
every site player, each marked red as a rival, with "—" for a place, its board name, a `BOARD` tag whose hover reads
"Board only", and "—" for a level, and pressing one MUST open nothing.

| Tag | When | Its hover |
|---|---|---|
| `RIVAL` | the peer is on the player's rivals roster and Rivals is ticked | "On your rivals roster" |
| each ticked community's initials: the first letter of each of its first three words, or the first two letters of a one-word name, in capitals | the peer is a member of it | the community's name |
| `±0.5` | the peer is in the Competitive level source | "Within half a competitive level of you" |
| `PMB` | the peer is in the PUMBILITY peers source | "A PUMBILITY peer" |

#### Scenario: a rival in a ticked club
- **GIVEN** PlayerTwelve ticks Rivals and the community Night Owls, and PlayerThirteen is their rival and a Night Owls member
- **WHEN** PlayerTwelve's 1x2 `Account Stats` lists PlayerThirteen
- **THEN** the row wears `RIVAL` and `NO`
- **AND** it carries the split mark

#### Scenario: a countryman
- **GIVEN** PlayerFourteen ticks their country community, United States, and PlayerFifteen is a member of it
- **WHEN** PlayerFourteen's 1x2 `Account Stats` lists PlayerFifteen
- **THEN** the row wears `US` and no mark

### Requirement: PROGWID-008 An empty peer list says why
A peer list with no site player and no board-only rival to show MUST read "Choose who your peers are on your Account
page." when the player has nothing ticked, and "No peers yet." otherwise.

#### Scenario: nothing ticked
- **GIVEN** PlayerSixteen saved their peer choice with nothing ticked
- **WHEN** their 1x2 `Account Stats` loads
- **THEN** the list reads "Choose who your peers are on your Account page."

### Requirement: PROGWID-009 The Competitive Level graph
`Competitive Level` MUST draw, for each mix it reads (see PROGWID-002), a Singles line and a Doubles line of the
player's competitive levels from their rating history on that mix (see RATING-011), each of the two only while its box
is ticked, against time, with levels to two decimals on the vertical axis and no Combined line. Each line MUST be
named by its type and the mix as the Widget schema writes it (see HOME-018) - "Singles · Phoenix2" - and drawn in the
singles or doubles color of the theme the page wears (see THEME-001). With more than one mix the page's mix MUST draw
solid and every other dashed; a graph whose lines are all solid MUST fill the area under each.

#### Scenario: two mixes
- **GIVEN** PlayerSeventeen's `Competitive Level` ticks Phoenix and Phoenix 2 and their home page shows Phoenix 2
- **WHEN** the graph draws
- **THEN** the Phoenix 2 lines are solid and the Phoenix lines dashed
- **AND** no area under any line is filled

### Requirement: PROGWID-010 Which readings the graph plots
A history row MUST plot on a type's line only when the row's pass count on the mix is at least 20, its level for that
type is above 5, and it falls within the `Range`, counted back from now. A type with at least two such rows MUST draw
its line; a type with fewer but with at least one valid row - one with at least 20 passes and a level above 5, whatever
its date - MUST instead draw a dashed level line in its type's color at its last valid reading, labelled with the mix
as the Widget schema writes it, the type and that level to one decimal; a type with no valid row MUST draw nothing. A
graph with no line to draw MUST read "Your level history starts tracking with your next import." and an `Import
Scores` link to `/UploadPhoenixScores`, even when a level line would have been drawn.

| A row on a type's line | Plotted |
|---|---|
| pass count under 20 | no |
| level at or below 5 | no |
| older than the `Range` | no; it can still set the level line |
| any other | yes |

#### Scenario: early readings are left out
- **GIVEN** PlayerEighteen's Phoenix history has rows at 4, 11, 25, 40 and 60 passes, every level above 15
- **WHEN** their `Competitive Level` draws with `Range` All
- **THEN** each line plots the three rows from 25 passes up

#### Scenario: where Phoenix left off
- **GIVEN** PlayerNineteen's `Competitive Level` ticks Phoenix and Phoenix 2 with a `Range` of 3 months, and their last valid Phoenix Singles reading, a year ago, is 20.43
- **WHEN** the graph draws beside their Phoenix 2 lines
- **THEN** a dashed level line labelled "Phoenix Singles 20.4" crosses the graph

### Requirement: PROGWID-011 Competitive Level settings
The `Competitive Level` settings MUST offer a box each for Phoenix, Phoenix 2, Rise and Rise Arcade, `Range` - All, 3,
6 or 12 Months - and a Singles and a Doubles box. A widget never configured MUST follow its page's mix, show All and
tick both types, and its settings MUST open with the box of the mix it draws ticked: its page's mix, or Phoenix when
that is none of the four. Saving MUST keep the mixes ticked, so saving such a widget's settings with that box left
ticked keeps it on that mix whatever its page later shows; saving with no mix ticked MUST make the widget follow its
page's mix, and saving with neither type ticked MUST keep both.

#### Scenario: both types unticked
- **GIVEN** PlayerTwenty's `Competitive Level` settings are open
- **WHEN** they untick Singles and Doubles and Save
- **THEN** the graph draws both the Singles and the Doubles lines

#### Scenario: settings opened on a Rise page
- **GIVEN** PlayerTwenty's `Competitive Level` was never configured and their home page shows Rise
- **WHEN** they open its settings
- **THEN** the Rise box is ticked and the other three are not

### Requirement: PROGWID-012 The folders Folder Levels shows
`Folder Levels` MUST show the folders saved in its settings, in their saved order, up to as many as its size holds;
with none saved it MUST show folders picked around the player's competitive levels on the mix it reads, worked out
afresh each time it loads, as the table says. A picked folder holding no chart on that mix MUST be left out, and a
widget with no folder left to show MUST read "Pick the folders you're working on."

| Size | Folders it holds |
|---|---|
| 1x1 | 1 |
| 2x1 | 2 |
| 2x2 | 4 |
| 2x3 | 7 |

| Suggested folders | Rule |
|---|---|
| order | singles first, then alternating singles and doubles; when one type runs out the other fills the rest |
| each type's walk | its own competitive level rounded down, then one up, one down, two up, two down, and so on |
| levels | singles 1 to 26, doubles 1 to 29; a competitive level outside them starts the walk at the nearest end |

#### Scenario: a fresh 2x2
- **GIVEN** PlayerTwentyOne has saved no folders, and their Phoenix Singles and Doubles competitive levels are 20.7 and 22.1
- **WHEN** their 2x2 `Folder Levels` loads on Phoenix
- **THEN** it shows S20, D22, S21 and D23, in that order

### Requirement: PROGWID-013 How Folder Levels draws a folder
`Folder Levels` MUST work each folder's level out from the player's records on the mix each time it loads (see
FOLDER-002, FOLDER-003, FOLDER-004), and MUST draw it as the table says, with the folder grade in its grade's color
and glow and the completion as FOLDER-005 words it, and the folder bar as FOLDER-006 draws it. A folder with no folder
grade MUST show "—" in place of a letter.

| Size | Each folder |
|---|---|
| 1x1 | the whole cell: the folder's difficulty bubble, the grade, the completion, a slim bar without tier ticks, and the count line |
| 2x1 | one row: a small bubble, the grade and the completion, over a slim bar without tier ticks |
| 2x2, 2x3 | one row: a small bubble and the count line, the grade and the completion, over a full bar with tier ticks |

| The count line | Reads |
|---|---|
| a Folder Lamp | "{size} charts" |
| any other folder | "{passed} of {size} · {left} to Folder Lamp" |

#### Scenario: one folder short of a lamp
- **GIVEN** PlayerTwentyTwo has passed 96 of the 97 charts in Phoenix's S22 folder
- **WHEN** their 2x2 `Folder Levels` shows S22
- **THEN** the row reads "96 of 97 · 1 to Folder Lamp" and "98% complete"

### Requirement: PROGWID-014 Folder Levels settings
The `Folder Levels` settings MUST offer `Mix` - "Follow current mix", Phoenix, Phoenix 2, Rise or Rise Arcade - and
the folders, headed "{picked} of {holds} folders" for the widget's size, with each picked folder as a chip that
removes it, a `Reset` that replaces the picks with suggested folders (see PROGWID-012), and a `Select Folders` button
opening the folder grid of the mix's singles, doubles and, where it has any, CO-OP folders. In the grid a tap MUST add
an unpicked folder while there is room and remove a picked one, and once the size is full every unpicked folder MUST
be greyed out and take no tap. Settings MUST open on the saved folders, as many as the size holds, or on the suggested
folders when none is saved, and Save MUST keep the picks shown, so saving the suggested folders keeps them as the
widget's own. The panel's suggestions MUST read the player's competitive levels on the mix the widget reads (see
PROGWID-002), and its chips and grid MUST name that mix's folders.

#### Scenario: a full widget
- **GIVEN** PlayerTwentyThree's 2x1 `Folder Levels` settings hold S20 and D22
- **WHEN** they tap S24 in the folder grid
- **THEN** S24 is greyed out and not picked
- **AND** the heading still reads "2 of 2 folders"

#### Scenario: suggested folders on a Rise page
- **GIVEN** PlayerTwentyThree's 2x2 `Folder Levels` has no folder saved and follows their page, which shows Rise, where their Singles and Doubles competitive levels are 18.4 and 16.2
- **WHEN** they open its settings
- **THEN** the picked folders read S18, HD16, S19 and HD17
- **AND** the folder grid holds no CO-OP folder
