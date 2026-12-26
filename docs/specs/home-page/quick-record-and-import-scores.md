---
prefix: QUICKREC
---
# Quick Record and Import Scores - the two widgets that bring scores in

## Purpose

Two widgets on a player's home page bring scores onto PIU Scores without leaving it. Quick Record types a score in:
the player searches a chart, records it with the Record Score form, and the widget clears for the next one. Import
Scores starts an official import from the player's PIUGAME account, with a login typed in the widget or one a device
remembers; on Rise and Rise Arcade it offers the PIU Scores Watcher download instead, and on XX and the older mixes it
points to the spreadsheet upload. This spec says which mix each widget works on, what each shows from first view to
the end of a save or an import, and what the Import Scores settings hold. The official PIU site and the PIU Scores
Watcher are outside PIU Scores; their behavior is not described here. The home page itself (see HOME-009), the Record
Score form (see RECORD-001), how a chart search matches (see SEARCH-006), the ways each mix's scores arrive (see
IMPORT-002), when an official import may start (see IMPORT-010), what PIU Scores does with a PIUGAME password (see
IMPORT-014), which card an import reads (see IMPMAP-002) and Record broken scores as your best (see BEST-008) have
their own specs.

## Requirements

### Requirement: QUICKREC-001 Two widgets in the Add Widgets panel
Quick Record and Import Scores MUST each be offered in the Add Widgets panel as one card, reading as the table says,
at the one size and on every mix, XX and the older mixes included, as HOME-009 lists.

| Widget | Its card |
|---|---|
| Quick Record | "Quick Record", "Record a score by hand for any chart." |
| Import Scores | "Import Scores", and one line saying that it imports the player's scores from the official site, remembered, in one tap and in the background |

#### Scenario: the Import Scores card in Spanish
- **GIVEN** PlayerOne's page is written in Spanish and shows Prime 2
- **WHEN** they open the Add Widgets panel
- **THEN** the Import Scores card's name and description are in Spanish

### Requirement: QUICKREC-002 The mix each widget works on
Each widget MUST work on the mix its Mix setting gives, as the table says; the setting MUST be saved with that widget
alone, and a widget whose setting changes, or that follows the current mix when the page's mix changes, MUST start
over from its first step on the new mix.

| Mix setting | The mix the widget works on |
|---|---|
| Follow current mix, the setting for a new widget | the mix the home page shows (see HOME-006) |
| Phoenix | Phoenix, whatever the page shows |
| Phoenix 2 | Phoenix 2, whatever the page shows |
| All mixes | the mix picked in the widget: until one is picked the widget shows only a picker, "Record to" on Quick Record and "Import to" on Import Scores, reading "Select a mix" and listing every mix newest first, Phoenix 2, Rise, Rise Arcade and Phoenix leading and The 1st Dance Floor last |

#### Scenario: following the mix in view
- **GIVEN** PlayerTwo's Quick Record follows the current mix, and their home page has no mix of its own
- **WHEN** their mix in view is XX
- **THEN** Quick Record records to XX

#### Scenario: a pinned widget
- **GIVEN** PlayerTwo's Import Scores is set to Phoenix 2
- **WHEN** their home page shows Phoenix
- **THEN** Import Scores imports from Phoenix 2

### Requirement: QUICKREC-003 Quick Record can remember its last mix
Under All mixes, Quick Record's settings MUST offer "Remember last mix", and only there. While it is ticked, the mix
picked in that widget MUST be kept on the player's account for that one widget (see ACCOUNT-014), and the widget MUST
open on that mix the next time it loads, skipping the picker; with it unticked, the widget MUST open on the picker.
Saving any other Mix setting MUST turn it off.

#### Scenario: back on a remembered mix
- **GIVEN** PlayerThree's Quick Record is set to All mixes with Remember last mix ticked, and they last picked XX in it
- **WHEN** they open their home page
- **THEN** the widget opens on XX's chart search, with no picker

