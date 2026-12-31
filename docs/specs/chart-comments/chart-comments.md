---
prefix: COMMENT
---
# Chart comments - public and community threads on a chart

## Purpose

Every chart has a conversation on the `Comments` tab of its details dialog. Anyone can read its Public thread
without signing in; a signed-in player also reads and writes in the communities they belong to, and keeps personal
notes there that only they can read (see NOTE-001). Players post, reply, edit, delete and vote a comment `Helpful`,
after agreeing once to the comment rules, and a player with a private profile confirms what a public comment will
show of them before their first one. This spec states which audiences a player may read and post to, how a thread is
ordered and shown, what a comment shows of its author, how a deleted comment shows, and what leaving or deleting a
community does to its comments. Who the tab is offered to is the chart details spec's (see DETAILS-008);
what a merge and the account purge do to a player's comments are MERGE-010's, PURGE-004's and PURGE-005's. Personal
notes, links in comments, reports and removal, comments on a second of the step chart and reading a comment in your
own language each have a spec of their own.

## Requirements

### Requirement: COMMENT-001 A chart's comments are the same on every mix
A chart's comments MUST be kept against the chart itself (see CATALOG-005), so its threads, replies, votes and notes
MUST read the same whichever mix the dialog shows it on.

#### Scenario: the same chart on two mixes
- **GIVEN** PlayerOne commented on Conflict S20, a chart on both Phoenix and Phoenix 2, while their mix in view was Phoenix
- **WHEN** PlayerTwo, whose mix in view is Phoenix 2, opens Conflict S20's `Comments` tab
- **THEN** PlayerOne's comment is in the Public thread

### Requirement: COMMENT-002 Which comment chips a player may read and post to
The `Comments` tab MUST offer each viewer the chips the table gives them, each chip both choosing what is read and
choosing where a new comment goes, and MUST offer no other. They MUST stand in a row, or in a list to pick from where
there are more than five or their names don't fit one. A community's comments MUST be readable by its members and, from
a report, by the maintainer. A chip a player may read but not post to MUST keep its thread readable and MUST show "You
can't post here right now." where the composer would be.

| Viewer | Chips offered | May post to |
|---|---|---|
| a visitor who is not signed in | none: the tab reads Public alone, with no chips | nothing |
| a signed-in player | `Public`, `Notes`, then each community they belong to other than World and the places | each chip |
| a player banned from a community | that community's chip is not offered | - |
| a player muted in a community (see CMOD-014) | that community's chip | every chip but that community's |
| a content-locked player (see ACCOUNT-017) | every chip | `Notes` alone |
| the maintainer opening a reported community comment of a community they are not in | that community's chip as well, named for the community | not that chip |

#### Scenario: a muted player
- **GIVEN** PlayerThree is a member of Step Club and is muted there
- **WHEN** they choose the Step Club chip
- **THEN** Step Club's thread reads as usual
- **AND** "You can't post here right now." shows where the composer would be

#### Scenario: World is not an audience
- **GIVEN** PlayerFour is public, so in World, and a member of no user-created community
- **WHEN** they open a chart's `Comments` tab
- **THEN** the chips are `Public` and `Notes`

### Requirement: COMMENT-003 The chips read Public, Notes, then communities by name
The chips MUST be listed `Public` first, `Notes` second, then the player's communities in name order, and a chip the
maintainer is given from a report (see COMMENT-002) last; `Public` and `Notes` MUST be in the page's language, a
community's name as it's written. The tab MUST open on `Public` unless the page that opened it names another audience
(see DETAILS-010).

#### Scenario: two communities
- **GIVEN** PlayerFive belongs to Zed Crew and Alpha Club
- **WHEN** they open a chart's `Comments` tab
- **THEN** the chips read `Public`, `Notes`, `Alpha Club`, `Zed Crew`
- **AND** `Public` is chosen

### Requirement: COMMENT-004 A visitor who is not signed in reads Public and does nothing else
A visitor who is not signed in MUST read the Public thread and MUST NOT be offered a composer, a reply, an edit, a
delete, a report or a vote; "Sign in to add a comment" MUST stand where the composer would be, and a vote count above
zero MUST show as an inert number. An empty thread MUST read as the table says.

| Thread | Empty, it reads |
|---|---|
| `Public` or a community, signed in | "Nothing here yet. Share what you know about this chart." |
| `Public`, not signed in | "Nothing here yet." |
| `Notes` | as NOTE-002 says |

