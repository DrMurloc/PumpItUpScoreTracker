---
prefix: IMPORT
claims:
  routes: [/UploadPhoenixScores]
  api: [POST api/phoenixScores/import]
---
# Import Scores - importing from your PIUGAME account, and how each mix's scores arrive

## Purpose

A signed-in player brings their scores onto PIU Scores from the Import Scores page, `/UploadPhoenixScores`. On Phoenix
and Phoenix 2, which each have an official PIU site, the page is a form: the player gives their PIUGAME username and
password, picks a game card, and PIU Scores signs in to the official site for them and imports their new and improved
scores in the background, showing its progress live while the avatar in the app bar pulses on every page. On Rise and
Rise Arcade, which keep their scores inside the game, the page offers the PIU Scores Watcher download beside the
spreadsheet upload; on the older mixes it points to Upload XX Scores. A player may let a device remember their PIUGAME
password for later imports, and a script holding a player's personal token can start the same import with
`POST api/phoenixScores/import`. This spec says which ways each mix's scores arrive, what the page offers and shows,
when an import may start, what may be saved while one runs, and what PIU Scores does with a PIUGAME password. The
official PIU site and the PIU Scores Watcher are outside PIU Scores; their behavior is not described here. What an
import reads from the official site and which board tag it links (see IMPMAP-001), the Score check and its deep scan
(see CHECK-001), Recent imports and imports a restart cuts short (see IMPHIST-003), the spreadsheet upload (see
SHEET-001), Upload XX Scores (see XXUP-001), the Record Score form (see RECORD-001), what becomes a record (see
BEST-003), how an import is announced (see BATCH-007), the session it opens (see UNDO-001), the Import Scores widget's
own steps (see QUICKREC-006), the menu's import (see MENUIMP-001) and Mix Changes (see MIXDIFF-001) have their own
specs.

## Requirements

### Requirement: IMPORT-001 Import Scores is for signed-in players
`/UploadPhoenixScores` MUST be offered to signed-in players only: a visitor who is not signed in MUST be sent to
`/Login` with no return address (see SIGNIN-008).

#### Scenario: a visitor opens the page
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `/UploadPhoenixScores`
- **THEN** they are sent to `/Login`

### Requirement: IMPORT-002 The ways each mix's scores arrive
Each mix MUST take scores only by the ways the table gives it, and the Import Scores page MUST offer each mix the
ways marked as on the page. Which mixes keep a Phoenix score and which keep letter grades is the chart catalog's
rule (see CATALOG-002).

| Way in | Phoenix, Phoenix 2 | Rise, Rise Arcade | XX and the older mixes |
|---|---|---|---|
| An official import: Import on the page, the player's own Sessions page (see SESSIMP-003), the Import Scores widget (see QUICKREC-006), the menu's import (see MENUIMP-002), or `POST api/phoenixScores/import` (Phoenix only, see IMPORT-019) | yes, on the page | no | no |
| Import and check, and the deep scan, from the page's Score check (see CHECK-003) | yes, on the page | no | no |
| The console script and its CSV, in "Manual import — console script + CSV" (see SHEET-001) | yes, on the page | no | no |
| A spreadsheet of scores (see SHEET-001) | yes, on the page, in the same panel | yes, on the page | no |
| The PIU Scores Watcher, which posts each play through `POST api/v2/players/me/plays` (see IMPORT-004, PLAYAPI-001) | its download is not offered | yes, its download on the page | no |
| Any other tool through `POST api/v2/players/me/plays` (see PLAYAPI-001) | yes | yes | no |
| Upload XX Scores (see XXUP-001) | no | no | yes, the page's Upload file button leads there |
| The Record Score form (see RECORD-001) | a score | a score | a letter grade |
| `POST api/phoenixScores` (see RECORD-010) | yes | no | no |