### Requirement: QUICKREC-004 Search a chart, then record it
Once its mix is known, Quick Record MUST show a chart search labelled "Search a chart" with the hint "Name, or
shorthand like S18", over every chart of that mix, matching and ordering as every chart picker does (see SEARCH-006).
Picking a chart MUST open the Record Score form for that chart on the widget's mix (see RECORD-001), filled with the
player's record there (see RECORD-002). The widget's title bar MUST show the mix's name and, once a chart is picked,
its jacket and difficulty, with a close button titled as the table says; Quick Record MUST NOT open a chart's page or
details.

| The widget holds | The close button | Pressing it |
|---|---|---|
| a picked chart | "Change chart" | drops the chart and goes back to the search, on the same mix |
| no chart, under All mixes | "Change mix" | goes back to the picker |
| no chart, on any other Mix setting | not shown | - |

#### Scenario: picking a chart
- **GIVEN** PlayerFour's Quick Record works on Phoenix
- **WHEN** they pick Kugutsu S25 from the search
- **THEN** the Record Score form opens for Kugutsu S25 on Phoenix
- **AND** the title bar shows Phoenix, Kugutsu's jacket and S25, with "Change chart"

### Requirement: QUICKREC-005 A save flashes, then the search comes back
After the form saves, Quick Record MUST show "Recorded", the song's name and what was saved - on a Phoenix-scored mix
the letter grade the score earns on the mix, marked when broken, and the score with thousands separators; on an older
mix the letter grade, with "⨯" after it when broken, and the score when one was given - for 1.4 seconds, its title
bar empty, then MUST go back to the chart search on the same mix with no chart picked. The widget's own confirmation
MUST be the only one the save shows.

#### Scenario: a Phoenix save
- **GIVEN** PlayerFive has picked Kugutsu S25 in Quick Record on Phoenix
- **WHEN** they save 985,320
- **THEN** the widget shows "Recorded", Kugutsu, the SS+ grade and 985,320

#### Scenario: the flash ends
- **GIVEN** PlayerFive's Quick Record on Phoenix shows "Recorded" for Kugutsu
- **WHEN** 1.4 seconds pass
- **THEN** the widget shows "Search a chart", still on Phoenix, with no chart picked

### Requirement: QUICKREC-006 What Import Scores offers on each kind of mix
Import Scores MUST show, for the mix it works on, what the table says, and nothing from another row.

| Mix | The widget |
|---|---|
| Phoenix, Phoenix 2 | the import (see QUICKREC-007 and QUICKREC-008) |
| Rise, Rise Arcade | "{0} records your RISE plays as you play.", naming the PIU Scores Watcher; the same "Download for Windows" button as the Import Scores page (see IMPORT-004); and "How it works", linking `/UploadPhoenixScores`; no username, password or Import button |
| XX and the older mixes | "{0} scores import from a spreadsheet.", naming the mix, and an "Upload file" button that opens `/UploadPhoenixScores` |

#### Scenario: Rise
- **GIVEN** PlayerSix's Import Scores works on Rise
- **WHEN** the widget renders
- **THEN** it offers "Download for Windows" and "How it works"
- **AND** it asks for no PIUGAME login

#### Scenario: an older mix
- **GIVEN** PlayerSix's Import Scores works on XX
- **WHEN** the widget renders
- **THEN** it says "XX scores import from a spreadsheet." with an "Upload file" button

### Requirement: QUICKREC-007 Importing with a typed login
While the device holds no remembered password, Import Scores on Phoenix and Phoenix 2 MUST show the PIUGAME username
and password fields, each labelled with the official site's name and marked for password managers the same way as
every PIUGAME login field on the site, beside an Import button titled "Import Scores" that MUST stay off until both are
typed. Import MUST start an official import with that login (see IMPORT-008); the widget MUST NOT keep the login (see
IMPORT-014).

#### Scenario: one field typed
- **GIVEN** PlayerSeven's device holds no remembered password, and they have typed only a username in Import Scores
- **WHEN** the widget renders
- **THEN** its Import button is off

### Requirement: QUICKREC-008 Importing with a remembered password
While the device holds a remembered password (see QUICKREC-014), Import Scores on Phoenix and Phoenix 2 MUST show
"Saved credentials loaded", then "Game tag: {tag}" naming the game tag the player's last official import read, when
there is one, and an "Import Scores" button that MUST start an official import with the remembered login, asking for
no password. When the remembered password cannot be unlocked, the widget MUST say "Couldn't unlock your saved
password. Enter it to import." above the username and password fields of QUICKREC-007 (see IMPORT-016).

