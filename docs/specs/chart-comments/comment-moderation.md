---
prefix: CMOD
claims:
  routes: [/Admin/Comments]
---
# Comment moderation - reports, removal, mutes and Reported comments

## Purpose

Communities moderate their own comments, the maintainer moderates public ones, and the worst reports reach the
maintainer from inside a community as well. A signed-in player reports someone else's comment with one of six
reasons, and the reason alone decides who sees the report. A community's moderators - its creator and every admin
holding "Moderate comments (remove/mute)" (see MEMBERS-003) - work their reports in the Reported comments section of
the community's Members page, remove comments from the comment's shield, and mute members so they keep reading but
stop writing there. The maintainer works every report that reaches them on `/Admin/Comments`, removes any comment
anywhere, and locks an account from a report instead of muting it. Reports and the shield live in a chart's Comments
tab, which is offered as DETAILS-008 and DETAILS-009 say; the Reported comments page and section do not depend on that
switch. How a removed comment then reads in its thread is COMMENT-017's, which comment chips a player has is
COMMENT-002's, and what the content lock does is ACCOUNT-017's.

## Requirements

### Requirement: CMOD-001 A signed-in player reports someone else's comment with one of six reasons
A signed-in player MUST find "Report" in the `⋯` menu ("More") of every comment and reply that is not theirs and is
still standing, and nowhere else: never on their own comment, a personal note (see NOTE-005), a deleted comment's stub,
the step chart's panel, or for a visitor who has not signed in. "Report" MUST open, in place under the comment, "Why are
you reporting this?" with the six reasons below as one choice, in that order, "Cancel", and "Report", which stays off
until a reason is picked. Sending it MUST say "Thanks — a moderator will take a look." and leave the thread exactly as
it was, and the page MUST NOT say who the report reaches. A report MUST record the reporter, the reason, the time and,
when the reporter was reading a translation, the language of that translation; a reporter who flipped to Show original
(see CXLATE-008) was reading the original.

| Reason, as the panel names it |
|---|
| "Spam or advertising" |
| "Off topic" |
| "Wrong information" |
| "Hate or discrimination" |
| "Threats or harassment" |
| "I just want attention. Hi." |

#### Scenario: reporting a reply
- **GIVEN** PlayerOne is signed in and reads PlayerTwo's reply on a public thread
- **WHEN** they pick "Off topic" and press "Report"
- **THEN** the page says "Thanks — a moderator will take a look."
- **AND** the reply still shows as it did

### Requirement: CMOD-002 The reason decides who sees a report
A report MUST reach the moderators the table gives for its reason and the comment's audience, and no one else. A
community's moderators MUST NOT see a report filed with "I just want attention. Hi.", wherever the comment lives.

| The comment | Reason | Reaches |
|---|---|---|
| a public comment | any | the maintainer |
| a community comment | "Spam or advertising", "Off topic" or "Wrong information" | the community's moderators |
| a community comment | "Hate or discrimination" or "Threats or harassment" | the community's moderators and the maintainer |
| a community comment | "I just want attention. Hi." | the maintainer |

#### Scenario: a threat inside a community
- **GIVEN** PlayerThree posted in Step Club
- **WHEN** PlayerFour reports it with "Threats or harassment"
- **THEN** the report shows in Step Club's Reported comments section
- **AND** on `/Admin/Comments`

### Requirement: CMOD-003 One open report per reporter per comment
A player MUST hold at most one open report on a comment: reporting it again while their report is open MUST change
nothing and still say "Thanks — a moderator will take a look.", and the first report's reason MUST stand. A report
MUST count as open until the comment is removed or the report is dismissed on each side it reaches - the community's
moderators, the maintainer (see CMOD-002, CMOD-007); from then on the player MUST be able to report the comment anew.
A report on a comment deleted or removed since the thread was read MUST be refused as CMOD-017 says.

#### Scenario: reporting again after the community dismissed it
- **GIVEN** PlayerFive reported PlayerSix's Step Club comment as "Off topic", and Step Club's creator dismissed it
- **WHEN** PlayerFive reports the comment as "Spam or advertising"
- **THEN** a new report, for "Spam or advertising", shows in Step Club's Reported comments section

#### Scenario: an escalated report stays open until the maintainer acts
- **GIVEN** PlayerFive reported PlayerSix's Step Club comment as "Hate or discrimination", and Step Club's creator dismissed it
- **WHEN** PlayerFive reports the comment again before the maintainer has acted
- **THEN** nothing changes, and the first report still shows on `/Admin/Comments`

