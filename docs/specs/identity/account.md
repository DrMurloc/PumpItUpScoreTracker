---
prefix: ACCOUNT
claims:
  routes: [/Account]
  api: [POST Preferences/Set]
  events: [UserUpdatedEvent]
---
# Account - your profile, preferences, Your Data downloads and personal API token

## Purpose

`/Account` is a signed-in player's own page. Its Profile tab holds their username, country, Language, Site Theme,
the Hardmode, "RISE linked" and Public switches, the Your Data downloads, the deletion notice and the link to delete their
data; its API tab holds their personal API token. The Language field is stated by the languages spec (see LANG-007),
Site Theme by the themes spec (see THEME-003), the Hardmode switch by the Hardmode spec (see HARDMODE-014), the avatar
at the top of the Profile tab by the avatar spec (see AVATAR-004), the Sign-In Methods tab by the sign-in methods spec
(see SIGNMETH-001), the merge notices above the tabs by the merge spec (see MERGE-003, MERGE-014), and the Peers &
score colors tab by the peers spec (see PEERS-001). This spec also owns where every remembered choice on the site is
kept, the background endpoint the Weekly Charts page saves its choices through, and the content lock the maintainer
sets on `/Admin`.

## Requirements

### Requirement: ACCOUNT-001 `/Account` is for signed-in players
`/Account` MUST be open to every signed-in player and show their own account, under the heading "Account" with a
Logout button beside it that signs them out (see SIGNIN-011), and a visitor who is not signed in MUST be sent to
`/Login`.

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor is not signed in
- **WHEN** they open `/Account`
- **THEN** they are sent to `/Login`

### Requirement: ACCOUNT-002 Four tabs, and the address that opens each
`/Account` MUST show the four tabs below and open on the one its address names, the `tab` value read in any letter
case, and on Profile when the address names none or a value the table does not list. An address carrying a
`linkResult` of `Linked`, `AlreadyLinked` or `Conflict` (see SIGNMETH-006) MUST open on Sign-In Methods whatever
`tab` says.

| Tab | Opened by | Stated by |
|---|---|---|
| Profile | no `tab`, or any value not below | this spec |
| Sign-In Methods | `tab=signin` | the sign-in methods spec (see SIGNMETH-001) |
| API | `tab=api` | this spec (see ACCOUNT-013) |
| Peers & score colors | `tab=peers` | the peers spec (see PEERS-001) |

#### Scenario: a link to the API tab
- **GIVEN** PlayerOne is signed in
- **WHEN** they open `/Account?tab=API`
- **THEN** the API tab is the one open

#### Scenario: a value no tab answers
- **GIVEN** PlayerOne is signed in
- **WHEN** they open `/Account?tab=settings`
- **THEN** the Profile tab is the one open

### Requirement: ACCOUNT-003 The username is saved when it is changed
The Username field MUST show the player's username and take up to 100 characters, and a change MUST be saved when the
field is left, with the spaces at either end removed, saying "User Profile Up set to {name}". A username left blank or
made only of spaces MUST NOT be saved, the page saying "Invalid Name". The field MUST be unavailable while an earlier
save of the profile is still under way.

#### Scenario: a new username
- **GIVEN** PlayerOne's username is "PlayerOne"
- **WHEN** they change it to "  StepQueen " and leave the field
- **THEN** their username is "StepQueen"
- **AND** the page says "User Profile Up set to StepQueen"

#### Scenario: a blank username
- **GIVEN** PlayerOne's username is "PlayerOne"
- **WHEN** they clear the field and leave it
- **THEN** the page says "Invalid Name"
- **AND** their username is still "PlayerOne"

### Requirement: ACCOUNT-004 A content-locked player cannot change their username
For a content-locked account (see ACCOUNT-016) the Username field MUST be unavailable, captioned "Your account is
content-locked. Message an admin if you have questions.", and a save that changes the username other than in its
letter case MUST be refused; a save that changes only the country or Public MUST still be made.

#### Scenario: a locked player changes their country
- **GIVEN** PlayerTwo's account is content-locked, with no country
- **WHEN** they pick a country in the Country field
- **THEN** their country is saved
- **AND** their username is unchanged

### Requirement: ACCOUNT-005 The country is picked from the site's list
The Country field MUST list the site's countries in name order, each with its flag, show the player's country or
nothing, and save a pick, or a cleared field as no country, as soon as it is made.

