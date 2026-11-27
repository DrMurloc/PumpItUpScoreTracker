---
prefix: ROLES
claims:
  routes: [/Community/Discord]
  jobs: [sweep-discord-roles]
  discord: [/piu link-server, /piu roles off, /piu roles on]
---
# Discord title roles - a community's server, its role table and the nightly check

## Purpose

A community can hand out Discord roles for Phoenix 2 titles. It names one Discord server with `/piu link-server`, run
in that server, and maps titles to roles on `/Community/Discord`; from then on a member wears a mapped role exactly
while they qualify for it, and PIU Scores puts it on and takes it off whenever one of the facts behind it changes, with
a nightly check as the backstop. The page is for the community's players holding the Manage Discord roles permission,
who set it up, check it and see a dry run of the next check; anyone who can read the community sees how it is set up.
A player turns a community's title roles off for themselves with `/piu roles off` and back on with `/piu roles on`.
Discord holds the server, its roles and its members; its behavior is not described here, only what PIU Scores reads
from it, asks of it and does when it refuses. How a community's members and permissions work (see MEMBERS-003), how
titles are earned (see TITLE-004), how the bot answers commands in general (see BOT-004, BOT-005) and what an account
purge does to the roles (see PURGE-006) belong to their own specs.

## Requirements

### Requirement: ROLES-001 `/piu link-server` names the community's server
A community MUST have at most one Discord server for its title roles, named by running `/piu link-server` with the
`community` option in that server; a channel registered for feeds MUST NOT make its server the community's. The
command MUST answer only the person who ran it, MUST refuse in the order below, and on success MUST record the server
under the name the bot sees for it (none when the bot cannot see it), answer "Done — this server now gives out {0}'s
title roles. Set them up on the site under Discord." with the community's name, in English in every locale, and start
a check of the whole community (see ROLES-014). The replies the table marks MUST read in English in every locale.

| Case, in the order checked | Reply | English in every locale |
|---|---|---|
| run outside a server | "Run this in the server you want to use." | yes |
| the invoker lacks Discord's Manage Server permission in this server | "You need Manage Server permission in this Discord to do that." | yes |
| the invoker's Discord account is linked to no PIU Scores account | "Link your Discord account on PIU Scores first, so we know who you are." | no |
| no community named | "Pick a community." | yes |
| no community has that name | "That community wasn't found." | yes |
| the linked account is not in the community, or is banned from it | "Your Discord is linked to {0} on PIU Scores, and {0} isn't in {1}. If you manage {1} from another account, link Discord to that account instead." | no |
| the linked account is in the community without the Manage Discord roles permission | "Your Discord is linked to {0} on PIU Scores, which is in {1} without the Manage Discord roles permission. The community's creator can grant it on the Members page." | no |

#### Scenario: a holder of the permission from another account
- **GIVEN** PlayerOne holds the Manage Discord roles permission in Example Club, but their Discord account is linked to their other account, PlayerOneAlt, which is not in Example Club
- **WHEN** they run `/piu link-server` for Example Club in their server
- **THEN** the reply says "Your Discord is linked to PlayerOneAlt on PIU Scores, and PlayerOneAlt isn't in Example Club. If you manage Example Club from another account, link Discord to that account instead."
- **AND** no server is recorded

### Requirement: ROLES-002 Linking a different server takes the old server's roles back first
When `/piu link-server` names a server other than the one the community already has, every title role the community
handed out in the old server MUST be taken back before the new one is recorded (see ROLES-019 for how); when the old
server cannot be seen and the community maps titles, the new one MUST NOT be recorded, and the command fails as the
bot's other commands do (see BOT-005). Linking the same server again MUST take nothing back and MUST only refresh its
name and date. The community's role table and its members' choices to turn title roles off MUST be kept either way.

#### Scenario: a club moves its Discord
- **GIVEN** Example Club hands out `[P.B] GOLD`'s role in its old server, and PlayerTwo wears it there
- **WHEN** a holder of the permission runs `/piu link-server` for Example Club in a new server
- **THEN** the role comes off PlayerTwo in the old server
- **AND** the new server is recorded as Example Club's