#### Scenario: a one-press import
- **GIVEN** PlayerEight's device remembers their PIUGAME login, and their last import read the game tag EIGHTMAIN
- **WHEN** they open their home page on Phoenix 2
- **THEN** Import Scores shows "Saved credentials loaded" and "Game tag: EIGHTMAIN"
- **AND** its Import Scores button needs no password

### Requirement: QUICKREC-009 Which card the widget imports, and broken scores
An import from the widget MUST read the game card the Import Scores page last imported with and kept on the account,
or the account's active card when none is kept (see IMPMAP-002); the widget MUST NOT list the account's cards or keep
one. Whether it records broken scores as the player's best MUST be read when Import is pressed (see BEST-008).

#### Scenario: never imported from the page
- **GIVEN** PlayerNine has only ever imported from the widget, and their PIUGAME account's active card is NINEALT
- **WHEN** they press Import in the widget
- **THEN** the import reads NINEALT

### Requirement: QUICKREC-010 A refused start, and a sign-in that fails
Pressing Import MUST at once show the import as starting (see QUICKREC-011), and MUST then answer as the table says
when the import does not start. Whether a start is allowed is the official import's rule (see IMPORT-010); a refused
start MUST leave the widget showing what it showed before the press, with the line saying why the last run failed,
when there was one.

| What happened | The widget |
|---|---|
| an official import of the player's is already running | back to the form, and a notice "An import is already running" |
| the last import on this mix began a short while ago | back to the form, and an error notice "You can import again in {0} min.", the minutes left rounded up and never less than 1 |
| the official site does not take the login | back to the form, with a message under it; a typed login stays in its fields, and nothing is imported (see IMPORT-009) |
| the remembered password cannot be unlocked | as QUICKREC-008 says |

#### Scenario: pressing again too soon
- **GIVEN** PlayerTen's last Phoenix 2 import began moments ago, and its line says it could not finish
- **WHEN** they press Import in the widget on Phoenix 2
- **THEN** a notice says how many minutes are left before they can import again
- **AND** the line saying why the last run failed is still shown

### Requirement: QUICKREC-011 The widget follows the import while it runs
From the press until the import ends, while the page stays open, Import Scores MUST show a spinner, a status line and
"You can leave this page."; the status line MUST read "Starting import…" at the press and then each status the
import reports on the widget's mix, worded as the import words it, without the mix name the Import Scores page puts
before it (see IMPORT-011). A second press MUST NOT be possible while it shows. The import MUST go on whether the page
stays open or not (see IMPORT-008); a widget loaded again while it runs MUST show its form until the import ends
(see QUICKREC-012).

#### Scenario: an import under way
- **GIVEN** PlayerEleven pressed Import in the widget on Phoenix
- **WHEN** the import reports "Saving chart result 40 of 120"
- **THEN** the widget's status line reads "Saving chart result 40 of 120"
- **AND** it says "You can leave this page."

### Requirement: QUICKREC-012 How an import ends in the widget
When an import of the player's on the widget's mix reports "Charts finished saving" while the widget is open, however
it was started, Import Scores MUST show "Import complete" with "Imported {0} new scores", counting the scores the
import reported saving since the widget's last Import press or, without one, since the widget loaded, or "No new
scores found" when it counts none, and with at least one MUST offer "View your session", linking
`/Player/{player}/Sessions`. It MUST stay on Import complete until the page is next loaded or its Mix setting
changes. When such an import reports an error, the widget MUST show the error line the import reports under the form,
worded as the import words it, and Import MUST be usable again.

| The import reports | The widget |
|---|---|
| "Charts finished saving", having saved scores | "Import complete", "Imported {0} new scores", "View your session" |
| "Charts finished saving", having saved none | "Import complete", "No new scores found" |
| an error | the form again, the error line under it |

#### Scenario: an import with nothing new
- **GIVEN** PlayerTwelve's widget import on Phoenix 2 is running and has saved no scores
- **WHEN** the import reports "Charts finished saving"
- **THEN** the widget shows "Import complete" and "No new scores found"
- **AND** no "View your session" link is shown