#### Scenario: a Rise player looks for an import
- **GIVEN** PlayerOne's mix in view is Rise
- **WHEN** they open `/UploadPhoenixScores`
- **THEN** the page offers the PIU Scores Watcher download and the spreadsheet upload
- **AND** it asks for no PIUGAME username or password

### Requirement: IMPORT-003 What the page shows on each kind of mix
The page MUST show, for the mix in view, what the table says, and nothing from another row.

| Mix in view | The page |
|---|---|
| Phoenix, Phoenix 2 | the Import Scores card - the last import's line (see IMPHIST-004), then the import form (see IMPORT-005) - then the Score check (see CHECK-001), then Recent imports (see IMPHIST-003) and "Manual import — console script + CSV", both collapsed |
| Rise, Rise Arcade | one Import Scores card: the PIU Scores Watcher (see IMPORT-004) beside "Upload a spreadsheet" (see SHEET-001); no username, password or Import button |
| XX and the older mixes | the notice that the page does not apply to the mix (see CURMIX-009), saying "{0} scores import from a spreadsheet.", and an Upload file button to `/UploadXXScores` |

#### Scenario: Import Scores on XX
- **GIVEN** PlayerTwo's mix in view is XX
- **WHEN** they open `/UploadPhoenixScores`
- **THEN** the page says "XX scores import from a spreadsheet."
- **AND** its Upload file button goes to `/UploadXXScores`

### Requirement: IMPORT-004 The PIU Scores Watcher download is offered on Rise and Rise Arcade alone
On Rise and Rise Arcade the Import Scores card MUST lead with the PIU Scores Watcher: its name "PIU Scores Watcher",
"Play RISE. It does the rest.", a short description of what the app reads, a "Download for Windows" button that links
the app's latest installer, "What it looks at and sends", which opens the app's privacy page in a new tab, and
"Windows 10 or 11. When it asks for your token, get it from {0}.", whose link reads "Account → API" and opens
`/Account?tab=api` (see ACCOUNT-013). The download MUST be the card's one filled button until a spreadsheet is
picked, and no other mix's page MUST offer it. The app's name MUST read the same in every language.

#### Scenario: Phoenix 2 offers no download
- **GIVEN** PlayerThree's mix in view is Phoenix 2
- **WHEN** they open `/UploadPhoenixScores`
- **THEN** no "Download for Windows" button is shown

### Requirement: IMPORT-005 The import form
On Phoenix and Phoenix 2 the Import Scores card MUST hold the controls below. Import MUST stay off until a username
and a password are typed or the device holds a remembered password, and while an import runs the username and
password fields, Remember my password on this device, Forget here, Change Card, Record broken scores as your best and
Import MUST be off. Import MUST sit in the card's footer from 960 pixels wide and, narrower, in the bar
above the bottom nav (see NAV-016).

| Control | What it is |
|---|---|
| A one-line lede | says PIU Scores signs in to the player's PIUGAME account, imports their new and improved scores, and finishes in the background once started |
| Username and password fields | the PIUGAME login, marked for password managers the same way as every PIUGAME login field on the site, so a login a manager saved fills them; the password field says "Used to sign in, never stored — unless you turn on Remember below." Shown only while the device holds no remembered password |
| Remember my password on this device | see IMPORT-015; shown only while the device holds no remembered password, and off until both fields are filled |
| "Saved on this device", with Forget here | in place of the fields and Remember while the device holds a remembered password (see IMPORT-016) |
| Game Card | the account's game cards, or the card kept on the account, as IMPORT-006 says |
| Record broken scores as your best | the player's choice and its help (see BEST-009) |
| "Sending your scores to {0} or another community tool is managed from {1}." | names PIU Tracker, linking out in a new tab, and Community Tools, linking `/CommunityTools`; the form holds no option that sends the player's session anywhere, and an import hands it only to the tools that receive it (see PGSESS-001) |
| Import | starts an import (see IMPORT-008) |

