---
prefix: SESSIMP
---
# Importing on the Sessions page - the last night steps back, and the new scores switch on

## Purpose

A signed-in player imports their official scores where they look at them: on their own Sessions page (see
SESSION-024). One press, and the session shown steps back; each score that is saved switches on in the towers, and
when the import is done its session stands there. This spec says where the import stands on the page, what it says
before, during and after a run, how a new player begins, and what stands behind Import options: the Score check, the
game card, the remembered password, the script and the spreadsheet. What an official import does and when one may
start (see IMPORT-008, IMPORT-010), what becomes of a PIUGAME password (see IMPORT-014, IMPORT-015), what the Score
check does (see CHECK-003), how a spreadsheet is read (see SHEET-002), the same import from the menu (see MENUIMP-003)
and from the home page (see QUICKREC-006), and what the page shows of a session (see SESSION-025, BUILTON-001) have
their own specs. The official PIU site and the PIU Scores Watcher are outside PIU Scores; their behavior is not
described here.

## Requirements

### Requirement: SESSIMP-001 Where the import stands, and for whom
A player's own Sessions page MUST hold, under the towers, what the table gives for the mix in view, and MUST name that
mix where the page shows the sessions of another (see SESSION-024). To anybody else looking at the page none of it
MUST be shown.

| Mix in view | It shows |
|---|---|
| Phoenix, Phoenix 2 | the bar of the import: words, one button "Import" and "Import options" |
| Rise, Rise Arcade | "{0} records your RISE plays as you play.", naming the PIU Scores Watcher, and "How it works", which opens `/UploadPhoenixScores` |
| XX and the older mixes | "{0} scores import from a spreadsheet.", naming the mix, and "Upload file", which opens `/UploadXXScores` |

#### Scenario: somebody else's page
- **GIVEN** PlayerOne is signed in and opens PlayerTwo's public Sessions page
- **WHEN** it is shown
- **THEN** there is no Import on it

#### Scenario: an old link
- **GIVEN** PlayerTwo's mix in view is Phoenix 2, and they open the link of one of their Phoenix sessions
- **WHEN** they look at the bar
- **THEN** it says Phoenix 2, and Import reads their Phoenix 2 scores

### Requirement: SESSIMP-002 The bar says how the last import went
With no import running the bar MUST say what the table gives for the player's last import run on the mix in view (see
IMPHIST-002), and with none "Import your scores". Its button MUST read "Import again" after a run that did not finish,
and "Import" otherwise.

| The last run | The bar |
|---|---|
| finished | "Last import {date}", "Last import just now" while the page that ran it is open, and "{n} scores from the card {game tag}." |
| finished, on this page, having brought no play | "Nothing new" and "No new scores on {the official site}." |
| a deep scan the site had no room for, on this page | what CHECK-007 says |
| the official site turned the sign-in away | "Invalid username or password." and that the site did not take the saved password |
| the account has no game profile, on this page | "Your account is not associated with a game profile yet. Play a game on your account first, then try again."; once the page is loaded again, the row above |
| the official site failed | that the site stopped answering, and "Nothing was lost. Try again in a few minutes." |
| PIU Scores failed | "PIU Scores hit an error finishing your last import." and "The error is logged and your existing scores are untouched. Try again shortly." |
| a restart closed it, or it has no ending and isn't running | "The last import was cut short" and "Everything it saved is already in. Importing again picks up the rest." |

#### Scenario: the day after
- **GIVEN** PlayerThree's last Phoenix 2 import ended on 25 November with 41 scores from the card THREEMAIN
- **WHEN** they open their Sessions page the day after
- **THEN** the bar says "Last import" with that day and time, and "41 scores from the card THREEMAIN."

#### Scenario: a restart in the middle
- **GIVEN** a restart of the site ended PlayerThree's last import after 20 of its 41 scores
- **WHEN** they open their Sessions page
- **THEN** the bar says "The last import was cut short", and its button "Import again"

