---
prefix: ACCOUNT
claims:
  routes: [/Account]
  api: [POST Preferences/Set]
  events: [UserUpdatedEvent]
---
# Account - your profile, preferences, Your Data downloads and personal API token

## Purpose

`/Account` is a signed-in player's own page. It lists their settings in three groups, each with its answer beside it.
A row opens its setting, which starts with a window: a working piece of the site that the setting changes, so that a
new player sees what it does. This spec owns the page, the list, the window, how a change is saved and taken back, and
the settings without a spec of their own: the username, the country, who can see the player, sharing with community
tools, the "RISE linked" switch, the download of their scores and their personal API token. The specs ACCOUNT-020
names state the others. This spec also owns where every remembered choice on the site is kept, the background endpoint
the Weekly Charts page saves its choices through, and the content lock the maintainer sets on `/Admin`.

## Requirements

### Requirement: ACCOUNT-001 `/Account` is for signed-in players
`/Account` MUST be open to every signed-in player and show their own account, under the heading "Account" with a
Logout button beside it that signs them out (see SIGNIN-011), and a visitor who is not signed in MUST be sent to
`/Login`.

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor is not signed in
- **WHEN** they open `/Account`
- **THEN** they are sent to `/Login`

### Requirement: ACCOUNT-003 The username is saved when it is changed
The Username field MUST show the player's username, take up to 100 characters and carry the note "Most people use their
game tag.". What is typed MUST show on the leaderboard in the window as it is typed (see ACCOUNT-024), and MUST be saved
when the field is left or Enter is pressed, with the spaces at either end removed (see ACCOUNT-023). A username left
blank or made only of spaces MUST NOT be saved: the field MUST go back to the saved one, the page saying "Enter a
username".

#### Scenario: a new username
- **GIVEN** PlayerOne's username is "PlayerOne"
- **WHEN** they change it to "  StepQueen " and leave the field
- **THEN** their username is "StepQueen"
- **AND** the window's corner reads "Saved" with an "Undo"

#### Scenario: a blank username
- **GIVEN** PlayerOne's username is "PlayerOne"
- **WHEN** they clear the field and leave it
- **THEN** the page says "Enter a username"
- **AND** their username is still "PlayerOne", in the field as well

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
The Country field MUST list the site's countries in name order, each with its flag, and "No country", show the
player's country or "No country", and save a pick as soon as it is made (see ACCOUNT-023).

#### Scenario: clearing the country
- **GIVEN** PlayerThree's country is set
- **WHEN** they pick "No country"
- **THEN** their account has no country

### Requirement: ACCOUNT-006 Each profile save announces the saved account
Every save of the username, the country, the state or Public - on `/Account`, on `/Setup`, or from `/Communities`, where
a country, a state and going public are saved (see CMAP-017, CMAP-018) - and every lock and unlock (see ACCOUNT-016)
MUST publish `UserUpdatedEvent` carrying the account as it was just saved, as the table says; a merge and its undo
publish it too (see MERGE-011, MERGE-015). A save of the username or Public MUST leave the country and the state as the
account has them. World and the places answer the event (see CMTY-012, PLACE-003, PLACE-004).

| `UserUpdatedEvent` field | Carries |
|---|---|
| `UserId` | the account |
| `Country` | the saved country, or none when the account has none |
| `State` | the saved state, or none when the account has none |
| `CountryBefore`, `StateBefore` | the country and state the account had until this save; none after a lock, an unlock, a merge or its undo |
| `IsPublic` | whether the saved account is public |

#### Scenario: going public is announced
- **GIVEN** PlayerFour's account is private
- **WHEN** they make it public on `/Account`
- **THEN** `UserUpdatedEvent` is published for PlayerFour with `IsPublic` true

### Requirement: ACCOUNT-007 Hardmode, and where it shows
The setting MUST carry the switch "Show Hardmode", the same switch as the one under the Hardmode tab's number, with "On
your session page, your Discord session cards and the highlight feeds. Your Hardmode number and board place are kept
either way.", and a link "Your Hardmode number" to that tab, which on a mix without Hardmode switches to Phoenix 2; how
it saves is HARDMODE-014's, and what it shows and hides HARDMODE-015's. Its window, "On your session page", MUST show
the player's latest Phoenix 2 session in short: up to four of its milestones - PUMBILITY, competitive levels, titles and
folder lamps - and up to three of its scores, those with a Hardmode mark before the others, with Hardmode's own
milestones and marks beside them while the switch is on and without them while it is off, as the Sessions page would
show them.