#### Scenario: nothing typed yet
- **GIVEN** PlayerFour's device holds no remembered password
- **WHEN** they open `/UploadPhoenixScores` with Phoenix in view
- **THEN** Import is off until they type both a username and a password

### Requirement: IMPORT-006 Choosing a game card
The card an import reads MUST be chosen as the table says, the cards always listed from the mix in view's own
official site, and every Import on the page that imports with a card MUST keep that card, with its game tag, on the
account (see ACCOUNT-014) as the card later imports start from. When the card chosen is not the account's active card
on the official site, the import MUST make it the active card there before it reads. With a kept card and no list
on the page, Change Card MUST be shown, usable once a username and a password are typed, and MUST list the account's
cards; it MUST NOT be shown while the device holds a remembered password.

| The account has | Pressing Import |
|---|---|
| no card kept yet, one card on the official site | imports that card |
| no card kept yet, several cards | imports nothing: selects the active card in a Game Card list, and says "Choose a game card, then press Import again." |
| a card chosen in the Game Card list | imports that card |
| a kept card and no list on the page | shows "Game Card: {game tag}", and imports that card |

#### Scenario: two cards on a first import
- **GIVEN** PlayerFive's PIUGAME account holds the cards FIVEMAIN, the active one, and FIVEALT, and no card is kept on their account
- **WHEN** they type their login and press Import
- **THEN** the page says "Choose a game card, then press Import again."
- **AND** FIVEMAIN is selected in the Game Card list, and nothing is imported

### Requirement: IMPORT-007 The game cards read from the official site
The game cards MUST be read from the official site's game ID information page as the table says.

| Game ID information page | The game card |
|---|---|
| each profile box's name | its game tag |
| each profile box's `sub_profile` value | its card id |
| the name of the profile the site shows as current | the active card: the card whose game tag is that name |
| a profile box missing its name or its `sub_profile` value | dropped |
| no profile boxes, or no current profile name | no cards |

#### Scenario: a box with no card id
- **GIVEN** the official site lists the profiles SIXMAIN and SIXSIDE, and SIXSIDE's box carries no `sub_profile` value
- **WHEN** the page lists PlayerSix's cards
- **THEN** SIXMAIN alone is offered

### Requirement: IMPORT-008 Import signs in at the press and runs in the background
Once a start is allowed (see IMPORT-010), Import MUST sign in to the mix's official site with the login given, at
the press, and only once that sign-in succeeds MUST the import run, in the background, away from the page:
the page MUST say "You can leave this page.", and the import MUST carry on whether the page stays open or not. Until
its first scores arrive the page MUST show "Imported scores will appear here as they come in." over three placeholder
rows. Each import opens its own stored session (see UNDO-001) and is announced once its last score is saved (see
BATCH-007).

#### Scenario: leaving the page
- **GIVEN** PlayerSeven pressed Import on Phoenix 2 and the page says "You can leave this page."
- **WHEN** they open `/Charts` before the import ends
- **THEN** the import goes on and saves their scores

### Requirement: IMPORT-009 A failed PIUGAME sign-in goes no further
A PIUGAME sign-in that fails MUST show a message and MUST go no further, wherever the table says it is made: nothing is
imported, no card is listed and nothing is remembered, and the username and password the player typed MUST stay in
their fields.

| Where | Pressed |
|---|---|
| the Import Scores page | Import, Change Card, Remember my password on this device, Import and check, Deep scan (see CHECK-004) |
| the player's own Sessions page (see SESSIMP-003) | Import |
| the Import Scores widget (see QUICKREC-010) | Import |
| the Import Scores widget's settings (see QUICKREC-014) | Store |
| the menu's import (see MENUIMP-010) | Import Scores |

#### Scenario: a mistyped password
- **GIVEN** PlayerEight types a password their PIUGAME account does not take
- **WHEN** they press Import
- **THEN** the page shows a message
- **AND** nothing is imported