#### Scenario: clearing the country
- **GIVEN** PlayerThree's country is set
- **WHEN** they clear the Country field
- **THEN** their account has no country

### Requirement: ACCOUNT-006 Each profile save announces the saved account
Every save of the username, the country or Public - on the Profile tab or on `/Setup` - and every lock and unlock
(see ACCOUNT-016) MUST publish `UserUpdatedEvent` carrying the account as it was just saved, as the table says; a
merge and its undo publish it too (see MERGE-011, MERGE-015). World and the country communities answer it (see
CMTY-012, CMTY-013).

| `UserUpdatedEvent` field | Carries |
|---|---|
| `UserId` | the account |
| `Country` | the saved country, or none when the account has none |
| `IsPublic` | whether the saved account is public |

#### Scenario: going public is announced
- **GIVEN** PlayerFour's account is private
- **WHEN** they make it public on the Profile tab
- **THEN** `UserUpdatedEvent` is published for PlayerFour with `IsPublic` true

### Requirement: ACCOUNT-007 The Profile tab carries the Hardmode switch
The Profile tab MUST carry the "Hardmode" switch with its caption, the same switch as the one under the Hardmode
tab's number; how it saves is HARDMODE-014's, and what it shows and hides HARDMODE-015's.

#### Scenario: turning Hardmode on from the Profile tab
- **GIVEN** PlayerFive is on the Profile tab with the Hardmode switch off
- **WHEN** they turn the switch on
- **THEN** it reads on and their Hardmode switch is saved on
- **AND** the page does not reload

### Requirement: ACCOUNT-008 The Public switch asks first
The Public switch MUST show whether the account is public, and pressing it MUST open a dialog that changes nothing
until confirmed, its text and button as the table says; Cancel MUST close it with the account as it was, and
confirming MUST save the change and say "Account made Public" or "Account made Private". The switch decides who may
see the player (see VISIBLE-002).

| The account is | The dialog says | Its button |
|---|---|---|
| private | "Making your account public will make your scores and progress externally visible. You will be added to the World community as well.", then "If your account was previously public and you made it private, making it public again will make anyone following you able to see your progress again.", then "This also turns on sharing with community tools." | Make Public |
| public | "Making your account private will make your scores and progress no longer be externally visible, even for anyone already following you. You will be removed from the World community." | Make Private |
| public, sharing with all tools, with tools reading now | the line above, then "This also disconnects {n} community tools." with "Sharing with community tools needs a public profile, so it will be turned off. Tools you connected individually stay connected." | Make Private |

#### Scenario: changing your mind
- **GIVEN** PlayerSix's account is private
- **WHEN** they press the Public switch and then Cancel
- **THEN** their account is still private

### Requirement: ACCOUNT-009 Sharing with all tools follows the Public switch
Making the profile public on `/Account` MUST turn sharing with all tools on, and making it private there MUST turn it
off, which decides which tools may read the player (see SHARE-001). A public account's Profile tab MUST show the
"Share my scores with community tools" switch, which saves at once and says "Community tools can read your scores" or
"Community tools can no longer read your scores", with a chip "{n} tools reading now", n counting every tool that reads the player's scores, their own tools included
(see SHARE-007), though the directory's strip leaves those out (see TOOLDIR-003), and a "See which" link to
`/CommunityTools`; a private account's MUST show "Nothing is shared with tools" in its place, with a "Go public" button
that opens the dialog of ACCOUNT-008 and a "Browse tools" link to `/CommunityTools`.

#### Scenario: going public turns sharing on
- **GIVEN** PlayerSeven's account is private and not shared with all tools
- **WHEN** they confirm Make Public
- **THEN** their account is public and shared with all tools
- **AND** the "Share my scores with community tools" switch shows on

### Requirement: ACCOUNT-010 Download Scores writes the mix in view's records
Under Your Data, Download Scores MUST download `scores.csv` for the mix in view, written as every CSV download is (see
SHEET-016), with the rows and columns its scoring model gives, and an Upload XX Scores button MUST link to
`/UploadXXScores` on every mix (see XXUP-001). The file holds the player's best scores on the mix in view only, never
their play history and never another mix's: a player downloads each mix's records with that mix in view.

