---
prefix: TOOLDIR
claims:
  routes: [/CommunityTools, "/CommunityTools/Invite/{Code:guid}"]
---
# Community Tools - the directory of tools and the invite page

## Purpose

Community tools are sites and programs other players build on PIU Scores data. `/CommunityTools` is where a signed-in
player sees which tools read their scores, switches one off, connects another, and visits a tool that is only a site.
A tool's maker can also send an invite link, `/CommunityTools/Invite/{code}`, which describes the tool to anyone,
signed in or not, and lets a player connect from there. This spec covers the two pages and the connect, disconnect and
block choices they offer; what those choices do to which players a tool may read, how a tool gets listed, and what a
tool in PIUGame session mode receives are their own specs. A tool in PIUGame session mode acts on the player's account
on the official PIU site, whose behavior is not described here.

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
| "Your tool", or "Your tools" for more than one | a player who has made a tool, of any kind or listing state | `/Developers` |
| "Create a tool" | a player who has made none | `/Developers` |
| "Review queue", with the number of tools waiting in brackets when there are any | the maintainer only | `/Admin/CommunityTools` |

#### Scenario: a player who has made a tool
- **GIVEN** PlayerFour has registered a private tool called Step Planner
- **WHEN** they open `/CommunityTools`
- **THEN** the header shows "Your tool", not "Create a tool"

### Requirement: TOOLDIR-003 The page opens with the tools that can read your scores
The directory MUST open with the player's name and how many tools can read them (see SHARE-007), leaving out every
tool the player made themselves: "{n} tools can read your scores", "1 tool can read your scores" or "No tools can read
your scores". With it MUST stand what a tool gets: "A tool that reads them gets your scores, plates and profile, on
every mix. It can't change anything on PIU Scores. Switched off, it may keep what it already has." Each tool counted
MUST have a row in the list the table gives, with a line from the player to it (see WIRE-001) and a switch that is on
(see TOOLDIR-011). From eleven rows on, the second list MUST show the first eight and "and {n} more", which shows the
rest.

| The tool reaches the player | Its list | In this order | Its line |
|---|---|---|---|
| connected directly | "You connected" | by name, A to Z, ignoring letter case | thick, and double for a tool in PIUGame session mode |
| through sharing with all tools only | "Through sharing with all tools" | the Public ones first, then by name | thin, from the switch of TOOLDIR-018 |

#### Scenario: two tools read the player
- **GIVEN** PlayerFive connected directly to Step Planner and shares with all tools, which lets Combo Coach read them
- **WHEN** they open `/CommunityTools`
- **THEN** the page says "2 tools can read your scores"
- **AND** Step Planner stands under "You connected", and Combo Coach under "Through sharing with all tools"

### Requirement: TOOLDIR-004 More tools holds the other Public tools that may take players
"More tools" MUST show every Public tool (see REVIEW-002), of either kind, that may take players beyond its maker (see
SHARE-003) and has no row above it (see TOOLDIR-003), and no other tool, ordered by connected players (see
TOOLDIR-005), most first, tools with the same count in no set order. With no such tool it MUST say "Every listed tool
reads your scores already." while a listed tool reads the player, and while none does "No tools are listed yet." and
"Build the first one, or connect to a private tool with an invite link." While the last one was only switched off on
the page and still has its row above (see TOOLDIR-011), it MUST say neither.

#### Scenario: a listed tool whose maker unlinked Discord
- **GIVEN** Step Planner and Combo Coach are both Public, neither reads PlayerSix, and Combo Coach's maker has no Discord linked
- **WHEN** PlayerSix opens `/CommunityTools`
- **THEN** Step Planner is under "More tools"
- **AND** Combo Coach is not on the page

### Requirement: TOOLDIR-005 What a row shows
Each row MUST show what the table says. A tool's connected players MUST be the players it may read (see SHARE-001), by
a direct connection or through sharing with all tools, not counting its own maker. Pressing a row MUST open it in its
place, one row at a time, and pressing it again MUST close it.

| Part of the row | What it shows |
|---|---|
| The mark | the tool's initials in capitals: the first two letters of a one-word name, or the first letter of each of its first two words, on a color that stays the same for the same name |
| The name | the tool's name and "by {maker}", then "Yours" for a tool the player made, "PIUGame session" for a tool in that mode, or "Site only" for a listing-only tool |
| The description | the tool's description while the tool is Public, whole, but cut to one line in the lists of the tools that read the player, except for a tool in PIUGame session mode; for any other tool none, here or in the opened row |
| The count | under "More tools", "{n} players" for a tool that reads scores |
| The action | under "More tools", one button (see TOOLDIR-006) |
| Opened | how the tool reaches the player, or why it doesn't, what it gets, a Public tool's whole description with "Visit site" when it has a site and "Its source code", each opening in a new tab, and "Disconnect {tool}" or "Block {tool}" (see TOOLDIR-011) |