### Requirement: IMPORT-010 When an official import may start
An official import MUST start only as the table says, whichever way it is started: Import on the page, the player's
own Sessions page (see SESSIMP-003), the Import Scores widget (see QUICKREC-010), the menu's import (see MENUIMP-010),
Import and check or the deep scan, or `POST api/phoenixScores/import`. A refused start MUST import nothing. A refused
Import on the page MUST say what the table gives and MUST leave the page showing what it showed before the press - the
last run's scores, or the line saying why it failed - with Import usable again; the Score check says its own (see
CHECK-004).

| When | A start | Import on the page says |
|---|---|---|
| an official import of the player's is running, on any mix | refused | "An import is already running" |
| the last import on this mix began a short while ago | refused | "You can import again in {0} min.", the minutes left rounded up and never less than 1 |
| a deep scan, within that while | not refused by it; the deep scan is limited by its own monthly allowance instead (see CHECK-005) | - |
| otherwise | allowed | - |

#### Scenario: pressing again just after an import
- **GIVEN** PlayerNine's Phoenix import began moments ago and has finished
- **WHEN** they press Import again with Phoenix in view
- **THEN** the page says how many minutes are left before they can import again
- **AND** the scores the last import brought stay on the page

#### Scenario: another mix while one runs
- **GIVEN** PlayerNine's Phoenix 2 import is running
- **WHEN** they press Import with Phoenix in view
- **THEN** the page says "An import is already running"

### Requirement: IMPORT-011 The page follows the import live
While an import the player started is running, the page MUST show its progress as the table says, and MUST stop showing
the import as running when it reports "Charts finished saving" or an error. The status lines and error lines the import
reports MUST be in English in every language, and on this page each starts with the mix's name in brackets on a mix
other than Phoenix; the Import Scores widget and the menu's import show them without it (see QUICKREC-011,
QUICKREC-012, MENUIMP-011). Whether a finished or failed import shows in Recent imports, and what a failure means for
the scores it saved, are the import history spec's (see IMPHIST-002).

| Part | What it shows |
|---|---|
| The status line | "Starting Import..." at the press, then each step the import reports: "Importing your scores…", "Logging In", the page it is reading (such as "Reading page {n} (Best Scores)"), "Saving chart result {n} of {total}", and "Charts finished saving"; shown alone while the import runs with no score arrived yet, then above the results table |
| The results table | Song, Difficulty and Score for every score the import saves, in tens as they are saved, paged, each score painted the way the player's own scores are painted against their peers (see PEERS-021) |
| An error line, in red | each error the import reports; the page is usable again |
| View your session | once the import reports "Charts finished saving", for a public player, linking `/Player/{player}/Sessions` |

#### Scenario: an import finishes
- **GIVEN** PlayerTen's Phoenix 2 import is saving their scores
- **WHEN** it reports "Charts finished saving"
- **THEN** the status line reads "[Phoenix 2] Charts finished saving"
- **AND** View your session is shown, PlayerTen's profile being public

### Requirement: IMPORT-012 The avatar pulses while an import runs
On every page whose live connection is up, a signed-in player's avatar in the app bar MUST show a pulsing dot titled
"Importing scores…" from the first progress their official import reports after the page connects, on any mix and
however it was started, until the import reports "Charts finished saving" or an error, and the menu's import MUST show
it running for as long (see MENUIMP-011); a page whose live connection is not up MUST show no dot (see PAGE-002).

#### Scenario: an import from the widget
- **GIVEN** PlayerEleven started an import from the home page and opened `/Charts`
- **WHEN** the import reports it is saving chart results
- **THEN** their avatar on `/Charts` shows the pulsing dot

#### Scenario: the import ends
- **GIVEN** PlayerEleven's avatar shows the pulsing dot
- **WHEN** the import reports "Charts finished saving"
- **THEN** the dot is gone

