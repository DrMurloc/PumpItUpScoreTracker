---
prefix: RIVAL
claims:
  routes: [/Rivals, /Rivals/Invite/{Code}]
---
# Rivals - the players you measure yourself against, blocks and invite codes

## Purpose

A rival is a player you pick out to measure yourself against: a PIU Scores player, or a board tag taken straight off
the official boards. A signed-in player keeps their rivals on `/Rivals`, adds and removes them there, sees who rivals
them and can remove or block those players, and - while their own profile is private - hands out an invite code that
lets someone add them. Rivals feed other features: the chart leaderboard's Rivals board, the rivals feed of big wins,
the player page's `Rival` tag, the row marks (see VISIBLE-005) and the peer sources a player picks (see PEERS-003);
those features state their own rules, and this spec states which scores of a player's rivals they read. Board tags,
and what the boards hold for them, come from PIU Scores' copy of the official PIU site's weekly boards (see
SWEEP-011); the official site's own behavior is not described here.

## Requirements

### Requirement: RIVAL-001 `/Rivals` is a signed-in player's own page
`/Rivals` MUST show a visitor who is not signed in only "Sign in to track rivals.". For a signed-in player it MUST show
the heading "Rivals", "{n} rivals" with the number of rivals they hold, and two tabs, "Your rivals" (their rivals, the
"Add a rival" card and their invite code) and "Rivals of you" (the players who rival them, and the players they have
blocked). The page MUST read the mix in view (see CURMIX-007) for the board tags it resolves, the tags it searches and
the feed it shows.

#### Scenario: a visitor
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `/Rivals`
- **THEN** the page reads "Sign in to track rivals."
- **AND** shows no tabs

#### Scenario: the count
- **GIVEN** PlayerOne holds four rivals, one of them a board tag
- **WHEN** PlayerOne opens `/Rivals`
- **THEN** the page reads "4 rivals"

### Requirement: RIVAL-002 A rival is a PIU Scores player or a board tag, held once
A player's rival MUST be either one PIU Scores player or one board tag, never both; a player MUST hold any one player
or tag as a rival at most once, the tag matched in any letter case, and an add the rules for adding allow (see
RIVAL-007) of one they already hold MUST keep that one rival and report the add as done. The number of rivals a player
holds MUST NOT be capped. Adding a rival MUST NOT send the player added any notice; they find it in "Rivals of you"
(see RIVAL-008). A board-only rival is a board tag with no PIU Scores account behind it, the rival the page marks
"Board only".

#### Scenario: adding twice
- **GIVEN** PlayerTwo's profile is public, and PlayerOne already holds PlayerTwo as a rival
- **WHEN** PlayerOne picks PlayerTwo in "Search players…" again
- **THEN** the page says "PlayerTwo added as a rival."
- **AND** PlayerOne holds a single rival on PlayerTwo

### Requirement: RIVAL-003 Your rivals, newest first
"Your rivals" MUST list the player's rivals newest added first, each row as the table says, with a "Compare" button and
a remove button. A rival whose PIU Scores account has been removed (see PURGE-008) MUST NOT be listed. With no rivals
it MUST read "No rivals yet" and "Pick players you want to measure yourself against — from piuscores, or straight off
the official boards. Their big wins land in your feed.".

| The rival is | Its row shows |
|---|---|
| a PIU Scores player | their name and avatar, and "Added {date}" |
| a board-only rival on the boards of the mix in view's latest sealed week (see SWEEP-011) | the tag as the boards spell it, its board avatar or the default one, "Board only" and "Official board data only" |
| a board-only rival known on the mix in view's boards (see OPLAYER-003), but not on its latest sealed week | the same, and "No longer on the boards" |
| a board-only rival the mix in view's boards have never known, as every board-only rival is on a mix with no official boards | the tag as stored, the default avatar, "Board only", "No longer on the boards" and "Official board data only" |

#### Scenario: a tag that left the boards
- **GIVEN** PlayerOne holds the board tag BOARDTEN#1234 as a board-only rival, and the mix in view's latest sealed week does not hold it
- **WHEN** PlayerOne opens "Your rivals"
- **THEN** BOARDTEN#1234's row shows "Board only" and "No longer on the boards"

