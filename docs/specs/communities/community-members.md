---
prefix: MEMBERS
claims:
  routes: [/Community/Members]
  events: [CommunityDeletedEvent]
---
# Community members - roles, permissions, bans and the creator's settings

## Purpose

Every community a player creates has one creator, any number of admins and its members. `/Community/Members` is the
community's roster, and the place where its creator and admins run it: promoting and demoting admins and choosing what
each may do, banning and unbanning, handing the creator seat to someone else, creating and revoking invite links, and - for the
creator alone - the community's default admin permissions, its privacy, its notification language and deleting it.
Anyone the community lets read its member list can open the page; the controls appear by the viewer's role. Who may
read a community and how players join it belong to the communities spec (see CMTY-006, CMTY-007), the Discord title
roles to the Discord roles spec (see ROLES-010), and mutes and reported comments to the comment moderation spec (see CMOD-008,
CMOD-013).
Discord's own behavior is not described here. A
creator cannot schedule their account for deletion until each community they created is handed on or deleted (see
DELDATA-011), an account scheduled for deletion cannot be made a creator (see DELDATA-014), and a community outlives
the purge of any member's account (see PURGE-005).

## Requirements

### Requirement: MEMBERS-001 The Members page names its community in the address
`/Community/Members?CommunityName=<name>` MUST open the named community's page (see CBOARD-001) on its tab "Members",
which MUST show its roster with a search by name and, for a community players made and a viewer who is neither its
creator nor one of its admins, the line "The roster is visible to everyone; management controls appear based on your
role." At the end of the roster "Leave" MUST stand for a member who may leave (see CMTY-008, PLACE-005), and MUST ask
first. It MUST say "Community was not found." when the address names no community, names one that does not exist, or
names one the viewer may not read.

#### Scenario: an address without a community
- **GIVEN** a visitor opens the page with no `CommunityName`
- **WHEN** the page loads
- **THEN** it says "Community was not found."
- **AND** no roster is shown

### Requirement: MEMBERS-002 Four standings, one creator seat
Every player on a community's roster MUST hold exactly one standing, as the table says, and a community MUST have at
most one creator. A community with no creator - World and the places as the site makes them - MUST let no one change any
standing or setting in it.

| Standing | Shown as | Holds |
|---|---|---|
| Creator | "Creator" | every permission; the creator-only actions (see MEMBERS-010 to MEMBERS-013, MEMBERS-015) |
| Admin | "Admin" | the permissions granted to them (see MEMBERS-003) |
| Member | "Member" | no permission |
| Banned | "Banned" | no permission, and no membership (see MEMBERS-009) |

#### Scenario: a plain member's standing
- **GIVEN** PlayerOne is a member of Step Club and not an admin
- **WHEN** they open Step Club's Members page
- **THEN** their row carries no role
- **AND** no management control is shown to them

### Requirement: MEMBERS-003 Six permissions an admin can hold
An admin MUST hold any combination of the six permissions in the table, and nothing else, and each MUST let them do what
the table says. The creator MUST hold all six.

| Permission, as the page names it | What it lets an admin do |
|---|---|
| "Manage invite links" | create invite links and revoke any of the community's (see MEMBERS-014, MEMBERS-018) |
| "Promote other admins" | promote members, edit admins' permissions and demote admins (see MEMBERS-006 to MEMBERS-008) |
| "Manage users (ban/unban)" | ban and unban (see MEMBERS-009) |
| "Manage channel subscriptions" | offered as a switch; how a Discord channel subscribes to a community is the Discord feeds spec's (see FEEDS-005) |
| "Moderate comments (remove/mute)" | the Reported comments section and the Mute buttons (see MEMBERS-016), removing and muting as CMOD-004 and CMOD-013 allow |
| "Manage Discord roles" | the Discord section (see MEMBERS-016); what it configures is the Discord roles spec's (see ROLES-001, ROLES-004) |

#### Scenario: an admin with one permission
- **GIVEN** PlayerTwo is an admin of Step Club holding only "Manage users (ban/unban)"
- **WHEN** they open Step Club's Members page
- **THEN** a "Ban" button shows on each member's row
- **AND** no "Promote to Admin" button is shown

### Requirement: MEMBERS-004 The roster lists banned rows first, then the creator, admins and members
The roster MUST list the players the viewer may see on the community's member list (see CMTY-006), and banned players
only to a viewer who may unban them (see MEMBERS-005), each with their avatar and name, their role unless it is Member,
how long ago they played, and what they may do. For the first 30 days a member's row MUST say "Joined …" with how many
days ago, except on the viewer's own row, on a guest's and in a big region. Rows MUST be ordered Banned, then Creator,
then Admin, then Member, and on a place its guests last, marked "Guest", and by name within each. What they may do MUST
read "all permissions" for the creator, an admin's permissions by their page names joined with " · " in the order of
MEMBERS-003, and nothing for other members and banned players. A roster on which the viewer may see nobody MUST say
"Only members see who plays here."