### Requirement: IMPORT-013 Nothing else saves on a mix while it imports
An official import MUST count as running on its mix from the moment a start is allowed (see IMPORT-010) until the
import ends, and while it runs every other way of saving a score on that mix MUST save nothing and answer as the table
says; the import's own saves, and saves on any other mix, MUST NOT be stopped.

| Way in | While the player's import runs on the mix |
|---|---|
| The Record Score form | "An import is running on this mix. Save again once it finishes." (see RECORD-006) |
| Save Scores of the spreadsheet upload, asked once when pressed | "An import is running on this mix. Save again once it finishes." (see SHEET-009) |
| `POST api/phoenixScores` | `409` "An import is running for this mix. Try again when it finishes." (see RECORD-011) |
| `POST api/v2/players/me/plays` | `409` `import-running` (see PLAYAPI-012) |

#### Scenario: a typed score during an import
- **GIVEN** PlayerTwelve's Phoenix 2 import is running
- **WHEN** they save a Phoenix 2 score in the Record Score form
- **THEN** the form says "An import is running on this mix. Save again once it finishes."
- **AND** the score is not saved

### Requirement: IMPORT-014 What PIU Scores does with a PIUGAME password
A PIUGAME password MUST pass through PIU Scores' server only to sign in to the official site, and MUST NOT be kept
by PIU Scores - not in its database, its logs or the import running in the background - except as the copy a device
remembers while the player has asked it to (see IMPORT-015).

#### Scenario: an import with a typed password
- **GIVEN** PlayerThirteen typed their PIUGAME login and did not choose Remember my password on this device
- **WHEN** their import finishes
- **THEN** PIU Scores holds no copy of the password

### Requirement: IMPORT-015 Remember my password on this device
Remember my password on this device MUST, the first time an account uses it, show "Before we remember your password"
with its explanation and "I understand — remember it" and Cancel; Cancel MUST remember nothing, and once accepted,
here, in the Import Scores widget's settings (see QUICKREC-014) or in the menu's import (see MENUIMP-008), the
explanation MUST NOT be shown to that account again. It MUST then sign in to the official site with the login typed
(see IMPORT-009), list the account's cards and, when no card is chosen, choose and keep the active card (see
IMPORT-006) - the active card, else the first - and only then keep the login on that device in a form only PIU Scores
can unlock, for that account alone, and say "Saved on this device". From then on that device's page MUST show "Saved on
this device" in place of the username and password fields. When it cannot be remembered for any other reason the page
MUST say "Could not save your password". Among the explanation's own sentences: "All three come together only for the
split second you press Import — we decode it, log in for you, and immediately forget it. Your real password is never
written down anywhere." and "Because a coded copy of your password lives on this device, please make sure your Pump It
Up password is one you use only here — not the one that also opens your email or your bank."

#### Scenario: remembering on a first visit
- **GIVEN** PlayerFourteen has never remembered a password, and has typed their PIUGAME login
- **WHEN** they choose Remember my password on this device and accept the explanation
- **THEN** the page says "Saved on this device"
- **AND** the username and password fields are gone

### Requirement: IMPORT-016 Importing with a remembered password
While a device holds a remembered password, Import MUST import with it and with the card kept on the account, or the
card chosen in the Game Card list, without asking for the password. When the remembered password cannot be
unlocked, Import MUST say "Couldn't unlock your saved password. Enter it to import." and bring back the username and
password fields; when the official site does not take it, Import MUST show a message and import nothing (see
IMPORT-009).

#### Scenario: after the keys are cycled
- **GIVEN** PlayerFifteen's device remembers their password, and the maintainer has since chosen Cycle all credential keys
- **WHEN** they press Import
- **THEN** the page says "Couldn't unlock your saved password. Enter it to import."
- **AND** the username and password fields are back

### Requirement: IMPORT-017 Forgetting a remembered password
A remembered password MUST be forgotten as the table says; a device copy forgotten everywhere stays on its device
but cannot be unlocked (see IMPORT-016).