### Requirement: ROLES-003 The community option suggests the invoker's own communities
The `community` option of `/piu link-server` MUST suggest only communities in which the invoker's linked PIU Scores
account holds the Manage Discord roles permission, those whose name contains what has been typed in any letter case,
in name order, at most 25; an invoker with no linked account MUST get no suggestions.

#### Scenario: typing part of a name
- **GIVEN** PlayerOne's linked account holds the Manage Discord roles permission in Example Club and Sample Crew, and is a plain member of Example Dancers
- **WHEN** they type "ex" into the `community` option
- **THEN** only Example Club is suggested

### Requirement: ROLES-004 Who opens `/Community/Discord` and what each sees
`/Community/Discord?CommunityName=<name>` MUST open for anyone who may read the community (see CMTY-006), signed in or
not; a private community MUST read as "Community was not found." to anyone outside it, as MUST a missing or unknown
name. The Members page MUST link to it, with "Manage Discord roles", only for a viewer holding the Manage Discord
roles permission (see MEMBERS-016). The controls - Change server, Add a role, removing a mapping, Check now - and the
Next check will change section MUST be shown only to a signed-in player holding that permission in the community,
its creator included - below, a holder of the permission - and PIU Scores MUST refuse every change from anyone else,
whatever page sent it.

#### Scenario: a visitor reads a public club's setup
- **GIVEN** Example Club is public, names a server and maps two titles
- **WHEN** a visitor who is not signed in opens `/Community/Discord?CommunityName=Example Club`
- **THEN** they see the server, the two mappings and the rule
- **AND** no button and no dry run

### Requirement: ROLES-005 The Discord server section
The Discord server section MUST show the case in the first table that matches, and, when the community has a server,
a health list: "The bot is in this server." or "The bot is no longer in this server.", then the first line of the
second table that applies.

| Case | What the section shows |
|---|---|
| a server, for anyone | its name ("Linked server" when none was recorded), "Set" and the date it was named, and Change server for a holder of the permission |
| no server, any other viewer | "This community doesn't give out Discord roles." |
| no server, a holder of the permission with no Discord account linked | "Link your own Discord account first — setting the server means running a command as yourself in Discord." and "Link Discord on my account", to `/Account` |
| no server, a holder of the permission with Discord linked | that a feed channel is not the community's server, then "Open the Discord server you want, where you have Manage Server, then run:" `/piu link-server`, and "Come back here once it's done." |

| Health line | When |
|---|---|
| "Discord refused to change roles in this server.", with the hint for the refusal and "Discord error {0}" with Discord's number | a check this page ran was stopped by a refusal (see ROLES-016), until a later check from the page gets through or the page is opened again |
| "The bot has no permission to manage roles here." and "Re-add the bot from the Communities page — it keeps this server and its channels, and picks up the permission." | the bot lacks Manage Roles in the server, or cannot see it |
| "Discord won't let the bot hand out {0} of these roles." and "In Server Settings → Roles, drag the PIU Scores role above them." | a mapped role the bot cannot hand out (see ROLES-006), or one the server does not have |
| "The bot can hand out every role below." | the bot is in the server and at least one title is mapped |

| Refusal | Hint |
|---|---|
| the server requires two-factor authentication for moderator actions | "This server requires two-factor authentication for moderator actions (Server Settings → Safety Setup), and that blocks the bot." |
| any other refusal that stops a check | "Check the bot in Server Settings: its role needs Manage Roles and has to sit above these roles, and the bot can't be timed out." |

#### Scenario: a role ranked above the bot
- **GIVEN** Example Club maps `[P.B] GOLD` to a role ranked above the bot, the bot holds Manage Roles, and PlayerOne holds the Manage Discord roles permission in Example Club
- **WHEN** PlayerOne opens `/Community/Discord` for Example Club
- **THEN** the health list says "Discord won't let the bot hand out 1 of these roles."
- **AND** tells them to drag the PIU Scores role above them