#### Scenario: a listing-only tool
- **GIVEN** Chart Atlas is a Public listing-only tool made by PlayerNine
- **WHEN** PlayerSix opens `/CommunityTools`
- **THEN** its row reads "by PlayerNine" and "Site only"
- **AND** no player count is shown for it
#### Scenario: a tool nobody has approved
- **GIVEN** PlayerFive shares with all tools, which lets the Private tool Folder Notes read them, and Folder Notes has a description
- **WHEN** they open `/CommunityTools`
- **THEN** Folder Notes is there with its name and its maker
- **AND** its description is nowhere on the page

### Requirement: TOOLDIR-006 A row's one action under More tools
Each row under "More tools" MUST offer one action, chosen by the first line of the table that fits.

| The tool | The action |
|---|---|
| one the player made | "Open its console", which opens `/Developers/{toolId}` |
| a listing-only tool | "Visit", which opens the tool's site in a new tab |
| a tool in PIUGame session mode | "Connect", which opens the session warning (see PGSESS-004) |
| anything else | "Connect", which asks on the spot (see TOOLDIR-019) |

#### Scenario: a maker's own listed tool
- **GIVEN** PlayerEight's tool Step Planner is Public
- **WHEN** PlayerEight opens `/CommunityTools`
- **THEN** its row says "Yours" and offers "Open its console", not "Connect"

### Requirement: TOOLDIR-007 Visit and Its source code count a directory click
Each press of a listing-only tool's "Visit", or of "Its source code" in an opened row, MUST count a directory click
for the tool as INSIGHT-003 says, and "Visit site" MUST NOT. Every one of them MUST open whether or not the click is
counted.

#### Scenario: a player visits a listing-only tool
- **GIVEN** Chart Atlas is a Public listing-only tool
- **WHEN** PlayerSix presses "Visit" on its row
- **THEN** Chart Atlas's directory clicks for that hour go up by one

### Requirement: TOOLDIR-009 What Connect does, by page and tool
"Connect" on a directory row and "Connect {tool}" on an invite page MUST do what the table says, chosen by what the
tool asked for when the page was loaded. "Cancel" MUST close the session warning without connecting anything, and MUST
clear its tick, so it opens unticked the next time.

| The tool | On a directory row | On an invite page |
|---|---|---|
| reads scores | asks on the spot (see TOOLDIR-019) | connects at once, the page having said what the tool gets (see TOOLDIR-016) |
| is in PIUGame session mode | opens the session warning (see PGSESS-004) | opens the session warning |

#### Scenario: an ordinary tool's invite
- **GIVEN** PlayerSix is signed in, opened Step Planner's invite page, and Step Planner doesn't read them
- **WHEN** they press "Connect Step Planner"
- **THEN** Step Planner reads PlayerSix, with nothing else to answer
#### Scenario: a session-mode tool's invite
- **GIVEN** Session Mirror is in PIUGame session mode and was made by PlayerEight
- **WHEN** PlayerSix presses "Connect Session Mirror" on its invite page
- **THEN** the dialog titled "Session Mirror needs your PIUGame session" opens
- **AND** nothing is shared yet

### Requirement: TOOLDIR-010 Connecting
Connecting MUST connect the player as SHARE-006 says and MUST show it. On the directory the page MUST say "{tool} can
now read your scores", with ", and gets your PIUGame session at every import" for a tool in PIUGame session mode, the
tool's line MUST be drawn, and its row MUST stand open under "You connected". An invite page MUST turn to its
connected line (see TOOLDIR-016). A connection that is refused - the tool deleted meanwhile, or refused as SHARE-003
or PGSESS-005 says - MUST share nothing, and the page MUST say why, in English in every locale, and read itself again,
so that it shows the tool as it is now.

#### Scenario: a tool moves to session mode while the page is open
- **GIVEN** PlayerSix opened `/CommunityTools`, and Step Planner's maker then switched it to PIUGame session mode
- **WHEN** PlayerSix connects Step Planner from its row
- **THEN** no connection is made
- **AND** the page says why