### Requirement: SESSIMP-003 One press, or the login first
With a password this device remembers, Import MUST start the import at the press (see IMPORT-008, IMPORT-016). Without
one it MUST open the login over the page: username, password, "Remember my password on this device" (see IMPORT-015)
and an Import that MUST stay off until both are typed. A login the official site does not take MUST say "Invalid
username or password." in the form and keep what was typed; once it is taken, the form MUST close, and the password
MUST be remembered only when the box is ticked. An import that may not start (see IMPORT-010) MUST say why in the bar,
"You can import again in {0} min." or, for as long as it runs, "An import is already running.", before any login is
asked for.

#### Scenario: a remembered password
- **GIVEN** PlayerFour's device remembers their PIUGAME password
- **WHEN** they press Import
- **THEN** the import runs, and nothing was asked

#### Scenario: a mistyped one
- **GIVEN** PlayerFour's device remembers none, and they typed a wrong password into the login
- **WHEN** they press Import there
- **THEN** the login says "Invalid username or password." and still holds the username and the password

### Requirement: SESSIMP-004 What the page says while an import runs
From the press until the import ends the page MUST say where it is, in the page's language, as the table says, with
"You can leave this page, it runs on by itself." and a bar as long as the part that is saved. The session shown before
MUST step back: its towers dark but for what was passed by then, its numbers marked "Before this import", and nothing
of it to be pressed. A Score check's later steps are CHECK-014's; while it counts and no score is in, the headline
MUST say "Importing".

| The import | The bar | In the place of the headline |
|---|---|---|
| signs in | that it signs in to the official site, named | "Signing in" |
| reads | "Reading page {n}" | "Reading page {n}", and "Nothing is saved before all of it is read. Then each new score switches on here." |
| saves | "{n} of {total} saved" | how many new passes are in, as SESSION-026 writes them, and the hardest so far with its score |

#### Scenario: reading
- **GIVEN** PlayerFive's import from the card FIVEMAIN is on the third page of their best scores
- **WHEN** they look at the page in Japanese
- **THEN** the title, the page number and what comes next are in Japanese
- **AND** every tower stands dark, with the charts passed before

### Requirement: SESSIMP-005 A score that is saved switches on its light
As scores are saved the page MUST show them in the towers without being pressed or loaded again: a chart never passed
before on the mix as a large light on its folder's tower, which stands up if there was none; a better score as its
small light shining; a broken score as neither. The headline, the count of charts passed and the last place among the
bars MUST count along, and under them "Just in" MUST show the last thirty saved, newest first, each with its jacket,
folder and score, a better one with what it gained. Nothing MUST wait for a light: a hundred scores saved at once are
all on within two seconds.

#### Scenario: ten more
- **GIVEN** PlayerSix's import has saved 20 of 41 scores, 14 of them new passes
- **WHEN** the next ten are saved, nine of them new passes
- **THEN** nine more large lights are on and one small one shines
- **AND** the headline says "23 new passes"

### Requirement: SESSIMP-006 When it's done its session stands there
When the import has saved its last score the page MUST show the session that holds them, as SESSION-008 has it while
what they moved is being worked out, and MUST show that as soon as it is known (see SESSION-009): the numbers count up
from what they were, and the cards come in. An import that began within eight hours of the session before is part of
it (see UNDO-004), so the session shown MUST then hold both. An import that saved no better score MUST show the
session of its plays all the same, and one that brought no play MUST leave the page as it was before the press.

#### Scenario: an evening of breaks
- **GIVEN** PlayerSeven's import brings eleven plays of tonight, all of them breaks or lower passes
- **WHEN** it's done
- **THEN** the page shows tonight's session with its 11 plays
- **AND** the bar says "Last import just now"

#### Scenario: the second import of an evening
- **GIVEN** PlayerSeven imported 30 scores at 21:00, and their import at 23:00 saves 12 more
- **WHEN** it's done
- **THEN** the page shows one session with 42 plays, and all its new passes as large lights

### Requirement: SESSIMP-007 When it ends without its scores
An import that ends in a failure MUST put back the session that stood there before the press, with what was saved
until then in it, and the bar MUST say what happened as SESSIMP-002 words it. The bar's words MUST be announced to a
screen reader when a run starts, when it has saved everything, and when it ends.

#### Scenario: the official site stops answering
- **GIVEN** PlayerEight's import has saved nothing yet
- **WHEN** the official site stops answering
- **THEN** their last session stands there again, and can be pressed
- **AND** the bar offers "Import again"