#### Scenario: the date a rival was added
- **GIVEN** PlayerOne added PlayerThree as a rival on 3 Nov 2026
- **WHEN** PlayerOne opens "Your rivals" in English
- **THEN** PlayerThree's row reads "Added 3 Nov 2026"

### Requirement: RIVAL-004 Compare opens the rival's page
"Compare" on a PIU Scores rival MUST open `/Player/{id}` for that player, and on a board-only rival MUST open
`/OfficialLeaderboards/Players` for that tag.

#### Scenario: a board tag
- **GIVEN** PlayerOne holds the board tag BOARDTEN#1234 as a board-only rival
- **WHEN** PlayerOne presses "Compare" on its row
- **THEN** the official Players page opens on BOARDTEN#1234

### Requirement: RIVAL-005 A rival is removed by either end
A rival MUST be removable only by the player who holds it, from "Your rivals", or by the PIU Scores player it points
at, from "Rivals of you"; either removal MUST say "Rival removed." and MUST NOT tell the other player. A removed rival
MUST be addable again under the rules for adding (see RIVAL-007).

#### Scenario: removing someone who rivals you
- **GIVEN** PlayerTwo holds PlayerOne as a rival
- **WHEN** PlayerOne presses "Remove" on PlayerTwo's row in "Rivals of you"
- **THEN** PlayerTwo no longer holds PlayerOne as a rival

### Requirement: RIVAL-006 Add a rival searches players and board tags separately
The "Add a rival" card MUST offer two search fields, and picking a row in either MUST add it as a rival under the rules
for adding (see RIVAL-007), saying "{name} added as a rival." when it is added and "That player isn't available to add
as a rival." when it is refused. A blank field MUST list nothing.

| Field | Its caption | What it lists |
|---|---|---|
| "Search players…" | "Public players and your community members." | up to 20 PIU Scores players the searcher may see (see VISIBLE-002), matched the way site search matches a player (see SEARCH-007), never the searcher |
| "Search board tags…" | "Tags on the current boards. Departed tags aren't listed." | up to 20 board tags of the mix in view, found the way every board player search finds them (see OPLAYER-004) |

#### Scenario: a departed tag
- **GIVEN** the board tag BOARDTEN#1234 is not on the Phoenix 2 boards of the latest sealed week, and PlayerOne's mix in view is Phoenix 2
- **WHEN** PlayerOne types "boardten" in "Search board tags…"
- **THEN** BOARDTEN#1234 is not listed

### Requirement: RIVAL-007 Who may be added as a rival
An add of a PIU Scores player MUST be decided by the first row of the table that matches, and every refusal MUST say
the same "That player isn't available to add as a rival.", whichever row refused it. A shared community here is a
user-created community both belong to, never World or a place (see PLACE-001), and never one either is banned from. An
add of a board tag MUST be refused when the tag is known on neither Phoenix's nor Phoenix 2's official boards (see
OPLAYER-003).

| The player to add | The add |
|---|---|
| is the player adding | refused |
| has blocked the player adding, or is blocked by them | refused |
| is public | made |
| is private and shares a community with the player adding | made |
| is private, and the player adding redeemed their invite code (see RIVAL-015) | made |
| is private otherwise | refused |

#### Scenario: a private stranger
- **GIVEN** PlayerFour's profile is private and PlayerFour shares no community with PlayerOne
- **WHEN** PlayerOne's add of PlayerFour reaches PIU Scores
- **THEN** the page says "That player isn't available to add as a rival."
- **AND** PlayerOne holds no rival on PlayerFour

#### Scenario: a private member of the same community
- **GIVEN** PlayerFour's profile is private and both PlayerFour and PlayerOne are members of Example Crew
- **WHEN** PlayerOne picks PlayerFour in "Search players…"
- **THEN** PlayerOne holds PlayerFour as a rival