#### Scenario: a mixed roster
- **GIVEN** Step Club's creator is PlayerThree, its admins are PlayerFour and PlayerFive, its members are PlayerSix, and PlayerSeven is banned
- **WHEN** PlayerThree opens Step Club's Members page
- **THEN** the rows read PlayerSeven, PlayerThree, PlayerFour, PlayerFive, PlayerSix
- **AND** PlayerSeven's role reads "Banned"

#### Scenario: a banned player to a plain member
- **GIVEN** PlayerSeven is banned from Step Club, and PlayerSix is a member who manages nothing
- **WHEN** PlayerSix opens Step Club's Members page
- **THEN** PlayerSeven is not on the roster

### Requirement: MEMBERS-005 Each row offers only what the viewer may do
A signed-in viewer MUST see on each roster row the buttons the table gives for their standing and permissions, a
viewer who holds no permission MUST see none, and the creator MUST also see "You are the Creator. Only
you can transfer the community, delete it, change its privacy, set default admin permissions, and set the notification
language." The server MUST refuse an action the rules of MEMBERS-006 to MEMBERS-010 refuse, whatever the page showed.

| Button | Shown to | On the rows of |
|---|---|---|
| "Promote to Admin" | a holder of "Promote other admins" | members |
| "Edit Permissions", "Demote" | a holder of "Promote other admins" | admins |
| "Make Creator" | the creator | members and admins |
| "Mute" or "Unmute" | the creator; an admin holding "Moderate comments (remove/mute)" | the creator: members and admins; such an admin: members; never the viewer's own row |
| "Ban" | a holder of "Manage users (ban/unban)" | members and admins, never the viewer's own row |
| "Unban" | a holder of "Manage users (ban/unban)" | banned players |

#### Scenario: an admin who may promote
- **GIVEN** PlayerEight is an admin of Step Club holding only "Promote other admins"
- **WHEN** they open Step Club's Members page
- **THEN** members' rows offer "Promote to Admin" and admins' rows offer "Edit Permissions" and "Demote"
- **AND** no row offers "Make Creator" or "Ban"

### Requirement: MEMBERS-006 Promote to Admin grants the community's default permissions
"Promote to Admin" MUST make a current member an admin holding the community's default admin permissions (see
MEMBERS-011), recording who promoted them. It MUST be refused unless the promoter holds "Promote other admins" and
every one of the default permissions, and unless the player promoted is a plain member.

#### Scenario: an admin promotes past their own permissions
- **GIVEN** Step Club's default admin permissions include "Manage users (ban/unban)", and PlayerNine is an admin holding only "Promote other admins" and "Manage invite links"
- **WHEN** PlayerNine presses "Promote to Admin" on PlayerTen's row
- **THEN** the page says "Could not promote this member."
- **AND** PlayerTen is still a member

### Requirement: MEMBERS-007 An admin's permissions are edited one switch at a time
"Edit Permissions" MUST open a dialog with the admin's name and one switch per permission of MEMBERS-003, set to what
they hold, with "Close" and "Save"; "Save" MUST replace the admin's permissions with the switches' set and record who
set them. It MUST be refused unless the editor holds "Promote other admins" and every permission in the new set, and
unless the player edited is an admin.

#### Scenario: the creator grants the Discord permission
- **GIVEN** PlayerEleven is an admin of Step Club holding "Manage invite links"
- **WHEN** the creator turns on "Manage Discord roles" in PlayerEleven's dialog and presses "Save"
- **THEN** PlayerEleven's permissions read "Manage invite links · Manage Discord roles"

### Requirement: MEMBERS-008 Demote returns an admin to member
"Demote" MUST make an admin a plain member holding no permission. The creator MUST be able to demote any admin; an
admin MUST be able to demote another only while holding "Promote other admins" and every permission that admin holds.
Demoting a player who is not an admin MUST be refused.

#### Scenario: an admin demotes an admin who holds more
- **GIVEN** PlayerTwelve is an admin holding "Promote other admins" alone, and PlayerThirteen is an admin holding "Promote other admins" and "Manage users (ban/unban)"
- **WHEN** PlayerTwelve presses "Demote" on PlayerThirteen's row
- **THEN** the page says "Could not demote this admin."
- **AND** PlayerThirteen is still an admin

