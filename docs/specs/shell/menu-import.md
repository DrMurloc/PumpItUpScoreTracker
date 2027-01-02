---
prefix: MENUIMP
---
# The menu's import - your scores, without leaving the page

## Purpose

A signed-in player can import their official scores from the panel of the menu and the search, on any page: one press
with a password this device remembers, or a small form without one. It imports what the Import Scores widget of the
home page does, the same way (see QUICKREC-009 to QUICKREC-012), and says the same things; this spec states where it
stands, what it shows and where it differs. What an official import does and when one may start (see IMPORT-008,
IMPORT-010), what becomes of a PIUGAME password (see IMPORT-014, IMPORT-015) and the page with everything else about
importing (see SESSIMP-011) have their own specs, as does the panel (see NAV-026, NAV-029). The official PIU site and
the PIU Scores Watcher are outside PIU Scores; their behavior is not described here.

## Requirements

### Requirement: MENUIMP-001 Where it stands, and when it is there
A signed-in player's panel MUST hold the import where the table says. While something is typed it MUST be there only as
long as the mix's importer (see NAV-024) is the marked row; a mouse that crosses other rows MUST NOT take it away. A
visitor who has not signed in MUST NOT see it.

| Screen | With the box empty | With the importer marked |
|---|---|---|
| 960 pixels and up | at the foot of the panel's left side | the same spot |
| below 960 pixels | first in the sheet, over "Recent pages" | after the rows the search found |

#### Scenario: typing the import's name
- **GIVEN** PlayerOne is signed in, with Phoenix 2 in view and the panel open
- **WHEN** they type "upload"
- **THEN** the answer is Import Scores, and the import is there

#### Scenario: typing something else
- **GIVEN** PlayerOne is signed in, with Phoenix 2 in view and the panel open
- **WHEN** they type "gargoyle"
- **THEN** the import is not there

### Requirement: MENUIMP-002 What it offers on each kind of mix
The import MUST work on the mix in view, and MUST show for it what the table says and nothing from another row.

| Mix in view | It shows |
|---|---|
| Phoenix, Phoenix 2 | the import (see MENUIMP-004, MENUIMP-006) |
| Rise, Rise Arcade | "{0} records your RISE plays as you play.", naming the PIU Scores Watcher, and "How it works", which opens `/UploadPhoenixScores` |
| XX and the older mixes | "{0} scores import from a spreadsheet.", naming the mix, and "Upload file", which opens `/UploadXXScores` |

#### Scenario: Rise
- **GIVEN** PlayerTwo is signed in and viewing Rise
- **WHEN** they open the panel
- **THEN** it says "PIU Scores Watcher records your RISE plays as you play." with "How it works"
- **AND** it asks for no PIUGAME login

### Requirement: MENUIMP-003 It imports the way the widget does, and leaves the rest to the page
An import started here MUST read the game card and the broken-score choice the account has kept, as QUICKREC-009 says,
and MUST sign in at the press and then run in the background, as IMPORT-008 says. Choosing a card, the broken-score
choice, the Score check, the console script and recent imports MUST NOT be here: they are in Import options on the
player's Sessions page (see SESSIMP-011). On a page that holds an Import Scores widget too, or on the player's own
Sessions page (see SESSIMP-008), an import one of them starts, and a password one of them remembers or forgets, MUST
show on the other.

#### Scenario: a card picked on the page
- **GIVEN** PlayerThree chose the card THREEALT in Import options
- **WHEN** they import from the menu
- **THEN** the import reads THREEALT

### Requirement: MENUIMP-004 With a remembered password it is one press
While the device holds a remembered password, the import MUST show the game tag the player's last official import read,
when there is one, over "Saved on this device", and beside it an "Import Scores" button, which MUST start the import
with the remembered login and ask for nothing.

#### Scenario: importing from any page
- **GIVEN** PlayerFour's device remembers their PIUGAME login, and their last import read the game tag FOURMAIN
- **WHEN** they open the panel on `/Charts` with Phoenix 2 in view
- **THEN** it shows FOURMAIN over "Saved on this device"
- **AND** Import Scores starts a Phoenix 2 import

### Requirement: MENUIMP-005 Forgetting the password is under the game tag
Pressing the game tag, or "Saved on this device" where there is none, MUST show "Forget here" and "Forget everywhere",
and pressing it again MUST hide them. Each MUST forget what IMPORT-017 says, after which the import MUST show what it
shows without a remembered password.

#### Scenario: forgetting on this device
- **GIVEN** PlayerFour's panel shows FOURMAIN over "Saved on this device"
- **WHEN** they press FOURMAIN, then "Forget here"
- **THEN** the device holds no remembered password, and the import is one "Import Scores" button

### Requirement: MENUIMP-006 Without one, a button opens a form
While the device holds no remembered password, the import MUST be one "Import Scores" button, which MUST open a form in
its place with the cursor in its first field: "PIUGame.com Username", "PIUGame.com Password", the box "Remember my
password on this device", and an "Import Scores" button that MUST stay off until both fields hold something. The two
fields MUST be marked for password managers as every PIUGAME login field on the site is, and MUST be in the page only
while the form is open or, out of sight, while the official site is asked about what they hold, so that no password
manager offers itself anywhere else.

#### Scenario: one field typed
- **GIVEN** PlayerFive's device holds no remembered password, and they have opened the form
- **WHEN** they type only a username
- **THEN** the form's Import Scores button is off

#### Scenario: a page with the form closed
- **GIVEN** PlayerFive has not opened the form
- **WHEN** a page loads
- **THEN** no username or password field is in it