#### Scenario: a visitor on a quiet chart
- **GIVEN** no one has commented on Bee D17
- **WHEN** a visitor who is not signed in opens its `Comments` tab
- **THEN** the tab reads "Nothing here yet."
- **AND** "Sign in to add a comment" shows where the composer would be

### Requirement: COMMENT-006 Top or Newest, and replies in the order they were written
A thread MUST list its comments in the order chosen under `Sort` - `Top` when the tab opens, by `Helpful` votes, most
first, then newest first; `Newest` newest first - and every comment's replies MUST follow it oldest first, whatever
the sort. `Sort` MUST be offered only when more than one comment starts a thread there, deleted ones counted, and
never on `Notes`, whose order is NOTE-004's; choosing `Notes` MUST switch the sort to `Newest`, which stays chosen
when the player goes back to `Public` or a community.

#### Scenario: Top
- **GIVEN** Public holds PlayerSix's comment with 4 votes from Monday, PlayerSeven's with 4 votes from Tuesday and PlayerEight's with 9 votes from the Sunday before
- **WHEN** a visitor reads the thread under `Top`
- **THEN** the comments read PlayerEight's, PlayerSeven's, PlayerSix's

### Requirement: COMMENT-007 Twenty comments at a time, replies never cut
A thread MUST show the first 20 comments that start it, each with all of its replies - a deleted comment that shows
nothing still counting toward the 20 - and "Show more comments" while more remain, each press showing 20 more. When the
dialog opens on one comment, from a report or from the step chart, the first 500 MUST be shown and that comment MUST be
tinted and brought into view, with the focus on it when it was opened from the step chart. A thread MUST be read when
the tab opens and again when a chip, the sort or "Show more comments" is chosen and after the reader's own post, reply,
edit, delete, vote or removal goes through, and MUST NOT change by itself in between.

#### Scenario: the twenty-first comment
- **GIVEN** Public holds 21 comments on a chart, the oldest with 12 replies
- **WHEN** a visitor reads the thread under `Newest`
- **THEN** 20 comments are shown and "Show more comments" is offered

#### Scenario: showing more
- **GIVEN** Public holds 21 comments on a chart, the oldest with 12 replies, and a visitor reads the first 20 under `Newest`
- **WHEN** they press "Show more comments"
- **THEN** the oldest comment shows with all 12 of its replies

### Requirement: COMMENT-008 The composer says where a comment goes and under whose name
Above the thread, a player who may post to the chip in view MUST find a composer reading "Add a comment…" on `Public`
or a community, with their own avatar beside it (see AVATAR-002); once the player is in it, it MUST say "Posting to
{chip} as {username}", MUST say "{n} left" in that place once 50 or fewer of its characters remain (see COMMENT-009),
MUST keep `Comment` off while it is empty or holds only spaces, and its `Cancel` MUST empty and close it. On `Notes`
the composer MUST read as NOTE-002 says.

#### Scenario: posting in a community
- **GIVEN** PlayerNine stands on the Step Club chip and has agreed to the comment rules
- **WHEN** they click into the composer
- **THEN** it says "Posting to Step Club as PlayerNine"

### Requirement: COMMENT-009 A comment holds at most 500 characters
A comment, a reply, a note and an edit of any of them MUST be kept as plain text in the form CLINK-001 gives, its links
tidied as CLINK-003 says, and MUST hold at least one and at most 500 characters in that form. Every composer - for a
comment, a reply, a note or an edit - MUST keep a longer text whole, a paste included, say "{n} over", and send nothing
until it fits.

#### Scenario: a long paste
- **GIVEN** PlayerTen has copied a 520-character description of a chart's drills
- **WHEN** they paste it into the composer
- **THEN** the composer holds all 520 characters and says "20 over"
- **AND** it can't be sent

### Requirement: COMMENT-010 The comment rules are agreed to once
A signed-in player who has not agreed to the current comment rules MUST, on `Public` or a community chip they may post
to, get the card "DrMurloc's Rules for Comments" in the composer's place when they press the composer or `Reply`, with
"I've read these, and I'll keep it fun." to tick, `Continue` off until it is ticked, and `Cancel`, which leads back to
what they pressed. Continuing MUST keep the agreement and put the composer in the card's place, in view and ready to
type in. A post or a reply sent without the agreement MUST be refused (see COMMENT-019). The card MUST NOT be asked
again until the rules are revised, and MUST NOT be asked on `Notes` (see NOTE-003).

#### Scenario: the first comment
- **GIVEN** PlayerEleven has never commented
- **WHEN** they press the composer on the Public chip
- **THEN** the rules card shows in its place
- **AND** `Continue` stays off until "I've read these, and I'll keep it fun." is ticked