### Requirement: MEMBERS-009 A ban takes the seat and keeps the player out
"Ban" MUST first ask "Ban {name} from {community}?", with "Ban" and "Cancel". Confirming MUST take a member or admin out
of the community, drop any admin permissions they held, and keep them on the roster as Banned; while the ban stands they
MUST NOT be able to join the community again, by invite link or otherwise, and MUST NOT be on the community's Rankings.
"Unban" MUST lift the ban and leave the player outside the community, free to join again as any other player may. A ban
or an unban MUST settle the player's Discord title roles in the community (see ROLES-014). Both MUST be refused unless
the actor holds "Manage users (ban/unban)"; banning the creator MUST be refused; banning an admin MUST also follow the
rule of MEMBERS-008; and unbanning a player who is not banned MUST be refused.

#### Scenario: a banned player tries to rejoin
- **GIVEN** PlayerFourteen was banned from Step Club, a public community
- **WHEN** they ask to join Step Club
- **THEN** the join is refused
- **AND** their row on Step Club's roster still reads "Banned"

#### Scenario: an unban
- **GIVEN** PlayerFifteen is banned from Step Club
- **WHEN** an admin holding "Manage users (ban/unban)" presses "Unban" on their row
- **THEN** PlayerFifteen is no longer on Step Club's roster

### Requirement: MEMBERS-010 Make Creator hands over the only creator seat
"Make Creator" MUST first ask, under the title "Make Creator", "{name} becomes the creator of this community and you
become an admin. There is only one creator seat, so you can't take it back yourself.", with "Cancel" and "Make
Creator". Confirming MUST make the chosen member or admin the creator, and make the former creator an admin holding all
six permissions, granted by the new creator. It MUST be refused unless the actor is the creator and the player chosen is
a current member or admin; a player whose account is scheduled for deletion MUST NOT be made creator (see DELDATA-014).

#### Scenario: a creator hands the community on
- **GIVEN** PlayerSixteen created Step Club and PlayerSeventeen is a member
- **WHEN** PlayerSixteen presses "Make Creator" on PlayerSeventeen's row and confirms
- **THEN** PlayerSeventeen's row reads "Creator"
- **AND** PlayerSixteen's row reads "Admin" with every permission

### Requirement: MEMBERS-011 The creator sets the default admin permissions
The creator MUST see "Default Admin Permissions", "Applied when a member is promoted; each admin's set can be tuned
individually." and one switch per permission of MEMBERS-003, and each switch MUST save the community's default as soon
as it is turned, and a change by anyone else MUST be refused. A community MUST start with "Manage invite links",
"Manage users (ban/unban)", "Manage channel subscriptions" and "Moderate comments (remove/mute)" as its default. A
change MUST NOT alter an existing admin's permissions.

#### Scenario: a default changed after promotions
- **GIVEN** PlayerEighteen is an admin of Step Club holding the starting default
- **WHEN** the creator turns off "Manage users (ban/unban)" under "Default Admin Permissions"
- **THEN** PlayerEighteen still holds "Manage users (ban/unban)"
- **AND** the next member promoted does not

### Requirement: MEMBERS-012 The creator sets the community's privacy
Under "Community Settings" the creator MUST see the community's privacy as one of "Public", "Invite Required" and
"Private", and picking one MUST save it at once; a change by anyone else MUST be refused. What each privacy means for
reading and joining the community is the communities spec's (see CMTY-006, CMTY-007).

#### Scenario: a public community turns private
- **GIVEN** Step Club is "Public"
- **WHEN** its creator picks "Private"
- **THEN** Step Club's privacy is "Private" when the page reloads

### Requirement: MEMBERS-013 The creator sets the default notification language
The creator MUST see "Default notification language", offering each of the nine languages by its own name (see
LANG-001), and clearable; picking one MUST save it at once and clearing it MUST leave the community with none; a
change by anyone else MUST be refused. The community's language MUST be the one its registered Discord channels use
when a channel has no language of its own (see FEEDS-009).

#### Scenario: choosing Korean
- **GIVEN** Step Club has no default notification language
- **WHEN** its creator picks "한국어"
- **THEN** Step Club's default notification language is Korean

### Requirement: MEMBERS-014 Invite links are created on the page
On an "Invite Required" or "Private" community, the creator and every admin holding "Manage invite links" MUST see
"Invite Links" with "Expires", marked "optional", which takes a whole day, today or later, and "New invite link", and
the community's links, soonest expiry first and links that never expire last; a link MUST show the first eight
characters of its code followed by "…", "Never expires" or "Expires {date}" in the page language's short date form, a
"Copy link" button that copies its invite address and says "Copied to clipboard!", and a "Revoke" button (see
MEMBERS-018). With no link yet the section MUST say "No invite links yet — create one to bring people in." Creating a
link MUST be refused unless the actor holds "Manage invite links". A link then works as CMTY-010 says.

#### Scenario: a link with an expiry date
- **GIVEN** Step Club is "Invite Required" and has no invite link
- **WHEN** its creator picks 2026-12-31 under "Expires" and presses "New invite link"
- **THEN** one link is listed, expiring 2026-12-31
- **AND** it admits players through 2026-12-31