### Requirement: CMOD-004 Who may remove a comment
Removing someone else's comment or reply MUST be allowed only as the table says, and refused otherwise with "You cannot
remove that comment.". A personal note MUST NOT be removed by anyone, the maintainer included (see NOTE-005). A
community comment's author who has left the community MUST be moderated as a member.

| The remover | A public comment | A community comment by a member or banned player | by an admin | by the creator |
|---|---|---|---|---|
| the maintainer | yes | yes | yes | yes |
| the community's creator | no | yes | yes | no |
| an admin holding "Moderate comments (remove/mute)" | no | yes | no | no |
| an admin without it, a member, or anyone outside the community | no | no | no | no |

#### Scenario: a member made an admin while the thread was open
- **GIVEN** PlayerSeven, an admin of Step Club holding "Moderate comments (remove/mute)", opened a thread while PlayerEight was a member, and PlayerEight has since been made an admin
- **WHEN** PlayerSeven removes PlayerEight's comment from its shield
- **THEN** the tab says "You cannot remove that comment."
- **AND** the comment still stands

### Requirement: CMOD-005 The shield offers Remove, asked first
A standing comment or reply MUST carry the "Moderate" shield exactly when CMOD-004 lets the viewer remove it and the
viewer is not its author - a personal note never carries one - and the shield MUST hold one choice, "Remove comment";
a moderator MUST NOT be offered a way to change someone else's words. "Remove comment" MUST first ask, in place under
the comment, "Remove this comment?" with "It stops showing, and the thread keeps its shape. The author is not told.",
"Cancel" and "Remove", and MUST send nothing until "Remove" is pressed. A removal MUST reload the thread.

#### Scenario: removing from the shield
- **GIVEN** PlayerNine created Step Club and reads PlayerTen's Step Club comment
- **WHEN** they choose "Remove comment" on its shield
- **THEN** the comment asks "Remove this comment?" and stays standing until they press "Remove"

### Requirement: CMOD-006 Removing a comment closes every report on it
A removal MUST take the comment down as removed by a moderator (see COMMENT-017), drop its translations (see
CXLATE-006), and close every open report on it for every moderator it reached, so it shows in neither the Reported
comments section nor `/Admin/Comments` from the next time each is read. The author MUST NOT be told. Removing a
comment already deleted or removed MUST leave it as it was.

#### Scenario: the maintainer removes an escalated comment
- **GIVEN** PlayerEleven's Step Club comment is reported as "Hate or discrimination"
- **WHEN** the maintainer presses "Remove" on its card on `/Admin/Comments`
- **THEN** the report is gone from `/Admin/Comments`
- **AND** from Step Club's Reported comments section

### Requirement: CMOD-007 Dismissing closes a report for one side only
"Dismiss" MUST leave the comment standing and close the report only where it was pressed: a community's moderator
dismissing it MUST leave it open for the maintainer, and the maintainer dismissing it MUST leave it open for the
community. A report MUST be dismissed only by those the table names, and dismissing one already closed on that side MUST
change nothing and not be refused. Being the maintainer MUST NOT let anyone dismiss a report in a community's section.

| Where "Dismiss" is pressed | Who may press it |
|---|---|
| a community's Reported comments section | a moderator who could remove the comment (see CMOD-004) |
| `/Admin/Comments` | the maintainer |

#### Scenario: the community dismisses a hate report
- **GIVEN** PlayerTwelve's Step Club comment is reported as "Hate or discrimination"
- **WHEN** Step Club's creator presses "Dismiss" on it
- **THEN** it leaves Step Club's Reported comments section
- **AND** it still shows on `/Admin/Comments`

### Requirement: CMOD-008 A community's Reported comments section
A community's Members page MUST show "Reported comments" to its moderators (see MEMBERS-016) only while it holds at
least one open report for the viewer, listing oldest report first every open report on a standing comment in that
community that the viewer could remove (see CMOD-004) and that reaches the community (see CMOD-002). A report on a
fellow admin's comment MUST show only to the creator, and one on the creator's comment MUST show to no one there. Each
row MUST read as the table says. After a dismissal the section MUST reload.