#### Scenario: turning Hardmode on
- **GIVEN** PlayerFive's Hardmode switch is off, and their latest session moved their Hardmode number
- **WHEN** they turn "Show Hardmode" on
- **THEN** their Hardmode switch is saved on
- **AND** the session in the window shows its Hardmode milestone

### Requirement: ACCOUNT-008 Who can see you asks before it changes anything
The setting MUST offer two cards, Public, "Everyone, signed in or not.", and Private, "Only you, members of your
communities, and players who have you as a rival.", the one that holds marked "Now". Picking the other MUST change
nothing yet: the window MUST show the leaderboard as it would be (see ACCOUNT-024), and under the cards the page MUST
say what would follow, as the table says, with a button that does it and one that leaves the account as it is. Doing
it MUST save the change and say "Account made Public" or "Account made Private". The setting decides who may see the
player (see VISIBLE-002).

| Heading | What would follow | Its buttons |
|---|---|---|
| "Going public" | "Anyone can open your page and see your scores and progress.", "You join the World community.", "Community tools can read your scores. You can turn that off right after." and "If you were public before, whoever followed you sees your progress again." | "Make Public" and "Stay private" |
| "Going private" | "Your scores and progress stop showing to everyone else.", "Members of your communities and players who have you as a rival still see you." and "You leave the World community."; while sharing with all tools lets tools read the player's scores, also "{n} tools stop reading your scores.", with "The {n} you connected yourself go on." when there are any | "Make Private" and "Stay public" |

#### Scenario: changing your mind
- **GIVEN** PlayerSix's account is private, and they picked Public
- **WHEN** they press "Stay private"
- **THEN** their account is still private, and Private is the card marked "Now"

#### Scenario: going private with tools reading
- **GIVEN** PlayerSix is public and shares with all tools, which lets four tools read their scores, and connected two more themselves
- **WHEN** they pick Private
- **THEN** the page says "4 tools stop reading your scores." and "The 2 you connected yourself go on."

### Requirement: ACCOUNT-009 Community tools, and sharing with all of them
Going public on `/Account` MUST turn sharing with all tools on, and going private there MUST turn it off first, the
account staying public when that fails; sharing decides which tools may read the player (see SHARE-001). The setting's
window, "Reading your scores now", MUST list every tool that reads the player's scores, their own tools included (see
SHARE-007), though the directory leaves those out (see TOOLDIR-003), each with "You connected it yourself" or
"Through sharing with all tools", its corner reading "Tools, not players", and with none "No tool can read your
scores.". For a public account the setting MUST offer the switch "Share my scores with community tools", saved at once
(see ACCOUNT-023), and "See which", a link to `/CommunityTools`. For a private one, and for one that has gone private
somewhere else by the time the switch or its Undo would turn sharing on, it MUST share nothing and say instead "Sharing
with all tools needs a public profile" and "You can still connect to a single tool with an invite link from its maker.
That works either way.", with "Go public", which opens Who can see you with Public picked (see ACCOUNT-008), and "Browse
tools", a link to `/CommunityTools`.

#### Scenario: going public turns sharing on
- **GIVEN** PlayerSeven's account is private and not shared with all tools
- **WHEN** they go public
- **THEN** their account is public and shared with all tools
- **AND** the switch "Share my scores with community tools" is on

#### Scenario: a private player presses Go public
- **GIVEN** PlayerSeven's account is private and Community tools is open
- **WHEN** they press "Go public"
- **THEN** Who can see you opens with Public picked, and their account is still private

#### Scenario: a page opened before the account went private
- **GIVEN** PlayerSeven has Community tools open on a laptop, and went private on their phone after that
- **WHEN** they turn "Share my scores with community tools" on
- **THEN** their account is not shared with all tools
- **AND** the setting says "Sharing with all tools needs a public profile"