### Requirement: SESSIMP-008 Leaving stops nothing, and coming back finds it
An import MUST go on when its page is closed or left (see IMPORT-008). A Sessions page the player opens while an
import of theirs runs on the mix in view, from wherever it was started, MUST show it running at once, with the scores
saved so far as its lights. One that ends without the page being told MUST be let go within seconds: the page then
shows what it saved, and the bar what SESSIMP-002 says. An import started on the page MUST show in the menu's import
and an Import Scores widget as one started there does (see MENUIMP-011, QUICKREC-012).

#### Scenario: started in the menu
- **GIVEN** PlayerNine started an import from the menu on `/Charts`, and it has saved 20 of 41
- **WHEN** they open their Sessions page
- **THEN** the 20 are on in the towers, and the bar goes on counting to 41

#### Scenario: a login refused somewhere else
- **GIVEN** PlayerNine pressed Import in the menu with a password the official site doesn't take
- **WHEN** they open their Sessions page in another tab before the site has answered
- **THEN** the page shows an import running
- **AND** within seconds of the answer their last session stands there again, and Import can be pressed

### Requirement: SESSIMP-009 A page without a first session
On Phoenix and Phoenix 2 the own page of a player with no session on any mix MUST say "Import your scores" and "Every
chart you have passed becomes a light here, and each session after this one adds its own.", with the login of
SESSIMP-003 open on the page and the towers dark behind it. A login with several game cards and none kept (see
IMPORT-006) MUST then ask "Choose a game card, then press Import again.", with the card active on the official site
chosen.

#### Scenario: the first import
- **GIVEN** PlayerTen has never imported, and their PIUGAME account has one card
- **WHEN** they type their login on their Sessions page and press Import
- **THEN** the towers grow from nothing, and the page ends on "The first 768 passes"

### Requirement: SESSIMP-010 It waits for the connection
Importing needs the page's live connection. While that is not up, the bar's button MUST be off, with "Importing needs
a connection." once it takes longer than a moment.

#### Scenario: a page that has just loaded
- **GIVEN** PlayerEleven's Sessions page has arrived, and its live connection is not up
- **WHEN** they look at the bar
- **THEN** it says how the last import went, and Import can't be pressed yet

### Requirement: SESSIMP-011 Import options holds what few need
"Import options" MUST open, over the page, the table's parts in its order, those marked as folded closed until
pressed. It MUST open from the bar, from the login and from the old address (see IMPORT-003).

| Part | What it holds | Folded |
|---|---|---|
| "Score check" | Import and check, and the deep scan with what is left of it this month (see CHECK-001) | no |
| "Game card" | the card the next import reads (see IMPORT-006), for a player with more than one | no |
| "Record broken scores as your best" | the player's choice (see BEST-009) | no |
| "Password" | whether this device holds one, with "Forget here" and "Forget everywhere" (see IMPORT-017) | no |
| "Recent imports" | the last ten (see IMPHIST-003) | yes |
| "Import without your password" | the console script (see SHEET-013) | yes |
| "A spreadsheet of scores" | the upload (see SHEET-001) | yes |
| "What happens to your password" | that it signs in and nothing else, what a remembered one is kept as, and to use one kept for nothing else (see IMPORT-014, IMPORT-015) | yes |
| a line on other tools | that sending scores to one is managed from `/CommunityTools` (see PGSESS-001) | no |

#### Scenario: a player with one card
- **GIVEN** PlayerTwelve's PIUGAME account has one game card
- **WHEN** they open Import options
- **THEN** there is no "Game card", and the Score check stands first

### Requirement: SESSIMP-012 While an import runs the options wait
While an official import of the player's runs, on any mix, the Score check's buttons, the game card, the choice about
broken scores and both ways to forget the password MUST be off, with "An import is already running." under the Score
check. Recent imports, the script, the file and the texts MUST stay usable; saving a file then follows SHEET-009.

#### Scenario: opened in the middle
- **GIVEN** PlayerThirteen's import is saving its scores
- **WHEN** they open Import options
- **THEN** Import and check is off, and it says that an import is already running
- **AND** Recent imports opens