| Part of a row | What it shows |
|---|---|
| the chart | its difficulty bubble and song name on the mix in view, or "From another mix" when the chart is not on it |
| who | the comment's author in bold, then "— reported by {reporter}"; "a deleted user" for an account that is gone |
| the reason | the reason's name, as CMOD-001 lists it |
| "Dismiss" | closes the report for the community (see CMOD-007) |
| "Open" | only when the chart is on the mix in view: opens the chart's Comments tab in the community, on that comment (see DETAILS-010) |

#### Scenario: a report waiting for the creator
- **GIVEN** PlayerThirteen is an admin of Step Club holding "Moderate comments (remove/mute)", and the only open report in Step Club is on admin PlayerFourteen's comment
- **WHEN** PlayerThirteen opens Step Club's Members page
- **THEN** no Reported comments section is shown

### Requirement: CMOD-009 The maintainer's Reported comments page
`/Admin/Comments`, titled "Reported comments" with a breadcrumb back to `/Admin`, MUST be the maintainer's alone (see
NAV-017) and MUST list every open report that reaches the maintainer (see CMOD-002) on a standing comment, oldest
first, under "Reports", followed by the reports filed with "I just want attention. Hi." under "Just saying hi", which
reads "Reported as just wanting attention. Nothing to moderate unless you decide otherwise."; a heading with nothing
under it MUST NOT show. With no open report the page MUST say "Nothing on your desk.". After "Remove" or "Dismiss" the
page MUST reload.

#### Scenario: only hellos
- **GIVEN** the only open report reaching the maintainer was filed with "I just want attention. Hi."
- **WHEN** the maintainer opens `/Admin/Comments`
- **THEN** the page shows "Just saying hi" with that report, and no "Reports" heading

### Requirement: CMOD-010 A card on the Reported comments page
Each report on `/Admin/Comments` MUST be a card showing what the table gives, the reported comment's words on the card
itself.

| Part of a card | What it shows |
|---|---|
| the chart | its difficulty bubble and song name on the mix in view, or "From another mix" |
| the reason | the reason's name, as CMOD-001 lists it |
| where | "Public" for a public comment, the community's name for a community comment, "A deleted community" when the name can no longer be read |
| who | the comment's author in bold, then "— reported by {reporter}"; "a deleted user" for an account that is gone |
| the words | the comment as it now reads, its links as CLINK-007 says for this page |
| what the reporter saw | only when the reporter was reading a translation and the comment still holds one in that language: "What the reporter saw ({0})" with that translation's locale code, and the translation as it now reads, under the words |
| "Remove" | removes the comment at once, with no question first (see CMOD-006) |
| "Dismiss" | closes the report for the maintainer (see CMOD-007) |
| "Lock account" | locks the author's account (see CMOD-011) |
| "Open" | only when the chart is on the mix in view (see CMOD-012) |

#### Scenario: a report filed against a translation
- **GIVEN** PlayerFifteen reported PlayerSixteen's public comment while reading its es-ES translation
- **WHEN** the maintainer opens `/Admin/Comments`
- **THEN** the card shows the comment as written, and under it "What the reporter saw (es-ES)" with the es-ES translation

### Requirement: CMOD-011 Lock account from a report
"Lock account" on a card MUST lock the reported comment's author as ACCOUNT-017 says, renaming the account to its game
tag, and say "Account locked."; for an account with no game tag it MUST lock nothing and say "This account needs a
display name to lock — use the Admin page." (see ACCOUNT-016). Locking MUST leave the card and its report as they were,
and the page MUST offer no mute.

#### Scenario: an author with no game tag
- **GIVEN** PlayerSeventeen's account has no game tag and their public comment is reported
- **WHEN** the maintainer presses "Lock account" on its card
- **THEN** the page says "This account needs a display name to lock — use the Admin page."
- **AND** the account is not locked

### Requirement: CMOD-012 Open from the Reported comments page
"Open" on a card MUST open the chart's Comments tab on the reported comment, in its audience (see DETAILS-010); for a
community the maintainer is not a member of, the tab MUST add the read-only chip COMMENT-002 gives the maintainer.

#### Scenario: opening an escalated comment from outside the community
- **GIVEN** the maintainer is not a member of Step Club and a Step Club comment is reported as "Threats or harassment"
- **WHEN** they press "Open" on its card
- **THEN** the Comments tab opens on that comment under a "Step Club" chip, which reads "You can't post here right now." in place of the composer

