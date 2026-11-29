---
prefix: TOOLDIR
claims:
  routes: [/CommunityTools, "/CommunityTools/Invite/{Code:guid}"]
---
# Community Tools - the directory of tools and the invite page

## Purpose

Community tools are sites and programs other players build on PIU Scores data. `/CommunityTools` is where a
signed-in player browses the listed tools, connects to one, visits a listing-only one, and reviews and takes back the
access tools have to their scores. A tool's maker can also send an invite link, `/CommunityTools/Invite/{code}`,
which describes the tool to anyone, signed in or not, and lets a player connect from there. This spec covers the two
pages and the connect, disconnect and block choices they offer; what those choices do to which players a tool may
read, how a tool gets listed, and what a tool in PIUGame session mode receives are their own specs. A tool in
PIUGame session mode acts on the player's account on the official PIU site, whose behavior is not described here.

## Requirements

### Requirement: TOOLDIR-001 The directory is for signed-in players
`/CommunityTools` MUST send a visitor who is not signed in to sign in and back to `/CommunityTools` (see SIGNIN-008),
reading nothing about tools or connections first. It MUST be available whatever the mix in view is.

#### Scenario: an anonymous visitor
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `/CommunityTools`
- **THEN** they are sent to sign in, with `/CommunityTools` as the address to come back to

### Requirement: TOOLDIR-002 The header and the page's buttons
The directory MUST be titled "Community Tools" with the line "Built by players, on your scores. You choose who gets
access.", and MUST carry the buttons the table names.

| Button | Shown to | Goes to |
|---|---|---|
| "Dev Console" | a player who has made at least one tool, of any kind or listing state | `/Developers` |
| "Create a tool" | a player who has made no tool | `/Developers` |
| "Have an invite link?" | every signed-in player, below the list | the invite link dialog (see TOOLDIR-013) |
| "Review queue" | the maintainer only, below the list | `/Admin/CommunityTools` |

#### Scenario: a player who has made a tool
- **GIVEN** PlayerFour has registered a private tool called Step Planner
- **WHEN** they open `/CommunityTools`
- **THEN** the header shows "Dev Console", not "Create a tool"

### Requirement: TOOLDIR-003 The access strip says how many tools can read your scores
Above the list, the directory MUST show a strip counting the tools that can read the player (see SHARE-007), leaving
out every tool the player made themselves, and reading as the table says.

| Tools counted | The strip reads |
|---|---|
| one or more | "{n} tools can read your scores." then "You can take that back at any time.", with a "Review access" button that opens the dialog of TOOLDIR-012 |
| none | "No tools can read your scores." then "Connect one below, or turn on sharing with all tools on your Account page." |

#### Scenario: two tools read the player
- **GIVEN** PlayerFive connected directly to Step Planner and shares with all tools, which lets Combo Coach read them
- **WHEN** they open `/CommunityTools`
- **THEN** the strip reads "2 tools can read your scores."
- **AND** a "Review access" button is shown

### Requirement: TOOLDIR-004 The list holds the Public tools that may take players
The list MUST show every Public tool (see REVIEW-002) that may take players beyond its maker (see SHARE-003), of either
kind, and no other tool, ordered by connected players (see TOOLDIR-005), most first, tools with the same count in no
set order. With no tool to show, the page MUST say "No tools are listed yet" and "Build the first one, or connect to a
private tool with an invite link." in place of the list.

#### Scenario: a listed tool whose maker unlinked Discord
- **GIVEN** Step Planner and Combo Coach are both Public, and Combo Coach's maker has no Discord linked
- **WHEN** PlayerSix opens `/CommunityTools`
- **THEN** Step Planner is listed
- **AND** Combo Coach is not

### Requirement: TOOLDIR-005 What a row shows
Each row MUST show what the table says. A tool's connected players MUST be the players it may read (see SHARE-001),
by a direct connection or through sharing with all tools, not counting its own maker.

| Part of the row | What it shows |
|---|---|
| The mark | the tool's initials in capitals: the first two letters of a one-word name, or the first letter of each of its first two words |
| The name | the tool's name, followed by a "Connected" chip when it counts toward the strip (see TOOLDIR-003), a "Site only" chip for a listing-only tool, and a "PIUGame session" chip for a tool in PIUGame session mode |
| The description | the tool's description, when it has one |
| The byline | "by {maker}", then, for a tool that reads scores, " · {n} Players" with its connected players, then, when the tool has a source link, " · Read the source", a link that opens the source in a new tab |
| The action | one button (see TOOLDIR-006) |

#### Scenario: a listing-only tool
- **GIVEN** Chart Atlas is a Public listing-only tool made by PlayerNine, with a source link
- **WHEN** PlayerSix opens `/CommunityTools`
- **THEN** its row carries a "Site only" chip and reads "by PlayerNine · Read the source"
- **AND** no player count is shown for it

### Requirement: TOOLDIR-006 A row's one action
Each row MUST offer one action, chosen by the first line of the table that fits. A tool the player made never counts
as connected on this page (see TOOLDIR-003).