### Requirement: ACCOUNT-010 Download Scores writes the mix in view's records
In Your data, Download Scores MUST download `scores.csv` for the mix in view, written as every CSV download is (see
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

### Requirement: ACCOUNT-012 A scheduled deletion shows at the top of `/Account` with its Cancel
While the player's account is scheduled for deletion (see DELDATA-013) the top of `/Account` MUST show "Your account is
scheduled for deletion on {date}." and "Until then your profile is hidden and your game tag is cleared.", the date
written long with its weekday in the page's language, beside a "Cancel deletion" button; pressing it MUST cancel the
deletion (see DELDATA-016), say "Your account will not be deleted" and remove the notice. While Delete your account is
open, the notice MUST stand there instead of at the top (see DELDATA-014). An account not scheduled for deletion MUST
show no notice.

#### Scenario: cancelling a deletion
- **GIVEN** PlayerTen's account is scheduled for deletion
- **WHEN** they press "Cancel deletion"
- **THEN** the page says "Your account will not be deleted"
- **AND** their account is no longer scheduled for deletion

### Requirement: ACCOUNT-013 For your own programs holds the personal token
The setting's window, "What a script gets", MUST show the request a script sends for the player's own details and the
answer it gets, with the player's own username, country, public setting and game tag in it and dots where the token
goes, and MUST say "Whoever has the token" sees it. A player with no token MUST be offered New Token, which issues one
and says "New API Token Generated!". A player MUST have one token at most: a fresh one replaces the one they had,
which is refused from then on (see APIAUTH-003). While there is a token, the setting MUST show it as "API Token", and
the `Authorization` header it makes (see APIAUTH-002) as "Authorization header", each hidden until Show is pressed and
each with a Copy; New Token MUST then first ask "Replace your token?", saying "Programs that use this one stop
working.". API Documentation MUST open `/swagger` in a new tab. What a token reaches is stated by APIAUTH-001.

#### Scenario: a first token
- **GIVEN** PlayerTwelve has never had a personal token
- **WHEN** they press New Token
- **THEN** the page says "New API Token Generated!" and shows the token's box, its letters hidden
- **AND** Show and Copy are offered for the token and for the header

#### Scenario: a fresh token replaces the old one
- **GIVEN** PlayerTwelve has a personal token that a script of theirs uses
- **WHEN** they press New Token and agree to replace it
- **THEN** the setting holds the fresh token, and still does after a reload
- **AND** the script's next call is answered `401` until it is given the fresh token

#### Scenario: replacing a token
- **GIVEN** PlayerTwelve has a personal token
- **WHEN** they press New Token and then Keep
- **THEN** their token is the one they had

### Requirement: ACCOUNT-014 Where a remembered choice is kept
A choice the site remembers for a viewer - a density, a tab, a filter, the mix, a language, the Site colors, the
Hardmode switch - MUST be kept as the table says, and a choice made in a browser while signed out MUST NOT be carried
onto the account on sign-in. A saved choice MUST answer from the next page load, on any device the player is signed in
on, and choices saved at the same moment MUST all be kept, on an account that had none saved included. A choice kept in
a browser that the site can't read any more MUST count as never made, with the page working as usual. Four are kept
differently as well, as their own specs say: the mix, which the browser also remembers (see CURMIX-003), the language,
which the browser remembers for a visitor who is not signed in (see LANG-005), the step chart's choices, which only
the browser keeps (see STEPS-010), and the Chart Randomizer's density and remembered settings, which it keeps only for
a signed-in player (see RAND-005, RAND-007).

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

#### Scenario: a choice from before the site moved
- **GIVEN** a visitor who is not signed in picked the Compact density on `/Charts`, and the site has since moved to a new server
- **WHEN** they open `/Charts`
- **THEN** the page opens with the default density
- **AND** a density they pick now is remembered

### Requirement: ACCOUNT-015 `POST Preferences/Set` saves a page's presentation choice
`POST Preferences/Set` MUST take a form `key` and `value` from a signed-in player and save it on their account (see
ACCOUNT-014), answering `204` with no body, when `value` is not blank and `key` begins with `Density__` or
`WeeklyCharts__` in exactly that letter case; any other request from a signed-in player MUST be answered `400` and
save nothing. A request from a visitor who is not signed in MUST save nothing.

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
- **AND** their Site colors are unchanged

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

### Requirement: ACCOUNT-018 RISE songs, and whether the player counts as linked
The setting MUST carry a "RISE linked" switch that shows whether the player counts as linked (see CHANNEL-015), with the
caption "Some Phoenix 2 songs open only with a linked RISE account. While this is off, tier lists and suggestions leave
them out.", followed, while it is on because of their scores alone, by "It's on because you have a score on one of their
doubles." Flipping it MUST save the choice on the account (`Universal__RiseLinked`, see ACCOUNT-014 and ACCOUNT-023),
and a saved choice, on or off, MUST win over their scores from then on. Its window, "Singles {level}, on your tier list"
or "Doubles {level}, on your tier list", MUST show some charts of one Phoenix 2 folder that holds such songs, on the
side the player is stronger on: the one nearest their competitive level where the switch changes something, or, where it
changes nothing in any, the nearest. Those songs MUST stand among the charts while the switch is on, and while it is off
the line the tier lists show MUST stand in their place (see TIERS-027). One the player has a score on stays on the tier
lists either way, so the window MUST leave it out while others are there to show.

#### Scenario: on by itself
- **GIVEN** PlayerSix has never touched the switch and has a score on Skybound D20 on Phoenix 2
- **WHEN** they open RISE songs
- **THEN** the switch reads on, and its caption ends "It's on because you have a score on one of their doubles."

#### Scenario: turned off by hand
- **GIVEN** PlayerSix's switch is on because of that score
- **WHEN** they turn it off
- **THEN** the RISE songs leave the window
- **AND** the switch reads off when they open the setting again

### Requirement: ACCOUNT-019 The settings, each with its answer
`/Account` MUST list the settings in the table, in its order and under its three headings, each on a row with its
name, its answer in words as the table says, and a small picture of that answer. Pressing a row MUST open it (see
ACCOUNT-020). Under the list the page MUST show the account's id as "Id: {id}" with the tip "Used primarily for
debugging", and a button that copies the id and says "Copied to Clipboard!".

| Heading | Setting | Its answer |
|---|---|---|
| You and other players | Your name and picture | the username, then the country when there is one |
| You and other players | Who can see you | "Public, so everyone" or "Private" |
| You and other players | Community tools | "{n} tools reading now" (see ACCOUNT-009), or "Nothing is shared with tools" |
| You and other players | Your peers | the peer sources ticked, or "Nobody, so scores render plain" |
| Your scores | Score colors and glow | the color system, then the glow rule |
| Your scores | Hardmode | "Shown on your sessions, Discord cards and highlights" or "Not shown" |
| Your scores | RISE songs | "RISE linked" or "Not linked, so those songs are left out" |
| Your scores | Your data | "Download, undo an import, delete" |
| Site and account | Site colors | "Match Current Mix", or "Always {mix}" |
| Site and account | Language | the language's own name, or "Automatic, {language} now" |
| Site and account | Ways to sign in | the methods connected; with a single one, the warning "{method} is your only way in" |
| Site and account | For your own programs | "You have an API token" or "No API token" |

#### Scenario: a player with one way in
- **GIVEN** PlayerSixteen's account holds a Google sign-in and no other
- **WHEN** they open `/Account`
- **THEN** the row Ways to sign in reads "Google is your only way in", as a warning

### Requirement: ACCOUNT-020 The address that opens each setting
`/Account` MUST open on the setting its address names, as the table says, a value read in any letter case, and
pressing a row MUST put that setting's address in the browser's address bar. An address that names none, or a value
the table does not list, MUST open the list, with Your name and picture open beside it where there is room (see
ACCOUNT-021). An address carrying a `linkResult` of `Linked`, `AlreadyLinked` or `Conflict` (see SIGNMETH-006) MUST
open Ways to sign in whatever else it says.

| Setting | Opened by | Stated by |
|---|---|---|
| Your name and picture | `open=name`, `tab=profile` | AVATAR-004, ACCOUNT-003, ACCOUNT-005, ACCOUNT-024 |
| Who can see you | `open=visibility` | ACCOUNT-008, ACCOUNT-024 |
| Community tools | `open=tools` | ACCOUNT-009 |
| Hardmode | `open=hardmode` | ACCOUNT-007 |
| RISE songs | `open=rise` | ACCOUNT-018 |
| Your data | `open=data` | ACCOUNT-010, ACCOUNT-025 |
| Undo an import, in Your data | `open=undo`, `/Account/Data/Undo` | UNDO-005 |
| Delete scores and other data, in Your data | `open=delete`, `/Account/Data/Delete` | DELDATA-001 |
| Delete your account, in Delete scores and other data | `open=leave` | DELDATA-010 |
| Your peers | `open=peers`, `tab=peers` | PEERS-001 |
| Score colors and glow | `open=colors` | PEERS-001 |
| Site colors | `open=theme` | THEME-003 |
| Language | `open=language` | LANG-007 |
| Ways to sign in | `open=signin`, `tab=signin` | SIGNMETH-001 |
| Merge another account, in Ways to sign in | `open=merge`, `/Account/Merge` | MERGE-001 |
| Your merge, in Ways to sign in | `open=merged` | MERGE-014 |
| For your own programs | `open=api`, `tab=api` | ACCOUNT-013 |

#### Scenario: a link from before
- **GIVEN** PlayerOne is signed in
- **WHEN** they open `/Account?tab=API`
- **THEN** For your own programs is open

#### Scenario: a value nothing answers
- **GIVEN** PlayerOne is signed in
- **WHEN** they open `/Account?open=nonsense`
- **THEN** the list is shown

### Requirement: ACCOUNT-021 A setting opens beside the list, or over it on a narrow screen
On a page at least 700 pixels wide the list MUST stay in view with the open setting beside it. On a narrower one the
setting MUST open in a sheet over the list, and closing it, by its button or with the browser's Back, MUST bring back
the list with that row in focus; there the player's own row on the leaderboard MUST stand above the list, with "Change"
opening Your name and picture, in place of that setting's row. A setting whose sheet was closed MUST start afresh when
its row is pressed again, even while the sheet is still closing. A page that changes its width during a visit, as a
phone does when it is folded or opened, MUST keep the same setting open, with everything typed in it. A box open over
the setting, such as Connect PIUGAME, MUST stay open with what is typed in it, and the setting MUST take its new place
once that box is closed.

#### Scenario: a phone unfolded with a setting open
- **GIVEN** PlayerSeventeen has Site colors open in the sheet on a 411 pixel wide screen
- **WHEN** they unfold the phone and the page is 750 pixels wide
- **THEN** Site colors is open beside the list, and no sheet is shown

#### Scenario: another row pressed right away
- **GIVEN** PlayerSeventeen has Your name and picture open in the sheet, with the avatar picker in it
- **WHEN** they close the sheet and press Site colors before it is gone
- **THEN** the sheet shows Site colors
- **AND** Your name and picture opens without the picker the next time

#### Scenario: a phone turned while a box is open
- **GIVEN** PlayerSeventeen has typed their username in Connect PIUGAME on a 390 pixel wide screen
- **WHEN** they turn the phone and the page is 844 pixels wide
- **THEN** the box is still open, with the username in it

### Requirement: ACCOUNT-022 A setting starts with a window on what it changes
Above its controls a setting MUST show a window: a piece of the page the setting changes, drawn from the player's own
data on the mix in view, with a heading that says which piece it is and, in its corner, who sees it, as the table
says. A change made in the setting MUST show in the window at once. Nothing in the window MUST answer a press, unless
the setting's own rule says so. A player with no scores to draw from MUST see sample scores under the tag "An example
until you have scores". A window's data MUST be asked for when its setting is opened, never for the whole page at
once.

| Who sees the piece | The corner reads |
|---|---|
| other players, for a public player | "Others see this" |
| other players, for a private player | "Those who can see you see this" |
| the player alone | "Only you see this" |
| whoever's eyes the player borrows on Who can see you (see ACCOUNT-024) | nothing |
| anyone else | what the setting's own rule says |

#### Scenario: a new player opens a setting
- **GIVEN** PlayerEighteen has no scores, and a setting's window is made of scores
- **WHEN** they open that setting
- **THEN** the window shows sample scores under "An example until you have scores"

### Requirement: ACCOUNT-023 A change is saved at once, and Undo takes it back
A change made in a setting MUST be saved as soon as it is made, with no Save button, and the window's corner MUST then
read "Saved" with an "Undo" for eight seconds, longer while the Undo has the focus. Undo MUST save again what held
before that setting's first change of those eight seconds, and the corner MUST read "Put back". A save MUST write only
what the player changed and leave the rest of the account as it is stored at that moment, whatever the open page still
shows, and a save of the username, the country, the avatar or who can see the player MUST be finished also when they
leave the page while it runs. A change that could not be saved MUST be said, and the setting MUST show what is saved.
The changes in the table MUST offer no Undo.

| Change | Instead |
|---|---|
| going public or private | it asks first (see ACCOUNT-008) |
| a language | the page comes back in it (see LANG-007), and the old one can be picked again |
| a new token | replacing one asks first (see ACCOUNT-013) |
| connecting or disconnecting a way to sign in | disconnecting asks first (see SIGNMETH-011) |
| undoing an import, deleting, merging | each says first what it does (see UNDO-008, DELDATA-007, MERGE-008) |

#### Scenario: two changes, one Undo
- **GIVEN** PlayerNineteen's Site colors read "Match Current Mix", and they picked XX and then Rise within eight seconds
- **WHEN** they press "Undo"
- **THEN** their Site colors read "Match Current Mix"
- **AND** the corner reads "Put back"

#### Scenario: a page that has been open for a while
- **GIVEN** PlayerNineteen has `/Account` open on a laptop, and went private on their phone after that
- **WHEN** they save another username on the laptop, and then press "Undo"
- **THEN** each time the username is saved and their account is still private

### Requirement: ACCOUNT-024 The leaderboard around you, as others see it
The window of Your name and picture and of Who can see you MUST show the leaderboard the table names for the mix in view
around the player: the two rows above theirs, their own, marked "You", and the two below, each with its place, name,
flag, avatar and figures as that board has them; a player without a place MUST stand last, under two rows and over none.
On Who can see you the player MUST be able to choose whose eyes it borrows: "Anyone", each community players made that
they belong to, or "You". It MUST then show the players that viewer sees by VISIBLE-002, with the places that viewer
would read; where the viewer does not see the player, their row MUST give way to "You aren't here for them". It MUST
never name a player the signed-in player may not see themselves. Under the board Your name and picture MUST say where
the place comes from, or nothing, as the second table says, with "Import scores" to the mix's importer (see NAV-024).

| The mix in view | The board |
|---|---|
| has PUMBILITY | PUMBILITY, with the playstyle, the charts passed and the competitive level where there is room |
| scores by letter grades (see CATALOG-002) | Net Score, with the counts of SSS, SS, S and A where there is room |

| The player | The line reads |
|---|---|
| is on the board through an official import | "Your place is from your last import, {date}." |
| is on the board of a mix that scores by letter grades | "Your place is from the scores you uploaded." |
| is on the board of any other mix, with no stored official import on it (see UNDO-003) | nothing |
| has scores, none on this mix | "You're not on this board yet. It starts with your first scores on {mix}.", their row standing without a place |
| has scores on this mix and no place, because none of them counts on the board | nothing |
| has no scores at all | "Your place and your PUMBILITY come with your first import.", with Net Score in its place on a mix that has that board |

#### Scenario: a private player looks through a stranger's eyes
- **GIVEN** PlayerTwenty is private and 112th on Phoenix 2's PUMBILITY board
- **WHEN** they open Who can see you, which shows the board as "Anyone" sees it
- **THEN** "You aren't here for them" stands where their row would be
- **AND** the player under it has the 112th place

#### Scenario: a community the player belongs to
- **GIVEN** PlayerTwenty is private and a member of Example Crew, which players made
- **WHEN** they choose Example Crew
- **THEN** their own row is on the board

#### Scenario: passes worth no PUMBILITY yet
- **GIVEN** PlayerTwentyOne imported three Phoenix 2 passes, each worth 0 PUMBILITY
- **WHEN** they open Your name and picture on Phoenix 2
- **THEN** their row stands last, without a place
- **AND** nothing is said about where a place comes from

### Requirement: ACCOUNT-025 Your data: what is kept, and the ways to take it, take it back or delete it
The setting's window, "Scores kept, by mix", MUST show a bar for each mix the player holds records on, the most played
first and as long as its count of records, with the count beside it, and with none "Nothing yet. Your first import fills
this.". Under it the setting MUST offer, in this order, "Download Scores" and "Upload XX Scores" (see ACCOUNT-010), the
player's three newest imports and play sessions as Undo an import lists them (see UNDO-005), each with an Undo that
opens it there unless it is too old to undo (see UNDO-007), "All {n} of them", which opens Undo an import, when there
are more than those three, and "Manage or delete my data", which opens Delete scores and other data (see DELDATA-001).
With no stored session it MUST say "Nothing to undo yet. Every import and play session shows up here, and you can take
any of them back." in their place.

#### Scenario: undoing the newest import
- **GIVEN** PlayerNine's newest stored session is an import on Phoenix 2
- **WHEN** they press Undo beside it in Your data
- **THEN** Undo an import opens with that import picked
- **AND** nothing is undone yet

### Requirement: ACCOUNT-026 A state, for the United States
While the country is the United States of America, `/Account` MUST show a State field right under Country, listing "No
state" first, then the 50 states and the District of Columbia by name, with "Whoever sees your country sees your state
too." under it, and MUST save a pick as soon as it is made. With any other country, or none, it MUST NOT be shown, and
the account MUST hold no state. The country and the state MUST be saved in one step.

#### Scenario: another country takes the state along
- **GIVEN** PlayerTwentyFive's country is the United States of America and their state is Oregon
- **WHEN** they pick Canada in the Country field
- **THEN** their account's country is Canada and it has no state

#### Scenario: picking a state
- **GIVEN** PlayerTwentyFive's country is the United States of America and they have no state
- **WHEN** they pick Oregon in the State field
- **THEN** their account's state is Oregon