| The mix in view scores | Rows | Columns |
|---|---|---|
| Phoenix scores | as SHEET-012 says | as SHEET-012 says |
| letter grades (see CATALOG-002) | one row for every chart in the catalog, whether or not the mix has it, ordered by level and then chart type, with the player's record on the mix in view and blank cells where they have none | `Difficulty`, `Song`, `LetterGrade` (`F` to `SSS`), `IsBroken` (`True` or `False`), `Score` (digits) |

#### Scenario: a Prime 2 download
- **GIVEN** PlayerEight's mix in view is Prime 2 and their only Prime 2 record is an S on Gargoyle S17
- **WHEN** they press Download Scores
- **THEN** `scores.csv` downloads with the columns `Difficulty`, `Song`, `LetterGrade`, `IsBroken` and `Score`
- **AND** the Gargoyle S17 row reads `S` and `False`, and the rows of charts they have no record on are blank

### Requirement: ACCOUNT-011 The Danger Zone leads to Your Data: Delete
The Profile tab MUST end in a "Danger Zone" card reading "Undo an import, delete scores for one mix or all of them, or
delete your account." with a "Manage or delete my data" button to `/Account/Data/Delete`, and below it the account's
id, shown as "Id: {id}" with the tooltip "Used primarily for debugging", and a button that copies the id and says
"Copied to Clipboard!".

#### Scenario: opening the delete page
- **GIVEN** PlayerNine is on the Profile tab
- **WHEN** they press "Manage or delete my data"
- **THEN** `/Account/Data/Delete` opens

### Requirement: ACCOUNT-012 A scheduled deletion shows on the Profile tab with its Cancel
While the player's account is scheduled for deletion (see DELDATA-013) the Profile tab MUST show "Your account is
scheduled for deletion on {date}." and "Until then your profile is hidden and your game tag is cleared.", the date
written long in the page's language, beside a "Cancel deletion" button; pressing it MUST cancel the deletion (see
DELDATA-016), say "Your account will not be deleted" and remove the notice. An account not scheduled for deletion
MUST show no notice.

#### Scenario: cancelling a deletion
- **GIVEN** PlayerTen's account is scheduled for deletion
- **WHEN** they press "Cancel deletion"
- **THEN** the page says "Your account will not be deleted"
- **AND** their account is no longer scheduled for deletion

### Requirement: ACCOUNT-013 The API tab shows the personal token
A player's personal token MUST be shown on their Account page's API tab, in a field labelled "API Token" captioned
with the `Authorization` header it makes (see APIAUTH-002), and New Token MUST issue a fresh one, saying "New API
Token Generated!". A player MUST have one token at most: a fresh one replaces the one they had, which is refused from
then on (see APIAUTH-003). While a token is shown, Copy Token MUST put it on the clipboard, saying "Copied to
Clipboard!", and API Documentation MUST open `/swagger` in a new tab; a player who has no token MUST see an empty field
and New Token alone. What a token reaches is stated by APIAUTH-001.

#### Scenario: a first token
- **GIVEN** PlayerTwelve has never had a personal token
- **WHEN** they press New Token
- **THEN** a token is shown with the page saying "New API Token Generated!"
- **AND** Copy Token and API Documentation are offered

#### Scenario: a fresh token replaces the old one
- **GIVEN** PlayerTwelve has a personal token that a script of theirs uses
- **WHEN** they press New Token
- **THEN** the page shows the fresh token, and still does after a reload
- **AND** the script's next call is answered `401` until it is given the fresh token

### Requirement: ACCOUNT-014 Where a remembered choice is kept
A choice the site remembers for a viewer - a density, a tab, a filter, the mix, a language, a Site Theme, the Hardmode
switch - MUST be kept as the table says, and a choice made in a browser while signed out MUST NOT be carried onto
the account on sign-in. A saved choice MUST answer from the next page load, on any device the player is signed in on,
and choices saved at the same moment MUST all be kept, on an account that had none saved included.
Four are kept differently as well, as their own specs say: the mix, which the browser also remembers (see
CURMIX-003), the language, which the browser remembers for a visitor who is not signed in (see LANG-005), the
step chart's choices, which only the browser keeps (see STEPS-010), and the Chart Randomizer's density and remembered
settings, which it keeps only for a signed-in player (see RAND-005, RAND-007).

| The viewer | Where the choice is kept |
|---|---|
| signed in | on their account, for every device they sign in on, its name read in any letter case |
| not signed in | in this browser only |

#### Scenario: two choices at once on a new account
- **GIVEN** a new account with no choice saved yet
- **WHEN** its player presses Phoenix on `/Setup` while the page is still saving a choice of its own
- **THEN** both choices are saved on the account
- **AND** the page goes on working