### Requirement: MENUIMP-007 Enter goes on, Escape drops it
In the form, Enter in the username MUST go to the password, and in the password MUST start the import. Escape in
either, and the form's ✕, "Close", MUST close the form and drop what was typed, Escape leaving the cursor in the search
box and the panel open. A `/` typed in either field MUST be typed there (see NAV-025).

#### Scenario: changing their mind
- **GIVEN** PlayerFive has typed a username and a password in the form
- **WHEN** they press Escape, then Import Scores
- **THEN** the form opens with both fields empty

### Requirement: MENUIMP-008 Remember explains itself first
Ticking "Remember my password on this device" MUST first show "Before we remember your password" (see IMPORT-015) when
the account has not accepted it anywhere yet: on the Sessions page, in a widget's settings or here. Cancel MUST leave
the box unticked, and "I understand — remember it" MUST tick it; either way what was typed MUST still be in the
fields.

#### Scenario: reading it and saying no
- **GIVEN** PlayerFive has typed their PIUGAME login in the form and has never accepted the explanation
- **WHEN** they tick the box and press Cancel
- **THEN** the box is not ticked, and the fields still hold the login

### Requirement: MENUIMP-009 A password is kept only once PIUGAME has taken it
A login typed here MUST be remembered only when the box is ticked and the official site has taken it, and then on this
device, in a form only PIU Scores can unlock, for that account alone. Once the site has taken it, it MUST be gone from
the form, remembered or not. When it cannot be remembered the import MUST go on, and say "Could not save your
password".

#### Scenario: importing and remembering
- **GIVEN** PlayerFive has accepted the explanation, typed their PIUGAME login and ticked the box
- **WHEN** they press Import Scores and the official site takes the login
- **THEN** the import runs, and the device remembers the password

#### Scenario: a mistyped password isn't kept
- **GIVEN** PlayerFive has ticked the box and typed a password their PIUGAME account does not take
- **WHEN** they press Import Scores
- **THEN** the form says "Invalid username or password."
- **AND** the device holds no remembered password

### Requirement: MENUIMP-010 What a press says when no import starts
When pressing Import Scores starts no import, the panel MUST show what the table says, and the press MUST import
nothing. Whether a start is allowed is the official import's rule (see IMPORT-010).

| What happened | It shows |
|---|---|
| the official site does not take the login, typed or remembered | the form, still holding what was typed, with "Invalid username or password." under it and the cursor in the password |
| the remembered password cannot be unlocked (see IMPORT-016) | the form, empty, under "Couldn't unlock your saved password. Enter it to import." |
| the last import on this mix began a short while ago | what it showed before the press, with "You can import again in {0} min." under it, the minutes counted as IMPORT-010 says |
| the official site cannot be reached | what it showed before the press, the form still holding what was typed, with "Could not reach PIUGAME, try again later" under it |
| an official import of the player's is already running | what it showed before the press, with "An import is already running" under it |

#### Scenario: pressing again too soon
- **GIVEN** PlayerFour's last Phoenix 2 import began moments ago and has finished, and their device remembers the password
- **WHEN** they press Import Scores
- **THEN** it says how many minutes are left before they can import again
- **AND** FOURMAIN and Import Scores are still there

### Requirement: MENUIMP-011 It shows an import running, on every page
From the press until the import ends, the import MUST show a spinner, a status line and "You can leave this page." in
place of anything to press. The status line MUST read "Starting import…" at the press, and then what QUICKREC-011 says.
The import MUST go on when the panel closes or the page changes (see IMPORT-008), and a page opened while one runs,
however it was started, MUST show it from the first progress it hears of, as the avatar does (see IMPORT-012).

#### Scenario: three pages later
- **GIVEN** PlayerFour started an import from the menu on `/Charts` and has gone on to `/Titles`
- **WHEN** the import reports "Saving chart result 40 of 120" and they open the panel
- **THEN** the import reads "Saving chart result 40 of 120" and "You can leave this page."

### Requirement: MENUIMP-012 How an import ends in the menu
When an import on the mix in view ends, the import MUST show "Import complete" with the count QUICKREC-012 gives and,
when that is one or more, "View your session", which opens the player's Sessions page, until the player opens another
page. When the import reports an error, it MUST show the error line, worded as the import words it, under what it shows
with or without a remembered password (see MENUIMP-004, MENUIMP-006), and never the form, whose login the site has
taken.

#### Scenario: fourteen new scores
- **GIVEN** PlayerFour started an import from the menu, and it has saved 14 scores
- **WHEN** it reports "Charts finished saving"
- **THEN** the panel says "Import complete" and "Imported 14 new scores", with "View your session"

### Requirement: MENUIMP-013 It waits for the connection, and the panel does not
Importing needs the page's live connection. While that is not up, everything to press in it MUST be off on Phoenix and
Phoenix 2, over "Importing needs a connection." once it takes longer than a moment; the rest of the panel MUST work
without waiting for it (see PAGE-003), and none of its rows MUST move when those words come or go.

#### Scenario: the connection has dropped
- **GIVEN** PlayerFour has `/Charts` open, and its live connection has dropped
- **WHEN** they open the panel
- **THEN** Import Scores is off, over "Importing needs a connection."
- **AND** the search and every link of the menu work

#### Scenario: a page that is still connecting
- **GIVEN** PlayerFour opens the menu on their phone while the page has no live connection yet
- **WHEN** "Importing needs a connection." appears a moment later
- **THEN** every row below the import stands where it stood