### Requirement: ROLES-006 Which roles the bot can hand out
A mapped role MUST be one the bot can hand out: the bot holds Manage Roles, and the role is not @everyone, not managed
by an integration, and below the bot's own highest role. A role that fails MUST carry the first reason below that
applies, on the role picker and on the mapping's row.

| Reason, in the order applied | Shown as |
|---|---|
| @everyone | "Everyone has this role already." |
| managed by an integration | "Discord manages this role, so nobody can hand it out." |
| the bot lacks Manage Roles | "The bot has no permission to manage roles here." |
| at or above the bot's highest role | "This role is above the bot, so it can't be handed out." |

#### Scenario: a bot added without the permission
- **GIVEN** the bot holds no Manage Roles in Example Club's server
- **WHEN** a holder of the permission opens the role picker
- **THEN** every role other than @everyone and the integration-managed ones reads "The bot has no permission to manage roles here."

### Requirement: ROLES-007 Mapping a title to a role
In the Add a role dialog a holder of the permission MUST pick a Title from the Phoenix 2 titles not yet mapped (those
containing what is typed in any letter case, in name order, at most 30) and a Discord role from the server's roles
(those containing what is typed in any letter case, roles no title maps before mapped ones, then roles the bot can
hand out before the rest, then by name, at most 30, each one the bot cannot hand out labeled with its reason); Add
MUST stay off until both are picked and the role is one the bot can hand out. PIU Scores MUST refuse a mapping that
names no Phoenix 2 title, comes before the community has a server, or names a role the bot cannot hand out or the
server does not have. A title MUST map to one role and a role to one title: mapping a role another title holds MUST
take it from that title. Once saved, the mapping MUST be acted on at once: a check of the whole community runs behind
the progress dialog, titled "Handing out the role" (see ROLES-018), and the page MUST say nothing when it got through
cleanly and report a refusal or failures as Check now does (see ROLES-017). A save that fails, or a check after it
that cannot reach Discord, MUST say "Could not add that role.", in English in every locale, and a mapping already
saved MUST stay.

#### Scenario: a role moves to another title
- **GIVEN** Example Club maps `[P.B] GOLD` to its Gold role
- **WHEN** a holder of the permission maps `[P.B] PLATINUM` to the Gold role
- **THEN** `[P.B] GOLD` is no longer mapped
- **AND** the Gold role is handed out for `[P.B] PLATINUM`

### Requirement: ROLES-008 The Titles and roles section
While the community names a server, the page MUST show the Titles and roles section, listing the mappings in groups:
one per PUMBILITY pool - "PUMBILITY — doubles", then "PUMBILITY — singles", then "PUMBILITY — combined", each marked
"Highest only" and "lower rungs come off automatically" - and "Everything else" last, each group in title-name order.
Each row MUST show the title, the role's name ("(role deleted)" when the bot finds no such role in the server, as for
every row while the bot is not in it, with "That role no longer exists in the server." while the bot is in the
server) and "{0} members": the members holding that title as the highest mapped rung of its pool, or holding it at
all for a title in no pool. With nothing mapped, the section MUST say "No roles yet — add one to start handing them
out." The role's color MUST NOT be shown.

#### Scenario: a gem a member climbed past
- **GIVEN** Example Club maps `[P.B] BRONZE` and `[P.B] GOLD`, and its one member holds both titles
- **WHEN** anyone opens the page
- **THEN** the `[P.B] GOLD` row reads "1 members"
- **AND** the `[P.B] BRONZE` row reads "0 members"

### Requirement: ROLES-009 Removing a mapping
Removing a mapping MUST ask first, under "Remove this role", saying "{0} will stop being handed out." with a "Take the
role off everyone who has it" box that starts ticked. Ticked, the role MUST come off every player PIU Scores handed
roles to in the server who wears it, behind the progress dialog, before the mapping is deleted; unticked, the mapping
MUST be deleted and the role left on whoever wears it, outside what any check touches (see ROLES-012). When the
server's members cannot be read, or Discord refuses a removal, the removals MUST stop there, the mapping MUST stay and
the page MUST say "Could not remove that role.", in English in every locale.