| The tool | The action |
|---|---|
| a listing-only tool | "Visit", which opens the tool's site in a new tab |
| counts toward the strip, and the player connected to it directly | "Disconnect" (see TOOLDIR-011) |
| counts toward the strip through sharing with all tools | "Block this tool" (see TOOLDIR-011) |
| anything else | "Connect", which opens the connect dialog (see TOOLDIR-009) |

#### Scenario: a tool reached through sharing with all tools
- **GIVEN** PlayerFive shares with all tools and never connected to Combo Coach, which reads them that way
- **WHEN** they open `/CommunityTools`
- **THEN** Combo Coach's row carries a "Connected" chip and a "Block this tool" button

### Requirement: TOOLDIR-007 Visit and Read the source count a directory click
Each press of a row's "Visit" or "Read the source" MUST count a directory click for the tool as INSIGHT-003 says, and
the link MUST open whether or not the click is counted.

#### Scenario: a player visits a listing-only tool
- **GIVEN** Chart Atlas is a Public listing-only tool
- **WHEN** PlayerSix presses "Visit" on its row
- **THEN** Chart Atlas's directory clicks for that hour go up by one

### Requirement: TOOLDIR-008 The connect dialog for a tool that reads scores
For a tool that is not in PIUGame session mode, the connect dialog MUST be titled "Connect {tool}", MUST say "It will
be able to read" and "Your scores, plates and player profile, on every mix you've played.", then "It cannot record
scores or change anything on your account. You can disconnect any time from Community Tools.", and MUST offer
"Cancel" and "Connect".

#### Scenario: opening the dialog
- **GIVEN** Step Planner reads scores and is not in PIUGame session mode
- **WHEN** PlayerSix presses "Connect" on its row
- **THEN** a dialog titled "Connect Step Planner" opens with "Cancel" and "Connect"

### Requirement: TOOLDIR-009 Which connect dialog opens
"Connect" on a directory row and "Connect {tool}" on an invite page MUST open the same dialog, chosen by what the tool
asked for when the page was loaded: TOOLDIR-008's dialog for a tool that reads scores, and the session warning (see
PGSESS-004) for a tool in PIUGame session mode. "Cancel" MUST close either dialog without connecting anything, and
MUST clear the session warning's tick, so the warning opens unticked the next time.

#### Scenario: a session-mode tool's invite
- **GIVEN** Session Mirror is in PIUGame session mode and was made by PlayerEight
- **WHEN** PlayerSix presses "Connect Session Mirror" on its invite page
- **THEN** the dialog titled "Session Mirror needs your PIUGame session" opens, not "Connect Session Mirror"

### Requirement: TOOLDIR-010 Pressing connect
Pressing the dialog's connect button MUST connect the player as SHARE-006 says, MUST say "{tool} can now read your
scores", and MUST show the tool as connected: the directory reloads, and an invite page turns to its connected line
(see TOOLDIR-016). A connection that is refused - the tool deleted meanwhile, or refused as SHARE-003 or PGSESS-005
says - MUST share nothing and raise the error bar (see PAGE-008), with no message of its own.

#### Scenario: a tool moves to session mode while the dialog is open
- **GIVEN** PlayerSix opened Step Planner's "Connect Step Planner" dialog, and its maker then switched it to PIUGame session mode
- **WHEN** PlayerSix presses "Connect"
- **THEN** no connection is made
- **AND** the error bar appears

### Requirement: TOOLDIR-011 Disconnect and Block this tool
A tool that can read the player (see SHARE-007), other than one they made, MUST offer the button the table gives in
Review access (see TOOLDIR-012) and on its directory row, where the row's one action allows it (see TOOLDIR-006).
Pressing it MUST do what SHARE-008 says of that button, then show the message the table gives and reload the page.

| The tool reaches the player | Button | Then the page says |
|---|---|---|
| connected directly | "Disconnect" | "{tool} can no longer read your scores" |
| through sharing with all tools only | "Block this tool" | "{tool} can no longer read your scores" |

#### Scenario: blocking one tool of two
- **GIVEN** PlayerFive shares with all tools, which lets Combo Coach and Step Planner read them
- **WHEN** they press "Block this tool" on Combo Coach's row
- **THEN** the page says "Combo Coach can no longer read your scores"
- **AND** Combo Coach's row offers "Connect"

### Requirement: TOOLDIR-012 Review access lists who can read your scores
The "Review access" dialog MUST be titled "Who can read your scores" and MUST list the tools the strip counts (see
TOOLDIR-003), by name from A to Z ignoring letter case, each with "You connected directly" or "Through "share with all
tools"", then " · by {maker}", and the button TOOLDIR-011 gives. It MUST close with "Close".

#### Scenario: a tool connected directly
- **GIVEN** PlayerFive connected directly to Step Planner, made by PlayerEight
- **WHEN** they open "Review access"
- **THEN** Step Planner's line reads "You connected directly · by PlayerEight" with a "Disconnect" button