### Requirement: TOOLDIR-011 Switching a tool off
Switching off a row's switch (see TOOLDIR-003), and "Disconnect {tool}" or "Block {tool}" in the opened row, MUST do
what the table says and say "{tool} can no longer read your scores". The row MUST stay in its place until the player
leaves the page: one that was connected directly with a ring and "Connect" in place of its line, any other with its
switch off and its line faint (see WIRE-002). Undo MUST be offered with the message (see LIB-011) and bring back what
was there; while sharing with all tools is off, Undo of a block MUST lift it and say that the tool reads the player
again once sharing is on. Several switched off in one pull (see WIRE-003), or one after the other while the message
stands, MUST share one message, "{n} tools can no longer read your scores", and one Undo, but a tool in PIUGame
session mode among them MUST have a message of its own, without Undo. Of several, each MUST be switched off or brought
back whatever becomes of the others, and all of them also when the player leaves the page right after the press. A
press, on the switch of TOOLDIR-018 too, MUST wait for the one before it only until that one is saved, not until the
page shows it. A switch pressed while the page has lost its connection MUST stay as it is (see LIB-014).

| The tool reaches the player | Switched off | Undo |
|---|---|---|
| connected directly | Block this tool (see SHARE-008) while the player shares with all tools, whether or not that reaches the tool today, and Disconnect while they don't | connects it again |
| connected directly, in PIUGame session mode | the same; the message adds that a PIUGame key the tool already has works until the official site expires it | none, because the session warning has to be accepted again |
| through sharing with all tools only | Block this tool (see SHARE-008) | lifts the block, with no direct connection left |

#### Scenario: blocking one tool of two
- **GIVEN** PlayerFive shares with all tools, which lets Combo Coach and Step Planner read them
- **WHEN** they switch Combo Coach off
- **THEN** the page says "Combo Coach can no longer read your scores"
- **AND** Step Planner still reads them
#### Scenario: off means off
- **GIVEN** PlayerFive connected directly to Step Planner, and shares with all tools, which would let Step Planner read them too
- **WHEN** they switch Step Planner off
- **THEN** Step Planner no longer reads PlayerFive
#### Scenario: a maker who takes everybody later
- **GIVEN** PlayerFive shares with all tools and has switched off Step Planner, which they had connected directly, and which didn't accept players who share with all tools
- **WHEN** Step Planner's maker turns "Accept players who share with all tools" on
- **THEN** Step Planner still doesn't read PlayerFive
#### Scenario: eight at once, and away
- **GIVEN** eight tools read PlayerFive through sharing with all tools
- **WHEN** they switch all eight off in one pull and open another page at once
- **THEN** none of the eight reads PlayerFive any more
#### Scenario: Undo after a block
- **GIVEN** PlayerFive has just switched off Combo Coach, which read them through sharing with all tools
- **WHEN** they press Undo
- **THEN** Combo Coach reads them through sharing with all tools again
- **AND** they are not connected to it directly

### Requirement: TOOLDIR-013 Following an invite link from the directory
Under "More tools" MUST stand a box, "Have an invite link?", saying "Paste the whole link, or just the code at the end
of it." Its "Continue" button MUST be pressable only while the box, trimmed and with any trailing "/" removed, ends in
an invite code after its last "/" (or is one), and pressing it MUST open that code's invite page at
`/CommunityTools/Invite/{code}`. When the player leaves the box with anything else in it, it MUST say that this isn't
an invite link and what one ends in.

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
An invite page for a working code MUST open with the viewer at one end of a line and the tool at the other, and on the
line what would go over it: "scores, plates, profile", or "scores and PIUGame session" for a tool in PIUGame session
mode. It MUST show the tool's name, "invited you to connect", its description or "Its maker hasn't said what it
does.", "In the directory" for a Public tool or "Not in the directory" for any other, "by {maker}" and "{n} players",
or "1 player", the players the tool may read (see SHARE-001) other than its maker, shown for a listing-only tool too.
It MUST add a "Visit site" link when the tool has a site and "Its source code" when it has a source link, each opening
in a new tab. "invited you to connect" stands there only while the page offers to connect. While the page says that
the tool can't connect players yet, it shows no words on the line, no description and no links.

#### Scenario: a private tool's invite
- **GIVEN** Step Planner is Private, is made by PlayerEight and reads three players besides its maker
- **WHEN** a visitor opens its invite page
- **THEN** the page reads "Not in the directory", "by PlayerEight" and "3 players"
- **AND** its description is shown, though nobody has approved it

### Requirement: TOOLDIR-016 What an invite page offers
An invite page for a working code MUST offer what the first line of the table that fits says. A viewer counts as
connected when the tool can read them (see SHARE-007), as its maker is from the moment it is registered (see
SHARE-004). Once the viewer is connected, "See who reads your scores" MUST lead to `/CommunityTools`.