### Requirement: QUICKREC-013 The Import Scores settings
The Import Scores settings MUST hold the controls in the table. Save MUST keep the Mix setting and "Skip the game-tag
step" with that widget and the broken-score choice on the account (see BEST-009); Cancel MUST keep none of them;
remembering or forgetting a password MUST take effect at once, whatever is pressed after it.

| Control | What it is |
|---|---|
| Mix | Follow current mix, Phoenix, Phoenix 2, All mixes (see QUICKREC-002) |
| "Skip the game-tag step", with its caption | a box, ticked for a new widget, kept with the widget; the widget imports the same way ticked or not (see QUICKREC-009) |
| "Record broken scores as your best" | Follow current mix, Always, Never, with its help (see BEST-009) |
| "Sending your scores to {0} or another community tool is managed from {1}." | names PIU Tracker, linking out, and Community Tools, linking `/CommunityTools`; the settings hold no option that sends the player's session anywhere |
| "Remember my password on this device" | ticked when the settings open while the device holds a remembered password; see QUICKREC-014 |
| Cancel, Save | as above |

#### Scenario: Cancel after remembering
- **GIVEN** PlayerThirteen opened Import Scores' settings and stored their login with Remember my password on this device
- **WHEN** they press Cancel
- **THEN** the device still holds the remembered password
- **AND** the widget shows "Saved credentials loaded"

### Requirement: QUICKREC-014 Remembering a password from the settings
Ticking "Remember my password on this device" in the Import Scores settings MUST first show the explanation the Import
Scores page shows, "Before we remember your password", whenever the account has not accepted it on the page, in any
widget's settings or in the menu's import (see IMPORT-015); Cancel there MUST leave the box unticked and remember
nothing. Once accepted, while the device holds no remembered password, the settings MUST show a username field, a
password field and Store, which MUST stay off until both are typed. Store MUST first sign in to the official site of the
mix the widget works on, which under "All mixes" is the home page's, or Phoenix 2's when that mix has none, with the
login typed, and MUST be off while it does. Only when the site takes the login, whether or not its account has a game
profile yet, MUST Store keep it on that device, in a form only PIU Scores can unlock, for that account alone, and say
"Password saved on this device". When the site does not take it the settings MUST say "Invalid username or password.",
and when it cannot be asked, or the login cannot be kept, "Could not save your password"; either way it MUST keep
nothing and leave what was typed in the fields (see IMPORT-009). While the device holds a remembered password the
settings MUST show "Saved on this device" with Forget here and Forget everywhere (see IMPORT-017), and the widget
beneath MUST show the change as soon as it is made. Unticking the box MUST forget nothing.

#### Scenario: storing a login
- **GIVEN** PlayerFourteen has accepted the explanation before, and their device holds no remembered password
- **WHEN** they type their PIUGAME login in the settings and press Store
- **THEN** the settings say "Password saved on this device" and show "Saved on this device"
- **AND** the widget shows "Saved credentials loaded"

#### Scenario: a mistyped password isn't kept
- **GIVEN** PlayerFourteen has accepted the explanation before, and their device holds no remembered password
- **WHEN** they type a password their PIUGAME account does not take and press Store
- **THEN** the settings say "Invalid username or password.", and the fields still hold what was typed
- **AND** the device holds no remembered password

### Requirement: QUICKREC-015 Nothing in either widget acts while the home page is arranged
While the player is arranging their home page, Quick Record's mix picker, chart search and Record Score form, and
Import Scores' mix picker, fields, Import buttons and "Upload file", MUST be off; the "Download for Windows" button
MUST carry no link and "How it works" MUST NOT link anywhere, and Quick Record's title bar holds neither its mix nor
its chart (see HOME-007). So nothing is recorded, imported or downloaded while the page is arranged.

#### Scenario: arranging a Rise page
- **GIVEN** PlayerFifteen's Import Scores works on Rise
- **WHEN** they start arranging their home page
- **THEN** "Download for Windows" carries no link
- **AND** "How it works" is not a link