#### Scenario: a choice made before signing in
- **GIVEN** a visitor who is not signed in picks the Compact density on `/Charts`, and their account has no density saved
- **WHEN** they sign in and open `/Charts`
- **THEN** the page shows the default density

### Requirement: ACCOUNT-015 `POST Preferences/Set` saves a page's presentation choice
`POST Preferences/Set` MUST take a form `key` and `value` from a signed-in player and save it on their account (see
ACCOUNT-014), answering `204` with no body, when `value` is not blank and `key` begins with `Density__` or
`WeeklyCharts__` in exactly that letter case; any other request from a signed-in player MUST be answered `400` and
save nothing. A request from a visitor who is not signed in MUST save nothing. The Weekly Charts page sends its
density (see WEEKLY-010) and its Relevant players switch (see WEEKLY-011) this way.

| Request from a signed-in player | Answer |
|---|---|
| `key=Density__WeeklyCharts`, `value=Compact` | `204`, saved |
| `key=WeeklyCharts__RelevantPlayers`, `value=true` | `204`, saved |
| `key=density__WeeklyCharts`, `value=Compact` | `400` |
| `key=Universal__CurrentMix`, `value=XX` | `400` |
| `key=Density__WeeklyCharts`, `value` blank or missing | `400` |

#### Scenario: a key outside the two prefixes
- **GIVEN** PlayerThirteen is signed in
- **WHEN** they send `POST Preferences/Set` with `key=Universal__ThemeOverride` and `value=XX`
- **THEN** the answer is `400`
- **AND** their Site Theme is unchanged

### Requirement: ACCOUNT-016 The maintainer locks and unlocks accounts on `/Admin`
The admin home's Content Lock card MUST let the maintainer find an account by its id or by any part of its username in
any letter case, the matches listed in username order, at most 25 shown, and MUST show the account's id, current
username, game tag and lock status with a Lock User or an Unlock User button; only the maintainer MUST be able to
search, lock or unlock, and anyone else's request MUST be refused. Lock User MUST ask first, as the table says, and
lock and unlock MUST confirm with "User locked" or "User unlocked".

| The account | The lock dialog |
|---|---|
| has a game tag | "Locking will set this user's username to their GameTag." and the change, current username to game tag |
| has no game tag | "This user has no GameTag. Choose a username to assign before locking." and a New Username field; a blank one is refused with "Invalid Name" |

#### Scenario: locking an account with a game tag
- **GIVEN** the maintainer has found PlayerFourteen, whose game tag is STEPKID
- **WHEN** they confirm Lock User
- **THEN** the page says "User locked"
- **AND** PlayerFourteen's lock status reads Locked

### Requirement: ACCOUNT-017 What a content lock does
Locking an account MUST rename it to its game tag, or to the name the maintainer chose when it has none, stop the
player changing their username (see ACCOUNT-004), and refuse its public and community comments, replies and edits
with "Your account can't post comments right now."; its personal notes and deletions MUST keep working. Unlocking
MUST leave the name as it is.

#### Scenario: unlocking keeps the name
- **GIVEN** PlayerFifteen was renamed STEPKID by a lock
- **WHEN** the maintainer unlocks the account
- **THEN** the account is still named STEPKID

### Requirement: ACCOUNT-018 The Profile tab carries the RISE linked switch
Under the Hardmode switch the Profile tab MUST carry a "RISE linked" switch that shows whether the player counts as linked
(see CHANNEL-015), with the caption "Some Phoenix 2 songs open only with a linked RISE account. While this is off, tier
lists and suggestions leave them out.", followed, while it is on because of their scores alone, by "It's on because you
have a score on one of their doubles." Pressing it MUST save the choice on the account (`Universal__RiseLinked`, see
ACCOUNT-014) without reloading the page, and a saved choice, on or off, MUST win over their scores from then on.

#### Scenario: on by itself
- **GIVEN** PlayerSix has never touched the switch and has a score on Skybound D20 on Phoenix 2
- **WHEN** they open the Profile tab
- **THEN** the switch reads on, and its caption ends "It's on because you have a score on one of their doubles."

#### Scenario: turned off by hand
- **GIVEN** PlayerSix's switch is on because of that score
- **WHEN** they turn it off and open the Profile tab again
- **THEN** it reads off