| The viewer and the tool | The page shows |
|---|---|
| connected on this page just now | "{tool} can now read your scores" and "You can end it any time on Community Tools." |
| connected before | "{tool} already reads your scores" and why: "It's your own tool.", "It does because you share with all tools. This link changed nothing." or "You connected it on {date}. This link changed nothing." |
| connected, to a tool in PIUGame session mode | in place of the second sentence of either, "It also gets your PIUGame session at every import, until you disconnect it on Community Tools." |
| the tool may not take players (see SHARE-003) | "{tool} can't connect players yet", then the reason, which begins "Its maker still has to link a Discord account" and says that nothing has been shared and that the link works as soon as they have, and a "Browse tools" link; no sign-in button and no connect button |
| any other viewer | a box saying what the tool gets: "This tool asks for your PIUGame session" and "That is control of your PIUGame account, not just your scores. You'll see the full warning before anything is shared." for a tool in PIUGame session mode, otherwise "What it will be able to read" and "Your scores, your plates and your player profile, on every mix you've played. It cannot record scores, change anything, or act as you."; then the line below for that viewer |
| ...not signed in | "Sign in to continue", which comes back to this invite page after signing in (see SIGNIN-008), with "You'll come back here after signing in. Nothing is shared until you press Connect." |
| ...signed in | "Connect {tool}" (see TOOLDIR-009), and "No thanks", a link to `/CommunityTools` |

#### Scenario: a player already connected to a tool that can no longer take players
- **GIVEN** PlayerSix connected directly to Step Planner, whose maker has since unlinked their Discord account
- **WHEN** PlayerSix opens Step Planner's invite page
- **THEN** the page says "Step Planner already reads your scores"
- **AND** it does not say "Step Planner can't connect players yet"
#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor who is not signed in, and a tool whose maker has Discord linked
- **WHEN** they open the tool's invite page
- **THEN** a "Sign in to continue" button is shown in place of "Connect"

### Requirement: TOOLDIR-017 A private profile is told a direct connection still works
An invite page that offers "Connect {tool}" to a signed-in player whose profile is private MUST add "Your profile is
private, and it stays so. This connects one tool directly, and no other tool gains access.", and MUST NOT show it to a
public profile or to a player already connected.

#### Scenario: a private player opens an invite
- **GIVEN** PlayerSeven's profile is private and they are not connected to Step Planner
- **WHEN** they open Step Planner's invite page
- **THEN** the page says "Your profile is private, and it stays so."

### Requirement: TOOLDIR-018 The switch for all tools stands beside what it does
For a player whose profile is public, or who shares with all tools though it is private, the directory MUST carry the
switch "Share with all tools", which is the Account page's own (see SHARE-002), saved at once, with under it the words
the table gives and a help mark that says which tools it reaches. When it is turned off, every tool that just lost the
player's scores MUST keep its row, under "Until you turned sharing off", with "Connect" beside it, until the player
leaves the page. For any other private profile a lock MUST stand in the switch's place, saying that nothing goes out
to all tools, that tools can still be connected one by one, and that a public profile turns it on, with a link to
`/Account`. Pressed while the page has lost its connection, the switch MUST stay as it is (see LIB-014).

| The switch | The words under it |
|---|---|
| on, and tools read the player through it | "{n} tools read your scores through this one switch. A public profile turns it on." |
| on, and none does | "No tool reads your scores through this now, but the next new one will." |
| off | "Off: only tools you connect yourself can read your scores." |

#### Scenario: keeping just one
- **GIVEN** PlayerFive has just turned "Share with all tools" off, which had let Step Planner and Combo Coach read them
- **WHEN** they connect Step Planner from its row
- **THEN** Step Planner reads PlayerFive
- **AND** Combo Coach does not

### Requirement: TOOLDIR-019 Connect on a row asks on the spot
For a tool that is not in PIUGame session mode, "Connect" on a directory row MUST ask where it was pressed, "Let
{tool} read your scores?", with "Scores, plates and profile, on every mix. It can't change anything, and you can end
it any time." and the answers "Connect" and "Not now". Only "Connect" MUST connect the player (see TOOLDIR-010).

#### Scenario: not now
- **GIVEN** PlayerSix pressed "Connect" beside Step Planner and the row asks "Let Step Planner read your scores?"
- **WHEN** they press "Not now"
- **THEN** nothing is shared
- **AND** the row offers "Connect" again