#### Scenario: the first reply
- **GIVEN** PlayerEleven has never commented
- **WHEN** they press `Reply` on a public comment, tick what the rules card asks for and press `Continue`
- **THEN** the composer for the reply stands under that comment

### Requirement: COMMENT-011 A private profile confirms what a public comment shows
A player whose profile is private MUST, on the `Public` chip and until they have confirmed it once, find on the rules
card (see COMMENT-010) "My profile is private. I understand my username, avatar, and country will be visible on public
comments." to tick, with `Continue` off until it is ticked. A post or a reply sent there without it MUST be refused (see
COMMENT-019). A confirmation MUST be kept for good, even if the profile later turns public and private again; a public
profile and a community chip MUST NOT ask for it.

#### Scenario: a private player who already agreed to the rules
- **GIVEN** PlayerTwelve's profile is private and they agreed to the rules when they first posted in Step Club
- **WHEN** they press the composer on the Public chip
- **THEN** the card asks only for "My profile is private. I understand my username, avatar, and country will be visible on public comments."

### Requirement: COMMENT-012 What a comment shows of its author
A public or community comment MUST show its author's username as it now reads and the avatar they wear (see AVATAR-002),
whatever their profile's privacy, with when it was posted and "(edited)" once it has been edited (a personal note shows
neither name nor avatar, see NOTE-004). When it was posted MUST read as LIB-009 says.

#### Scenario: a private player's public comment
- **GIVEN** PlayerThirteen's profile is private and they posted on Public three hours ago
- **WHEN** a visitor who is not signed in reads the thread
- **THEN** the comment shows PlayerThirteen's username and avatar and "3h ago"

### Requirement: COMMENT-013 Replies are one level deep and stay in their thread
A player who may post to a comment's chip MUST be offered `Reply` under every standing comment that starts a thread
and under no reply; a reply MUST go to the comment that started the thread, MUST take that comment's audience, and
MUST be refused, as COMMENT-019 says, once that comment is deleted. A personal note takes no replies (see NOTE-005).

#### Scenario: a reply in a community
- **GIVEN** PlayerFourteen's comment in Step Club starts a thread
- **WHEN** PlayerFifteen replies to it
- **THEN** the reply is under PlayerFourteen's comment in Step Club's thread and in no other

### Requirement: COMMENT-014 One Helpful vote per player, never on your own
A signed-in player MUST be able to vote another player's standing comment or reply `Helpful` with its button and take
the vote back, holding at most one vote per comment, and MUST NOT vote on their own or on a deleted comment (a note: see
NOTE-005); a mute or a content lock MUST NOT stop a vote. A comment MUST show its count of votes once it has one, and
the player's own vote lit.

#### Scenario: voting twice
- **GIVEN** PlayerSixteen has voted PlayerSeventeen's comment `Helpful`, and it shows 3
- **WHEN** PlayerSixteen presses its `Helpful` again
- **THEN** the comment shows 2 and PlayerSixteen's vote is gone

### Requirement: COMMENT-015 Only the author edits, and the old words are kept
The author of a comment, a reply or a note MUST find `Edit` in its `⋯` menu while they may post to its chip, opening a
composer that holds their words as they stand with `Save` and `Cancel`; anyone else, a moderator included, MUST NOT be
offered or allowed an edit. A saved edit MUST replace the shown words, mark the comment "(edited)", keep the second it
points at, and keep the words it replaced as a revision no page shows.

#### Scenario: an edit
- **GIVEN** PlayerEighteen's comment reads "Hard at the end"
- **WHEN** they edit it to "Hard at the end, stamina check"
- **THEN** the comment reads "Hard at the end, stamina check" and is marked "(edited)"

### Requirement: COMMENT-016 The author may always delete their own words
The author of a comment, reply or note MUST find `Delete` in its `⋯` menu, which MUST first ask "Delete this
comment?" with "It stops showing. Anyone who replied keeps their reply.", `Cancel` and `Delete`, and send nothing
until `Delete` is pressed. Deleting MUST work under a mute or a content lock, and MUST NOT be offered on anyone else's
comment.

#### Scenario: deleting while muted
- **GIVEN** PlayerNineteen is muted in Step Club and wrote a comment there
- **WHEN** they press `Delete` on it and confirm
- **THEN** the comment stops showing