#### Scenario: keeping the role as a hand-managed one
- **GIVEN** PlayerTwo wears Example Club's Gold role through `[P.B] GOLD`
- **WHEN** a holder of the permission removes the `[P.B] GOLD` mapping with the box unticked
- **THEN** PlayerTwo keeps the Gold role

### Requirement: ROLES-010 Who wears a mapped role
Of the roles a community maps, a player MUST wear exactly those every fact below makes theirs, and a check MUST hand
out a missing one and take off one the facts do not make theirs. While the community names a server, the page's When
a role is given section MUST list the facts as "A member of {0}, and not banned", "In this Discord server, with their
account linked", "Holds the title on Phoenix 2, with no higher rung" and "Hasn't turned title roles off with {0}"
naming `/piu roles off`, under "All of these have to be true. If any one stops being true, the role comes off."

| Fact | True when |
|---|---|
| a member | the player is in the community and not banned from it |
| linked | the player's PIU Scores account has a Discord sign-in connected |
| in the server | that Discord account is in the community's server |
| holds the title | the player holds the mapped title on Phoenix 2, and no higher rung of its pool among the mapped titles (see ROLES-011) |
| has not turned roles off | the player has not run `/piu roles off` for the community (see ROLES-020) |

#### Scenario: leaving the community
- **GIVEN** PlayerTwo wears Example Club's Bronze role for `[P.B] BRONZE`
- **WHEN** PlayerTwo leaves Example Club
- **THEN** the Bronze role comes off PlayerTwo in the server

### Requirement: ROLES-011 One rung per PUMBILITY pool, and every other title stacks
For the [S], [D] and [P.B] PUMBILITY title ladders (see TITLE-004), each one pool, a player MUST wear the role of only
the highest rung they hold among that pool's mapped titles, the bands of a pool counting as one ladder; every other
mapped title MUST be worn alongside them. A rung above the highest mapped one MUST NOT take the
highest mapped rung's role away.

#### Scenario: climbing to the next gem
- **GIVEN** Example Club maps `[P.B] BRONZE` and `[P.B] GOLD`, and PlayerTwo wears the Bronze role
- **WHEN** PlayerTwo earns `[P.B] GOLD` and is settled
- **THEN** PlayerTwo gets the Gold role
- **AND** the Bronze role comes off

#### Scenario: a band change on one pool
- **GIVEN** Example Club maps `[S] ADVANCED LV.10` and `[S] EXPERT LV.1`, and PlayerThree wears the first
- **WHEN** PlayerThree earns `[S] EXPERT LV.1` and is settled
- **THEN** the `[S] ADVANCED LV.10` role comes off

### Requirement: ROLES-012 What a check never touches
A check MUST put on and take off only roles the community maps that still exist in its server, and only for the
players on its roster - its members and its banned players - with a Discord sign-in connected and the players it
handed roles to before (see ROLES-013); a role the community does not map, and anyone in the server who is none of
those, MUST be left alone. A role a player qualifies for but the bot cannot hand out (see ROLES-006) MUST NOT be asked
for and MUST NOT be taken off. A mapping whose title is not a Phoenix 2 title MUST hand out nothing.

#### Scenario: a stranger wearing a mapped role
- **GIVEN** a person in Example Club's server who never joined Example Club was given its Gold role by hand
- **WHEN** a check of Example Club runs
- **THEN** they keep the Gold role

#### Scenario: a role that moved above the bot
- **GIVEN** PlayerTwo wears the Gold role and holds `[P.B] GOLD`, and the Gold role is then dragged above the bot
- **WHEN** a check of Example Club runs
- **THEN** PlayerTwo keeps the Gold role