#### Scenario: an unknown tag
- **GIVEN** no weekly import of the Phoenix or the Phoenix 2 official boards has ever listed the tag NOBODY#0000
- **WHEN** PlayerOne's add of NOBODY#0000 reaches PIU Scores
- **THEN** it is refused with "That player isn't available to add as a rival."

### Requirement: RIVAL-008 Rivals of you lists everyone who rivals you
"Rivals of you" MUST list every PIU Scores player who holds the signed-in player as a rival, private players included,
newest added first, under the line "They can see your scores on their rivals surfaces. Removing someone lets them add
you again; blocking doesn't.", each row as the table says, with "Remove" and "Block" on every row. A player whose
account has been removed MUST NOT be listed. With nobody it MUST read "Nobody rivals you yet" and "When somebody adds
you, they show up here.".

| The player who rivals you | Their row |
|---|---|
| any | their name and avatar, and "Added you {date}" |
| also one of your rivals | "Added you {date} · you rival them too" instead |
| private | the "Private" tag |
| shares a community with you (as RIVAL-007 counts one) | the "Crew" tag, and the row marked green |

#### Scenario: a mutual rival
- **GIVEN** PlayerTwo added PlayerOne as a rival on 5 Nov 2026, and PlayerOne holds PlayerTwo as a rival
- **WHEN** PlayerOne opens "Rivals of you" in English
- **THEN** PlayerTwo's row reads "Added you 5 Nov 2026 · you rival them too"

### Requirement: RIVAL-009 Add as rival is offered only where the add would be made
A row in "Rivals of you" MUST carry "Add as rival" only when the signed-in player does not already rival that player
and that player is public or shares a community with them; pressing it MUST add them under the rules for adding (see
RIVAL-007) and say "{name} added as a rival.". Being rivaled by a player MUST NOT itself let them be added.

#### Scenario: a private stranger who rivals you
- **GIVEN** PlayerFive's profile is private, PlayerFive holds PlayerOne as a rival, and they share no community
- **WHEN** PlayerOne opens "Rivals of you"
- **THEN** PlayerFive's row shows "Remove" and "Block" and no "Add as rival"

### Requirement: RIVAL-010 Blocking
"Block" on a row in "Rivals of you" MUST remove every rival edge between the two accounts, in either direction, MUST
refuse adding either account as a rival of the other (see RIVAL-007) for as long as the block stands, and MUST say
"Blocked. Neither of you can rival the other."; blocking a player already blocked MUST keep the first block and its
date. The blocked player MUST NOT be told. A player MUST NOT be able to block themselves. The players a player has blocked MUST be listed
newest first under "Blocked" in "Rivals of you", each with their name, avatar, "Blocked {date} · neither of you can
rival the other" and "Unblock".

#### Scenario: a block removes both directions
- **GIVEN** PlayerOne and PlayerTwo each hold the other as a rival
- **WHEN** PlayerOne blocks PlayerTwo
- **THEN** neither holds the other as a rival
- **AND** PlayerTwo is listed under "Blocked" on PlayerOne's "Rivals of you"

### Requirement: RIVAL-011 Unblocking lifts only your own block
"Unblock" MUST lift only the signed-in player's own block on that player; the rivals the block removed MUST NOT come
back, and an add between the two MUST still be refused while the other player's block on them stands.

#### Scenario: a block both ways
- **GIVEN** PlayerTwo's profile is public, PlayerTwo has blocked PlayerOne, and PlayerOne blocked PlayerTwo and has since unblocked them
- **WHEN** PlayerOne picks PlayerTwo in "Search players…"
- **THEN** the add is refused with "That player isn't available to add as a rival."

### Requirement: RIVAL-012 A rival survives going private
A rival edge MUST survive the target going private or leaving the shared community; the target can remove it from
the list of players who rival them (see RIVAL-005), or block (see RIVAL-010).

#### Scenario: going private
- **GIVEN** PlayerTwo holds PlayerOne as a rival, and PlayerOne's profile is public
- **WHEN** PlayerOne makes their profile private
- **THEN** PlayerTwo still holds PlayerOne as a rival
- **AND** PlayerTwo is still listed in PlayerOne's "Rivals of you"