### Requirement: COMMENT-017 How a deleted comment shows
A deleted reply MUST show nothing, a deleted comment that starts a thread MUST show as the table says only while a reply
under it still shows, and a thread with nothing left showing MUST disappear. A deleted comment MUST show the outline of
a person where the avatar would be, and no author's name, no words, no votes and no actions.

| Deleted by | It reads |
|---|---|
| its author | "Deleted." |
| a moderator (see CMOD-004) | "Removed by a moderator" |
| the purge of its author's account (see PURGE-005) | "Comment from a deleted user" |

#### Scenario: a deleted comment somebody answered
- **GIVEN** PlayerTwenty's comment has PlayerOne's reply under it
- **WHEN** PlayerTwenty deletes the comment
- **THEN** the thread reads "Deleted." with PlayerOne's reply under it

#### Scenario: a deleted comment nobody answered
- **GIVEN** PlayerTwenty's comment has no replies
- **WHEN** PlayerTwenty deletes it
- **THEN** nothing of it shows in the thread

### Requirement: COMMENT-018 What each comment offers its reader
Each standing comment MUST offer its reader what the table gives them, a translated one also offering `Show original`
to every reader (see CXLATE-008), and a deleted comment nothing.

| Reader | Offered |
|---|---|
| a visitor who is not signed in | the vote count above zero, inert |
| a signed-in player, on another player's comment | its `Helpful` vote; `Reply` as COMMENT-013 says; `⋯` with `Report` (see CMOD-001) |
| the author | the vote count above zero, inert; `Reply` as COMMENT-013 says; `⋯` with `Edit` as COMMENT-015 says and `Delete` |
| a moderator of the comment, never on their own | also `Remove comment` in `⋯` (see CMOD-005) |

#### Scenario: another player's comment
- **GIVEN** PlayerTwo is signed in and reads PlayerThree's public comment
- **WHEN** they open its `⋯` menu
- **THEN** it offers `Report` and nothing else

### Requirement: COMMENT-019 A refused comment says why, in English
A post, reply, edit, delete or vote that is refused MUST change nothing, MUST say why as the table says, in English in
every locale, and MUST leave the thread as it was read; a refused post, reply or edit MUST leave its composer open, with
the words typed in it and the reason under them. One that fails otherwise MUST keep its words too and say "It didn’t
send. Your words are still here.", and a vote "That didn’t save."; any other failure MUST show as a failure inside the
live connection does (see PAGE-008).

| Refused because | It says |
|---|---|
| the comment was deleted or removed since the thread was read | "That comment is no longer there." |
| the player has since left the community, or been banned from it | "You are not a member of that community." |
| the player has since been muted in that community | "You can't comment in this community right now." |
| the player has yet to agree to the comment rules, or to confirm what a public comment shows (see COMMENT-010, COMMENT-011) | "Agree to the comment rules first." |
| the account is content-locked | as ACCOUNT-017 says |

#### Scenario: replying to a comment deleted meanwhile
- **GIVEN** PlayerFour opened a reply to PlayerFive's comment, and PlayerFive then deleted it
- **WHEN** PlayerFour sends the reply
- **THEN** the tab says "That comment is no longer there."
- **AND** no reply is kept

### Requirement: COMMENT-020 A player's comments stay in a community they leave
A player who leaves a community, or is banned from it, MUST keep their comments and replies in its threads under their
name, moderated there as a member (see CMOD-004), and MUST lose that community's chip, and with it reading and posting
there, until they belong to it again.

#### Scenario: leaving
- **GIVEN** PlayerSix posted in Step Club's thread on Bee D17
- **WHEN** PlayerSix leaves Step Club
- **THEN** Step Club's members still read PlayerSix's comment under PlayerSix's name
- **AND** PlayerSix is offered no Step Club chip

### Requirement: COMMENT-021 A deleted community's comments leave every thread
When a community is deleted (`CommunityDeletedEvent`, see MEMBERS-015), its comments and replies MUST be moved out of
every thread into a kept archive under the community's last name, which no page shows, and their votes, revisions,
reports and translations (see CXLATE-006), and the community's mutes, MUST be deleted. Receiving the event again MUST
change nothing more.

| `CommunityDeletedEvent` field | Used for |
|---|---|
| `CommunityId` | the community whose comments and mutes are settled |
| `CommunityName` | the name the archive keeps them under |

#### Scenario: a deleted club
- **GIVEN** Bracket Night's thread on Conflict S20 holds PlayerSeven's comment with two votes
- **WHEN** Bracket Night is deleted
- **THEN** PlayerSeven's comment is in no thread, and is kept in the archive under the name Bracket Night
- **AND** its two votes are gone