### Requirement: MEMBERS-015 Deleting a community deletes everything it holds
The creator of a community players made MUST see "Delete Community", which MUST first ask "Delete this community and
everything in it? This cannot be undone." with "Close" and "Delete Community". Confirming MUST first take back the
community's Discord title roles and drop their setup as ROLES-024 says - which refuses the whole deletion when it cannot
reach the server - then delete what the table lists, publish `CommunityDeletedEvent` carrying the community's
`CommunityId` and `CommunityName`, and land the creator on `/Communities`. It MUST be refused unless the actor is the
creator, and MUST be refused for World and the places. A deletion that finds the community already gone MUST NOT publish
`CommunityDeletedEvent`.

| Deleted | Detail |
|---|---|
| the community | gone from the directory and from the site's count of communities |
| its roster | every membership, bans included |
| its invite links | all of them |
| its registered Discord channels | they receive nothing more from it |
| its community feed highlights | all of them |
| its Discord title roles setup | as ROLES-024 says |
| its chart comments | settled from `CommunityDeletedEvent` (see COMMENT-021) |

#### Scenario: a solo creator deletes their community
- **GIVEN** PlayerNineteen created Bracket Night and is its only member
- **WHEN** they press "Delete Community" and confirm
- **THEN** Bracket Night is gone and they land on `/Communities`
- **AND** one `CommunityDeletedEvent` names Bracket Night

### Requirement: MEMBERS-016 The page links its moderators to comments and Discord
The creator and every admin holding "Moderate comments (remove/mute)" MUST see the community's Reported comments
section when there are any, and "Mute" MUST open "Mute {name}" reading "They stay in the community and can read
everything, but can't post, reply or edit comments here until the mute is lifted. Existing comments stay.", with
"Reason (optional)" of up to 500 characters, "Cancel" and "Mute"; the section and a mute work as CMOD-008 and CMOD-014
say. Every holder of "Manage Discord roles" MUST see "Discord" with "Give members a Discord role when they earn a
Phoenix 2 title." and "Manage Discord roles", opening `/Community/Discord` for the community.

#### Scenario: an admin without the moderation permission
- **GIVEN** PlayerTwenty is an admin of Step Club holding only "Manage invite links"
- **WHEN** they open Step Club's Members page
- **THEN** no Reported comments section and no "Mute" button is shown

### Requirement: MEMBERS-017 A refused or failed action changes nothing and says so
After an action of MEMBERS-006 to MEMBERS-013 or a mute or unmute succeeds, the page MUST reload the community, a new
invite link MUST join the list and a revoked one MUST leave it; when an action is refused or fails, the community MUST be
left as it was and the page MUST say what the table gives for it, in the page's language: for a ban in the member's row,
where it asked, and for everything else in a message over the page.

| Action | Message |
|---|---|
| Promote to Admin | "Could not promote this member." |
| Demote | "Could not demote this admin." |
| Save in Edit Permissions | "Could not update permissions." |
| Ban | "Could not ban this member." |
| Unban | "Could not unban this member." |
| Make Creator | "Could not transfer the community." |
| A Default Admin Permissions switch | "Could not update default permissions." |
| Privacy | "Could not change privacy." |
| Default notification language | "Could not set the language." |
| New invite link | "Could not create the invite link." |
| Revoke | "Could not revoke the invite link." |
| Mute | "Could not mute this member." |
| Unmute | "Could not lift the mute." |
| Delete Community | "Could not delete the community." |

#### Scenario: banning an admin without the power to
- **GIVEN** PlayerTwentyOne is an admin of Step Club holding only "Manage users (ban/unban)", and PlayerTwentyTwo is an admin
- **WHEN** PlayerTwentyOne presses "Ban" on PlayerTwentyTwo's row and confirms
- **THEN** the page says "Could not ban this member."
- **AND** PlayerTwentyTwo is still an admin

### Requirement: MEMBERS-018 An invite link can be revoked
"Revoke" on one of the community's invite links MUST withdraw that link at once, without asking first, and MUST be
refused unless the actor holds "Manage invite links". A revoked link MUST admit nobody from then on (see CMTY-010,
CMTY-011). The members who joined by it MUST stay members, and a Discord channel registered with it (see FEEDS-005) MUST
stay registered.

#### Scenario: a link that got out
- **GIVEN** Step Club is "Private", and PlayerThree joined it by its only invite link
- **WHEN** its creator presses "Revoke" on that link
- **THEN** the section says "No invite links yet — create one to bring people in."
- **AND** a visitor who opens the link reads "This invite link isn't valid."
- **AND** PlayerThree is still a member of Step Club