| Control | Forgets |
|---|---|
| Forget here, beside "Saved on this device" on the page and in the Import Scores widget's settings (see QUICKREC-014), or under the game tag in the menu's import (see MENUIMP-005) | the copy on this device |
| Forget everywhere, in the Import Scores widget's settings and in the menu's import | every copy the player's devices hold |
| "Also forget my saved PIUGAME password", when an official import is undone (see UNDO-009) | every copy the player's devices hold |
| Cycle all credential keys, on the admin home (see NAV-020) | every copy every player's devices hold |

#### Scenario: forgetting on this device
- **GIVEN** PlayerSixteen's device shows "Saved on this device"
- **WHEN** they choose Forget here
- **THEN** the username and password fields are shown again

### Requirement: IMPORT-018 A game tag another account carries invites a merge
When the card chosen on the page carries a game tag that another PIU Scores account also carries, the page MUST say
"An account with game tag {0} already exists, is that you?" with Review and merge, which opens the merge on that
account and comes back to Import Scores (see MERGE-002).

#### Scenario: a second account
- **GIVEN** PlayerSeventeen has a second PIU Scores account that carries the game tag SEVENTEEN
- **WHEN** they choose their SEVENTEEN card on Import Scores
- **THEN** the page says "An account with game tag SEVENTEEN already exists, is that you?"

### Requirement: IMPORT-019 `POST api/phoenixScores/import` imports Phoenix for the token's player
`POST api/phoenixScores/import` MUST take a personal token (see APIAUTH-001) and import Phoenix scores for that
token's player from the PIUGAME login in its JSON body, read as the table says, running the whole import inside the
request; it imports Phoenix and no other mix. It MUST answer as IMPORT-020 says.

| Body field | Read as |
|---|---|
| `Username` | the PIUGAME username; required |
| `Password` | the PIUGAME password; required |
| `GameTag` | the card to import, matched to a card's game tag ignoring letter case and the spaces around it; empty, blank or left out, the account's first card on the official site |
| `IncludeBroken` | whether "Record broken scores as your best" applies (see BEST-008); left out, off |
| `SyncScoreTracker` | accepted and ignored |
| any other field | ignored |

#### Scenario: naming the card
- **GIVEN** PlayerEighteen's PIUGAME account holds the cards EIGHTMAIN and EIGHTALT
- **WHEN** a script posts their login with `GameTag` EIGHTALT and their personal token
- **THEN** PIU Scores imports EIGHTALT's Phoenix scores

### Requirement: IMPORT-020 What the import call answers
`POST api/phoenixScores/import` MUST check and answer in the order of the table, each answer a plain sentence where
the table gives one (see APICONV-002); a body that is missing or is not JSON it can read fails (see APICONV-005).

| Order | When | Answer |
|---|---|---|
| 1 | `Username` is empty or blank | `400` "Missing Username." |
| 2 | `Password` is empty or blank | `400` "Missing Password." |
| 3 | an official import of the player's is running, on any mix (see IMPORT-010) | `409` "An import is already running for this account. Try again when it finishes." |
| 4 | the last Phoenix import began a short while ago (see IMPORT-010) | `429`, with a `Retry-After` header giving the seconds left, rounded up and never less than 1, and a sentence saying how long to wait |
| 5 | the PIUGAME sign-in fails, or no card carries `GameTag` | refused with an error answer; nothing is imported (see IMPORT-009) |
| 6 | the import fails once it has begun reading | the error page (see APICONV-005) |
| 7 | the import has finished | `200`, no body |

#### Scenario: a second call while one runs
- **GIVEN** PlayerNineteen's Phoenix import is running
- **WHEN** a script posts their login to `POST api/phoenixScores/import`
- **THEN** the answer is `409` "An import is already running for this account. Try again when it finishes."