### Requirement: ROLES-013 PIU Scores remembers whom it handed roles to
PIU Scores MUST remember, per community, each player who wears at least one of its mapped roles and the Discord account
they wear it on, and MUST forget them once they wear none - unless taking one off was refused, when it MUST keep
them. A check of a whole community MUST visit every player on its roster with a Discord sign-in connected, banned
players included, and every player it remembers, and settling a player who has left the community or disconnected
Discord MUST use the remembered account to take their roles off. The page MUST say "{0} of {1} members hold at least
one role" from the players remembered and the community's members.

#### Scenario: disconnecting Discord
- **GIVEN** PlayerTwo wears Example Club's Gold role
- **WHEN** PlayerTwo disconnects Discord from their PIU Scores account
- **THEN** the Gold role comes off the Discord account they wore it on
- **AND** Example Club no longer counts PlayerTwo among the members holding a role

### Requirement: ROLES-014 What settles a player, and when
Each change in the table MUST settle the players it names in every community it names, as ROLES-010 decides. A
settling that is not waited for MUST NOT hold up or undo the change, and its failure MUST NOT reach anyone; the next
settling of the same player, or the nightly check (see ROLES-015), puts it right.

| Change | Who is settled, where | When |
|---|---|---|
| a player's saved Phoenix 2 titles change (see TITLE-014) | the player, in every community with a server they are in and not banned from | started after the change, not waited for |
| a player's titles on another mix change | nobody | |
| joining, leaving, a ban or an unban | the player, in that community | started after the change, not waited for |
| a promotion, a demotion, a permission change, Make Creator, or a change to the community's privacy, language or default admin permissions | nobody | |
| the player deletes "Community memberships" on Your Data: Delete (see CMTY-015) | nobody; the nightly check settles them | |
| a Discord sign-in connected or disconnected (see SIGNMETH-012) | the player, in every community with a server they are in and not banned from | started after the change, not waited for |
| another sign-in connected or disconnected | nobody | |
| a Discord account linked to a PIU Scores account joins a server | that player, in every community whose server it is | started after the join |
| `/piu link-server` | the whole community | started before the reply, not waited for |
| `/piu roles off` or `/piu roles on` | the player, in every community whose server it ran in | before the reply |
| a mapping added on the page | the whole community | before the dialog closes |
| Check now | the whole community | before the dialog closes |

#### Scenario: earning a title by playing
- **GIVEN** PlayerTwo is in Example Club and its server, and Example Club maps `[P.B] SILVER`
- **WHEN** an import earns PlayerTwo `[P.B] SILVER`
- **THEN** PlayerTwo gets the Silver role without anyone pressing Check now

### Requirement: ROLES-015 The nightly check
Where recurring jobs are not parked (`PreventRecurringJobs`), `sweep-discord-roles` MUST run every day at 04:40 UTC and
check every community that names a server, one after another, each as Check now would but reporting to nobody; a
community whose check fails MUST NOT stop the rest.

#### Scenario: a join the bot missed
- **GIVEN** PlayerFour holds `[P.B] GOLD`, is in Example Club, and joined its server while the bot was offline
- **WHEN** `sweep-discord-roles` runs at 04:40 UTC
- **THEN** PlayerFour gets the Gold role

### Requirement: ROLES-016 When Discord refuses
A check MUST read Discord's answers to each role change as the table says. A refusal the whole server shares MUST stop
a check of the whole community at the first one, and every other failure MUST be counted against that one player
while the check goes on to the next. When settling a player, a refused hand-out MUST end that player's settling, every
removal MUST be tried even after one is refused, and either way the player MUST be reported as not settled. A server
the bot cannot see when the check starts MUST stop it before anything is changed or forgotten.

| Discord's answer | What the check does |
|---|---|
| error 50001, 50013 or 60003 (the last: the server requires two-factor authentication for moderator actions) | stops, and reports the refusal and its number (see ROLES-005) |
| error 10007 (the member is gone), 10011 (the role is gone), any other numbered error, or a failure with no number | counts one player not settled, and goes on |
| the server cannot be seen, when the check starts or during it | stops; nothing is reported but that Discord could not be reached |