### Requirement: CMOD-013 Who may mute whom
Muting a player in a community, and lifting that mute, MUST be allowed only as the table says and refused otherwise;
a player who holds no seat in the community MUST NOT be muted there, nor have a mute there lifted, and a moderator
MUST NOT mute themselves. Which of its players are muted MUST be readable by the community's moderators alone. The
Members page offers "Mute" and "Unmute" as MEMBERS-005 says, and says a refusal as MEMBERS-017 says.

| The moderator | A member | A banned player | An admin | The creator |
|---|---|---|---|---|
| the community's creator | yes | yes | yes | no |
| an admin holding "Moderate comments (remove/mute)" | yes | yes | no | no |
| an admin without it, a member, or anyone outside the community | no | no | no | no |
| the maintainer, unless one of the above | no | no | no | no |

#### Scenario: an admin tries to mute a fellow admin
- **GIVEN** PlayerEighteen and PlayerNineteen are admins of Step Club, PlayerEighteen holding "Moderate comments (remove/mute)"
- **WHEN** PlayerEighteen asks to mute PlayerNineteen
- **THEN** the mute is refused, and PlayerNineteen can still post in Step Club

### Requirement: CMOD-014 What a mute does
A muted player MUST keep their seat and their community chip (see COMMENT-002) and read the community's threads as
before, but every comment, reply and edit of theirs in that community MUST be refused with "You can't comment in this
community right now."; their composer there MUST read "You can't post here right now.", and the rows there MUST NOT
offer them "Reply", nor their own rows "Edit". They MUST still delete their own comments and vote others Helpful there,
their existing comments MUST stay, and their comments in public, in other communities and in their personal notes MUST
be untouched. A mute MUST last until it is lifted, through leaving and rejoining the community.

#### Scenario: a muted player in two communities
- **GIVEN** PlayerTwenty is muted in Step Club and is also a member of Bracket Night
- **WHEN** they open a chart's Comments tab on the Bracket Night chip
- **THEN** they can post there as before

#### Scenario: a mute outlasts leaving
- **GIVEN** PlayerTwentyOne was muted in Step Club, left it and joined it again
- **WHEN** they post a comment in Step Club
- **THEN** it is refused with "You can't comment in this community right now."

### Requirement: CMOD-015 Muting twice lands on one mute
A player MUST hold at most one mute in a community at a time. Muting a player who is already muted, or lifting the
mute of a player who is not, MUST change nothing and not be refused; of two mutes that arrive together, one MUST land
and the other fail as MEMBERS-017 says. Once a mute is lifted, the player MUST be able to be muted again.

#### Scenario: a second moderator mutes the same player
- **GIVEN** PlayerTwentyTwo is a member of Step Club, and the creator has just muted them
- **WHEN** an admin holding "Moderate comments (remove/mute)" mutes PlayerTwentyTwo from a page opened before the creator's mute
- **THEN** PlayerTwentyTwo holds one mute in Step Club
- **AND** the admin's page now offers "Unmute" on PlayerTwentyTwo

### Requirement: CMOD-016 What leaves the reports and the mutes
A report on a comment that is deleted, removed or gone with its community MUST show nowhere; what deleting a community
does to the reports on its comments and the mutes in it is COMMENT-021's, and what purging an account does to the
reports it filed, the reports on its comments and its mutes is PURGE-004's and PURGE-005's.

#### Scenario: the author deletes a reported comment
- **GIVEN** PlayerTwentyThree's public comment is reported
- **WHEN** PlayerTwentyThree deletes it
- **THEN** the report no longer shows on `/Admin/Comments`

### Requirement: CMOD-017 A refused report, removal or dismissal says why, in English
A refused report, removal or dismissal MUST change nothing, and the Comments tab, the Reported comments section or
`/Admin/Comments` MUST say what the table gives, in English in every locale.

| Refused because | The page says |
|---|---|
| the comment was deleted or removed since the page was read, on a report | "That comment is no longer there." |
| the remover may not remove it (see CMOD-004) | "You cannot remove that comment." |
| the dismisser may not dismiss it (see CMOD-007), or the report never reached the community | "That report is not on your desk." |
| the report is gone | "That report is no longer there." |

#### Scenario: reporting a comment removed since the thread was opened
- **GIVEN** PlayerTwentyFour has a thread open, and a moderator has since removed PlayerTwentyFive's comment in it
- **WHEN** PlayerTwentyFour reports that comment
- **THEN** the page says "That comment is no longer there."