### Requirement: RIVAL-013 A private player has one invite code
"Your rivals" MUST show the "Your invite code" card only while the signed-in player's profile is private, as their
sign-in carries it (see SIGNIN-012), with the code, "Your profile is private, so people can't find you in search.
Share this to let someone add you.", "Get a new code" and "A new code stops the old link working. People who already
added you stay — remove them from Rivals of you.". The card MUST show the code as text, not as a link; the code is the
`{Code}` of its invite page's address (see RIVAL-015). A player MUST hold at most one code, made the first time they
open `/Rivals` while private, and kept while they are public, so a player who goes private again sees the same code.

#### Scenario: a public player
- **GIVEN** PlayerOne's profile is public
- **WHEN** PlayerOne opens "Your rivals"
- **THEN** no "Your invite code" card is shown

### Requirement: RIVAL-014 Get a new code replaces the code, not the rivals
A private player's invite code MUST let whoever holds it add them as a rival, and MUST keep working for anyone who
holds it until the player recycles it. "Get a new code" MUST replace the player's code with a new one, show it, and
say "New code. The old link no longer works."; from then on the old code MUST NOT add anyone, and the rivals already
added with it MUST stay.

#### Scenario: an old code after a recycle
- **GIVEN** PlayerOne pressed "Get a new code" after PlayerTwo added PlayerOne with the old code
- **WHEN** PlayerThree opens the invite page for the old code
- **THEN** the page reads "This invite link isn't valid"
- **AND** PlayerTwo still holds PlayerOne as a rival

### Requirement: RIVAL-015 The invite page
`/Rivals/Invite/{Code}` MUST be open to anyone, signed in or not, and MUST show what the table says. "Add {name} as a
rival" MUST add the code's owner as the signed-in player's rival under the rules for adding (see RIVAL-007), say
"{name} added as a rival." and then show "They're already one of your rivals."; a refused add MUST say "That player
isn't available to add as a rival.", and a code replaced since the page opened MUST say "That invite code isn't valid:
It has expired or been replaced.".

| The code | The visitor | The page shows |
|---|---|---|
| belongs to no player, or has been replaced | anyone | "This invite link isn't valid" and "It may have been replaced by a newer one. Ask them for a fresh link." |
| is a player's current code | not signed in | the owner's name and avatar, "invites you to track them as a rival" and "Sign in to add them", which opens `/Login` with no return address (see SIGNIN-008) |
| is a player's current code | signed in, already holding the owner as a rival | the owner's name and avatar, "invites you to track them as a rival", "They're already one of your rivals." and "Go to Rivals" |
| is a player's current code | signed in otherwise | the owner's name and avatar, "invites you to track them as a rival" and "Add {name} as a rival" |

#### Scenario: redeeming a private player's code
- **GIVEN** PlayerOne's profile is private, PlayerOne shares no community with PlayerTwo, and PlayerTwo opens the invite page for PlayerOne's current code
- **WHEN** PlayerTwo presses "Add PlayerOne as a rival"
- **THEN** the page says "PlayerOne added as a rival."
- **AND** PlayerTwo holds PlayerOne as a rival

#### Scenario: a blocked visitor
- **GIVEN** PlayerOne has blocked PlayerTwo, and PlayerTwo opens the invite page for PlayerOne's current code
- **WHEN** PlayerTwo presses "Add PlayerOne as a rival"
- **THEN** the page says "That player isn't available to add as a rival."

### Requirement: RIVAL-016 A board tag rival follows its tag's rename
When a merge of a renamed board tag is announced (see RENAME-010), every rival held on the old tag, on whichever mix's
boards the merge was made, MUST move to the new tag, and a player who already held the new tag as a rival MUST keep
that one rival and lose the one on the old tag.

#### Scenario: a rename
- **GIVEN** PlayerOne holds the board tag OLDNAME#1111 as a rival
- **WHEN** a merge of OLDNAME#1111 onto NEWNAME#1111 is announced
- **THEN** PlayerOne holds NEWNAME#1111 as a rival, and not OLDNAME#1111