#### Scenario: a server that refuses every change
- **GIVEN** Example Club's server refuses role changes with error 50013, and twelve members qualify
- **WHEN** a holder of the permission presses Check now
- **THEN** one change is attempted, and the check stops
- **AND** the page says "Discord refused to change roles in this server." with "(Discord error 50013)"

### Requirement: ROLES-017 Check now and what it reports
Check now MUST check the whole community behind the progress dialog, titled "Checking roles", and then say what it
did as the table says; under the button the page MUST say "Roles are handed out as they're earned. Only check if
somebody says theirs is missing."

| Outcome | What the page says |
|---|---|
| stopped by a refusal | "Discord refused to change roles in this server.", and the health line (see ROLES-005) |
| some players not settled | "Updated {0} members. {1} couldn't be updated; the next check tries again." |
| nothing changed and nothing failed | "Everyone already has the right roles." |
| some players changed | "Updated {0} members." |
| Discord could not be reached, or anything else failed | "Could not reach Discord just now." |

#### Scenario: a check with nothing to do
- **GIVEN** every member of Example Club already wears exactly the roles they qualify for
- **WHEN** a holder of the permission presses Check now
- **THEN** the page says "Everyone already has the right roles."

### Requirement: ROLES-018 The progress dialog and Stop
Every change the page makes to Discord MUST run behind a progress dialog that counts "{0} of {1} members" from a total
known before the first change, cannot be closed by clicking outside it or pressing Escape, and offers Stop with
"Stopping is safe — the next check picks up where this one left off."; Stop MUST end the work where it stands, keep
what was done, and say "Stopped. What it got through is already applied." After the work ends the page MUST read
everything again, the dry run included.

#### Scenario: stopping a long check
- **GIVEN** PlayerOne started a check of Example Club's 400 members, and it has reached 120
- **WHEN** PlayerOne presses Stop
- **THEN** the page says "Stopped. What it got through is already applied."
- **AND** the 120 members' changes stand

### Requirement: ROLES-019 Change server takes every role back
Change server MUST warn "Every role this community gave out in the current server comes off first." and, on "Take the
roles back", take every mapped role off each player the community handed roles to, behind the progress dialog, then
forget them all and drop the server, keeping the community's role table and its members' choices to turn title roles
off; the page MUST then show how to name a new one (see ROLES-005). A role Discord will not take off MUST be left on
and forgotten with the rest. When the community maps titles and the server cannot be seen, nothing MUST change and
the page MUST say "Could not unlink the server.", in English in every locale.

#### Scenario: dropping the server
- **GIVEN** PlayerTwo and PlayerThree wear Example Club's mapped roles
- **WHEN** a holder of the permission confirms Change server
- **THEN** both lose those roles in the old server
- **AND** the page asks them to run `/piu link-server` in the server they want

### Requirement: ROLES-020 `/piu roles off`
`/piu roles off`, run in a server, MUST record that the invoker's linked account takes no title roles from each
community naming that server, member or not, and settle the invoker in each before replying, so the mapped roles a
check manages for them there come off (see ROLES-012) and nothing later hands one back until `/piu roles on`. The
command MUST answer only the person who ran it, MUST refuse as the first table says, and MUST reply as the second; a
record that could not be written for one community MUST NOT stop the others. Who has turned title roles off MUST NOT
be shown on the page.

| Case, in the order checked (both commands) | Reply |
|---|---|
| run outside a server | "Run this in the Discord server the roles are in." |
| no community names this server | "This server doesn't hand out title roles." |
| the invoker's Discord account is linked to no PIU Scores account | "Link your Discord account on PIU Scores first, so we know who you are." |

| Outcome of `off` | Reply |
|---|---|
| settled everywhere | "Done. {0} won't get title roles from {1} in this server until you run {2}.", with the account's name, the communities' names and `/piu roles on` |
| a role could not come off, or a community could not be settled | "Saved: {0} won't get title roles from {1} here. But a role couldn't come off right now — it probably sits above the bot in Server Settings → Roles, so an admin needs to move it or take it off by hand." |