### Requirement: TOOLDIR-013 Following an invite link from the directory
The "Have an invite link?" dialog MUST say "Paste the whole link, or just the code at the end of it.", with a field
labelled "Invite link". Its "Continue" button MUST be pressable only while the field, trimmed and with any trailing
"/" removed, ends in an invite code after its last "/" (or is one), and pressing it MUST open that code's invite page
at `/CommunityTools/Invite/{code}`. "Cancel" MUST close the dialog.

#### Scenario: pasting a whole link
- **GIVEN** PlayerSix was sent an invite link ending in `/CommunityTools/Invite/2f1c7a9e-0b4d-4e8a-9c1f-5d6e7f8a9b0c/`
- **WHEN** they paste it and press "Continue"
- **THEN** `/CommunityTools/Invite/2f1c7a9e-0b4d-4e8a-9c1f-5d6e7f8a9b0c` opens

### Requirement: TOOLDIR-014 An invite page anyone can open, and a link that doesn't work
`/CommunityTools/Invite/{code}` MUST open for anyone, signed in or not, and MUST be titled with the tool's name. A code
that was never issued or has been revoked, or whose tool has been deleted, MUST show "This invite link doesn't work"
and "It may have been revoked, or the tool may be gone. Ask whoever sent it for a fresh link.", with a "Browse tools"
link to `/CommunityTools`, under the title "Community Tools". An address whose code is not an invite code's shape is
answered as not found (see PAGE-009).

#### Scenario: a revoked invite
- **GIVEN** Step Planner's maker revoked the invite code a visitor was sent
- **WHEN** the visitor opens that invite page
- **THEN** the page says "This invite link doesn't work"

### Requirement: TOOLDIR-015 What an invite page says about the tool
An invite page for a working code MUST show the tool's name, "invited you to connect", its description when it has
one, and chips reading "Public tool" for a Public tool or "Private tool" for any other, "by {maker}" and "{n}
Players", the players the tool may read (see SHARE-001) other than its maker, shown for a listing-only tool too. It
MUST add a "Visit site" link when the tool has a site and a "Read the source" link when it has a source link, each
opening in a new tab.

#### Scenario: a private tool's invite
- **GIVEN** Step Planner is Private, is made by PlayerEight and reads three players besides its maker
- **WHEN** a visitor opens its invite page
- **THEN** the chips read "Private tool", "by PlayerEight" and "3 Players"

### Requirement: TOOLDIR-016 What an invite page offers
An invite page for a working code MUST offer what the first line of the table that fits says. A viewer counts as
connected when the tool can read them (see SHARE-007), as its maker is from the moment it is registered (see
SHARE-004).

| The viewer and the tool | The page shows |
|---|---|
| the tool may not take players (see SHARE-003) and the viewer is not connected | "{tool} can't connect players yet", then the reason, which begins "Its maker still has to link a Discord account" and ends "Nothing has been shared.", and a "Browse tools" link; no sign-in button and no connect button |
| any other viewer | a box saying what the tool gets: "This tool asks for your PIUGame session" and "That is control of your PIUGame account, not just your scores. You'll see the full warning before anything is shared." for a tool in PIUGame session mode, otherwise "What it will be able to read" and "Your scores, your plates and your player profile, on every mix you've played. It cannot record scores, change anything, or act as you."; then the line below for that viewer |
| ...not signed in | "Sign in to continue", which comes back to this invite page after signing in (see SIGNIN-008), with "You'll come back here after signing in. Nothing is shared until you press Connect." |
| ...connected | "{tool} can now read your scores", with a "Community Tools" link to `/CommunityTools` |
| ...signed in and not connected | "No thanks", a link to `/CommunityTools`, and "Connect {tool}", which opens the connect dialog (see TOOLDIR-009); connecting there turns the page to the connected line |

#### Scenario: a player already connected to a tool that can no longer take players
- **GIVEN** PlayerSix connected directly to Step Planner, whose maker has since unlinked their Discord account
- **WHEN** PlayerSix opens Step Planner's invite page
- **THEN** the page says "Step Planner can now read your scores"
- **AND** it does not say "Step Planner can't connect players yet"

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor who is not signed in, and a tool whose maker has Discord linked
- **WHEN** they open the tool's invite page
- **THEN** a "Sign in to continue" button is shown in place of "Connect"

### Requirement: TOOLDIR-017 A private profile is told a direct connection still works
An invite page that offers "Connect {tool}" to a signed-in player whose profile is private MUST add "Connecting one
tool you trust works fine on a private profile — it's a direct connection, not public sharing. Your profile stays
private and no other tool gains access.", and MUST NOT show it to a public profile or to a player already connected.

#### Scenario: a private player opens an invite
- **GIVEN** PlayerSeven's profile is private and they are not connected to Step Planner
- **WHEN** they open Step Planner's invite page
- **THEN** the page says "Connecting one tool you trust works fine on a private profile"