### Requirement: RIVAL-017 Rivals' scores on a chart
A feature that reads a player's rivals' scores on a chart MUST read, for each of the player's rivals on the mix, what
the table says, and rank them by score from highest. On a mix scored the Phoenix way, the read MUST carry the date
the mix's latest sealed week of the official boards was sealed (see SWEEP-011), when the mix has one, whenever the
player holds a board-only rival, whether or not any board-only rival has a score on the chart, and no date when they
hold none. A visitor who is not signed in MUST get no rivals' scores.

| The rival | On a mix scored the Phoenix way | On an older mix |
|---|---|---|
| a PIU Scores player | their best on the chart when it has a score and was not broken, its plate with it | their best on the chart when it carries a letter grade, with that grade, a broken best included and marked broken, its score 0 when they recorded none |
| a board-only rival | its score on the chart's official board in the latest sealed week, official rows only, never a supplemented one | nothing |

#### Scenario: a broken best
- **GIVEN** PlayerOne's rival PlayerTwo holds a broken 880,000 as their best on Conflict S20 on Phoenix
- **WHEN** a feature reads PlayerOne's rivals' scores on Conflict S20
- **THEN** PlayerTwo has no score on it

#### Scenario: a board tag among them
- **GIVEN** PlayerOne's board-only rival BOARDTEN#1234 holds 990,000 on the Conflict S20 board in the week sealed on 14 Nov, and PlayerOne's rival PlayerTwo's best on it is 950,000
- **WHEN** a feature reads PlayerOne's rivals' scores on Conflict S20 on Phoenix
- **THEN** BOARDTEN#1234's 990,000 ranks above PlayerTwo's 950,000
- **AND** the read carries the date 14 Nov

#### Scenario: a board-only rival with no score on the chart
- **GIVEN** PlayerOne's only board-only rival BOARDTEN#1234 has no row on the Conflict S20 board in the week sealed on 14 Nov
- **WHEN** a feature reads PlayerOne's rivals' scores on Conflict S20 on Phoenix
- **THEN** BOARDTEN#1234 has no score on it
- **AND** the read still carries the date 14 Nov

### Requirement: RIVAL-018 What your rivals are up to
While the signed-in player holds at least one rival, `/Rivals` MUST lead with "What your rivals are up to": the big
wins of the 30 newest batches in their rivals feed on the mix in view (see BIGWIN-010, BIGWIN-011), one row per
batch, with the note "Green marks a rival who's also in one of your communities." under them. A row MUST show its
winner's avatar and name - the name, when the winner's profile is public, as a link to their Sessions page, opened on
the batch's session when it carries one, and as plain text otherwise - say how long ago its batch was, and show its
big wins, a big win on a chart opening that chart's details and a first pass in a folder reading as COMPWID-014 says.
A row MUST be marked green when its winner is listed in the player's "Rivals of you" with the "Crew" tag (see
RIVAL-008). With rivals and no big wins it MUST read "No wins from your rivals yet" and "Rare PGs, big titles and top
scores from the piuscores players you rival show up here. Board-only rivals don't post wins.". A player with no rivals
MUST see no feed.

#### Scenario: no rivals
- **GIVEN** PlayerOne holds no rivals
- **WHEN** PlayerOne opens `/Rivals`
- **THEN** "What your rivals are up to" is not shown

### Requirement: RIVAL-019 A deleted account leaves the rival lists
When an account is purged (see PURGE-004), every rival it held, every rival held on it, every block it made or that
was made against it, and its invite code MUST be deleted. A merge MUST leave the rivals, blocks and invite code of the
account not kept with that account (see MERGE-010).

#### Scenario: a purged rival
- **GIVEN** PlayerOne holds PlayerSix as a rival, and PlayerSix holds PlayerOne as a rival
- **WHEN** PlayerSix's account is purged
- **THEN** PlayerSix is no longer in PlayerOne's "Your rivals"
- **AND** PlayerSix is no longer in PlayerOne's "Rivals of you"