#### Scenario: opting out
- **GIVEN** PlayerTwo wears Example Club's Gold role in its server
- **WHEN** PlayerTwo runs `/piu roles off` there
- **THEN** the Gold role comes off
- **AND** PlayerTwo is recorded as taking no title roles from Example Club

### Requirement: ROLES-021 `/piu roles on`
`/piu roles on`, run in a server, MUST lift the record of ROLES-020 for each community naming that server, after the
same refusals, settle the invoker in each before replying, answer only the person who ran it, and reply as the table
says, a failure reported before "already on".

| Outcome of `on` | Reply |
|---|---|
| a community could not be settled | "Title roles from {0} are back on for {1} here, but I couldn't hand them out right now. The nightly check will." |
| nothing was turned off | "Title roles were already on for you here." |
| roles turned back on | "Done. Title roles from {0} are back on for {1} here.", with the communities' names and the account's name |

#### Scenario: a missing role, never turned off
- **GIVEN** PlayerFour never ran `/piu roles off`, and the bot cannot reach Example Club's server right now
- **WHEN** PlayerFour runs `/piu roles on` there
- **THEN** the reply says title roles from Example Club are back on but could not be handed out right now

### Requirement: ROLES-022 The re-add pointer
A holder of the permission MUST see "The bot can't hand out roles in this server yet — it was added before roles
existed." with "Re-add the bot", the bot's invitation (see CMTY-016), while the community's server holds the bot and
the bot lacks Manage Roles, until they dismiss it; dismissing MUST hide it for that account on that community only,
kept as one of the account's remembered choices (see ACCOUNT-014).

#### Scenario: two communities, one dismissed
- **GIVEN** PlayerOne holds the Manage Discord roles permission in Example Club and Sample Crew, and the bot lacks Manage Roles in both servers
- **WHEN** PlayerOne dismisses the pointer on Example Club's page
- **THEN** Sample Crew's page still shows it

### Requirement: ROLES-023 The dry run
The Next check will change section MUST show, without changing anything, what a check of the whole community would do
now, worked out the same way a check works it out: one row per player with something to change or a role they qualify
for that the bot cannot hand out, giving their avatar and name, "+" and the mapped title for each role to hand out, "−"
and the mapped title for each role to take off, and "Earned {0}, but the bot can't hand that role out." with the
title of the first such role. It MUST say "Working it out…" while it reads, and "Nothing to change." when there is no
row or the server cannot be read.

#### Scenario: a mapping about to land
- **GIVEN** PlayerTwo holds `[P.B] GOLD` but does not wear the mapped Gold role
- **WHEN** a holder of the permission opens the page
- **THEN** the dry run lists PlayerTwo with "+ [P.B] GOLD"

### Requirement: ROLES-024 Deleting a community takes its roles back first
Deleting a community that names a server MUST first take its mapped roles off everyone it handed them to, as Change
server does (see ROLES-019), then drop its server, mappings, remembered players and choices to turn title roles off;
when the community maps titles and the server cannot be seen, the community MUST NOT be deleted.

#### Scenario: a club closes
- **GIVEN** PlayerTwo wears Example Club's Gold role, and the bot can see the server
- **WHEN** Example Club's creator deletes it
- **THEN** the Gold role comes off PlayerTwo before Example Club is gone

### Requirement: ROLES-025 Without the bot, a community with a server reads as not found
Where the bot's token is not set (`Discord:BotToken`, see BOT-002), `/Community/Discord` MUST read "Community was not
found." to every viewer for a community that names a server, and MUST open as ROLES-004 says for one that names none.

#### Scenario: a site without the bot
- **GIVEN** the bot's token is not set (`Discord:BotToken`), and Example Club names a server
- **WHEN** a holder of the permission opens `/Community/Discord` for Example Club
- **THEN** the page says "Community was not found."
