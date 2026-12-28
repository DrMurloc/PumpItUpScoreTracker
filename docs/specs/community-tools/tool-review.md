---
prefix: REVIEW
claims:
  routes: [/Admin/CommunityTools]
---
# Tool Review - listing approvals, every tool and maker bans

## Purpose

A community tool starts private and works from the moment it is registered; being listed in the Community Tools
directory is something its maker asks for and the maintainer grants. This spec says what a tool needs before it may
ask to be listed, the states a listing moves through, what sends a listed tool back to review and what takes it out
of the directory, and the maintainer's page at `/Admin/CommunityTools`: the review queue where a listing is approved
or turned down with a reason, the list of every tool on the site, and the maker ban, which bars an account from
making tools and stops its tools reading anyone. The directory itself, the maker's console, which players a tool may
read, and what deleting or merging an account does to tools have their own specs. Discord appears here only as the
account a maker links so the maintainer can reach them; Discord's own behavior is not described here.

## Requirements

### Requirement: REVIEW-001 Tool Review is the maintainer's page
`/Admin/CommunityTools`, titled "Tool Review", MUST be the maintainer's alone (see NAV-017), and MUST hold two
sections in this order: "Community tools awaiting review", then "All tools", each with how many there are. The
maintainer MUST reach it from the admin home's Community Tools button (see NAV-018) and from the directory's "Review
queue" button (see TOOLDIR-002).

#### Scenario: the maintainer follows the directory's button
- **GIVEN** the maintainer is on the Community Tools directory
- **WHEN** they choose Review queue
- **THEN** `/Admin/CommunityTools` opens, titled "Tool Review"
- **AND** its sections are "Community tools awaiting review" and "All tools"

### Requirement: REVIEW-002 A tool's listing state
Every tool MUST be in exactly one of the listing states below, starting Private when it is registered, and MUST keep
working in every one of them as it did while private: the listing state MUST NOT change which players the tool may
read (see SHARE-001), what is delivered to it, or its keys.

| Listing state | Its chip on Tool Review | Listed in the directory |
|---|---|---|
| Private | "Not listed" | no |
| Awaiting review | "Awaiting review" | no |
| Public | "Listed" | yes, while REVIEW-008 does not take it out |
| Rejected | "Turned down" | no |

#### Scenario: a tool waiting on review
- **GIVEN** PlayerOne's tool "Example Planner" is awaiting review and two players are connected to it
- **WHEN** the directory is opened
- **THEN** "Example Planner" is not in it
- **AND** "Example Planner" still reads its two players as it did while private

### Requirement: REVIEW-003 What a tool needs before it may ask to be listed
A tool's maker, or the maintainer, MUST be able to ask for a tool to be listed, and the request MUST be checked in the
order below, the first failing check refusing it with its message, in English in every locale. A request that passes
MUST put the tool in Awaiting review and clear the reason it was last turned down; a request for a tool already Public
MUST change nothing. Asking MUST notify no one: nothing is sent to the maintainer. The source link MUST NOT be fetched
or checked - any link is enough to ask - a tool that reads scores MUST need no link of its own to be listed, and PIU
Tracker MUST pass the last check without a linked Discord (see SHARE-003).

| Check, in order | Refused with |
|---|---|
| the tool has a description | "A listed tool needs a description — it is what players read before they decide to connect." |
| a listing-only tool has a link | "A listing-only tool needs a link — it is the whole thing a player is being sent to." |
| the tool has a public source repository link | "A listed tool needs a public source repository link. I read the source before approving it." |
| the maker has Discord linked (see SHARE-003) | a message opening "Link your Discord first, from your tool's settings." and saying the maintainer reaches makers through it |

#### Scenario: a tool with no source link
- **GIVEN** PlayerTwo's tool "Example Digger" has a description and their Discord is linked, but it has no source repository link
- **WHEN** PlayerTwo asks for it to be listed
- **THEN** they are told "A listed tool needs a public source repository link. I read the source before approving it."
- **AND** the tool stays Private

#### Scenario: a request that passes
- **GIVEN** PlayerTwo's tool "Example Digger" has a description, a source repository link and a linked Discord, and was turned down last week
- **WHEN** PlayerTwo asks for it to be listed again
- **THEN** the tool is awaiting review
- **AND** it carries no reason for being turned down

### Requirement: REVIEW-004 The review queue shows what players will read and who is asking
"Community tools awaiting review" MUST show how many wait and, under the line "Approving a tool puts its name,
description and link in front of every player. Everything else about it — webhooks, keys, who it can read — is the
maker's business and is not reviewed here.", one card per tool awaiting review, the tool registered first at the
front, each card carrying what the table lists. With none waiting, the section MUST say "Nothing waiting." and "Tools
appear here when a maker asks to be listed publicly."

| On the card | What it shows |
|---|---|
| the picture | a line from whoever connects to the tool, and on it what would go over: "scores, plates, profile", "scores and PIUGame session", or "only a visit" |
| the maker | "by {maker}" and, for a tool that reads scores, "{n} players already", n being its connected players other than its maker (see CONSOLE-023) |
| the description | as players will read it |
| Link | the tool's link, opening in a new tab, or "None given" |
| Source | the source link, opening in a new tab and named after the account it sits under (the link's first path segment), or "No source published" |
| Delivery | "Score Push", "Player ping", "PIUGame session" or "None" |
| Registered | the date the tool was registered |
| Discord | the maker's linked Discord account as "@{handle}" (see CONSOLE-014), or "View on Discord" when Discord gave no name, either opening their Discord profile in a new tab; "Not linked" when they have none |
| the buttons | Reject and Approve |
| a tool in PIUGame session mode | "It asks for the PIUGame session" and "This tool asks players for their PIUGame session, not just their scores. Listing it puts that request in front of everyone — each player still has to accept the warning, but only approve this if you know who runs it.", which no other tool carries |

#### Scenario: a session-mode tool in the queue
- **GIVEN** PlayerThree's tool "Example Session Tool" is in PIUGame session mode and is awaiting review
- **WHEN** the maintainer opens `/Admin/CommunityTools`
- **THEN** its card's Delivery reads "PIUGame session"
- **AND** the card carries the PIUGame session warning

### Requirement: REVIEW-005 Approve lists the tool as it was read
Approve MUST make a tool awaiting review Public, record when it was approved, clear any reason it was turned down, say
"{tool} is listed", and take it out of the queue, telling the maker nothing; from then on the directory lists it,
except as REVIEW-008 says. A tool that is not awaiting review MUST NOT be approved, and neither MUST one whose name,
description, link or source link is no longer the one on the maintainer's page: they are told "{tool} changed after you
opened this page, so it isn't listed. Read it again, then approve it.", in English in every locale, and the card then
shows what the tool says now.

#### Scenario: approving a tool
- **GIVEN** "Example Planner" is awaiting review
- **WHEN** the maintainer approves it
- **THEN** the page says "Example Planner is listed"
- **AND** "Example Planner" is Public and no longer in the queue

#### Scenario: a description that changed meanwhile
- **GIVEN** the maintainer's page shows "Example Planner" awaiting review, and its maker has changed its description since
- **WHEN** the maintainer approves it
- **THEN** "Example Planner" is still awaiting review
- **AND** its card shows the new description

### Requirement: REVIEW-006 A tool is turned down with a reason its maker reads
Reject MUST ask on the card itself "What should they change?", in up to 500 characters, with "The maker sees this on
their tool page.", its "Reject {tool}" button staying off until the box holds more than spaces and "Not now" putting
the card back as it was; confirming MUST make the tool Rejected with that reason, say "{tool} was turned down. Its
maker reads why on their tool's page.", and take it out of the queue. The maker MUST read the reason only on the
tool's page (see CONSOLE-016), and MUST NOT be notified any other way. A tool that is not awaiting review MUST NOT be
turned down, and a reason of only spaces MUST be refused.

#### Scenario: turning a tool down
- **GIVEN** "Example Digger" is awaiting review
- **WHEN** the maintainer rejects it with "Add a description of what it reads."
- **THEN** the page says "Example Digger was turned down. Its maker reads why on their tool's page."
- **AND** its maker reads "The listing was turned down" and "Add a description of what it reads." on the tool's page

### Requirement: REVIEW-007 Changing what players read sends a listed tool back to review
When a Public tool's name, description, link or source repository link is changed, the tool MUST go back to Awaiting
review and lose its approval date, as the table says; any other change MUST leave its listing state as it is, and a
tool in any other state MUST keep its state whatever is changed.

| Change to a Public tool | Listing state afterwards |
|---|---|
| the name, beyond its letter case | Awaiting review |
| only the letter case of the name | Public, with the new spelling |
| the description | Awaiting review |
| the link, added, changed or removed | Awaiting review |
| the source repository link, added, changed or removed | Awaiting review, the account it sits under read again from the new link |
| saving with none of these changed | Public |
| delivery, mixes, keys, invite links or whether it accepts players who share with all tools | Public |

#### Scenario: renaming a listed tool
- **GIVEN** "Example Planner" is Public
- **WHEN** its maker renames it "Example Planner Pro"
- **THEN** the tool is awaiting review
- **AND** it is not in the directory until it is approved again

### Requirement: REVIEW-008 What takes a listed tool out of the directory
A Public tool MUST leave the directory in each case below and only in these, and a maker ban MUST NOT take it out.

| Case | The tool |
|---|---|
| its name, description, link or source repository link changes | goes back to Awaiting review (see REVIEW-007) |
| it may not take players, its maker having no Discord linked (see TOOLDIR-004) | is left out of the directory while it stays Public, and is listed again once a Discord account is linked |
| it is deleted | is gone |
| its maker's account is deleted | is gone, with the account (see PURGE-004) |
| its maker is banned | stays in the directory (see REVIEW-012) |

#### Scenario: a maker unlinks Discord
- **GIVEN** "Example Planner" is Public and its maker unlinks their Discord account
- **WHEN** a player opens the directory
- **THEN** "Example Planner" is not in it
- **AND** "Example Planner" is still Public

### Requirement: REVIEW-009 All tools lists every tool on the site, by whom it reads
"All tools" MUST show how many tools the site has and, under the line "Manage opens their console, with a banner
saying whose tool it is. The maker is not told.", a row for every one of them, whatever its listing state, in the
lists the first table gives, with a line to it from the players it reads (see WIRE-001). Within a list the tools with
most connected players MUST come first. Each row MUST carry what the second table lists, and pressing it MUST open it
in its place. Coming back from a tool's page by its "Tool Review" link MUST open the row it was left from.

| The list | Its tools |
|---|---|
| "Tools that read only who connected" | those in PIUGame session mode, then those that a connected player shares with and sharing with all tools doesn't reach |
| "Tools that read everybody who shares with all" | those that accept the all-tools share (see SHARE-005) and may take players (see SHARE-003) |
| "Tools that read nobody" | listing-only tools, those of a banned maker, and every other tool that nobody shares with yet, though it could take players |

| On the row | What it shows |
|---|---|
| name and tags | the tool's name, "by {maker}", "Site only" for a listing-only tool, "Maker banned", and its listing state's chip (see REVIEW-002) |
| players | "{n} players" for a tool that reads scores, n as on the queue card (see REVIEW-004) |
| what it lacks | "No Discord linked, so it takes nobody" and "No source published" |
| the buttons | Manage (see REVIEW-010), and "Lift ban" when the maker is banned |
| opened | its description, the reason it was turned down, the day its maker was banned, its link, source, its delivery, for a tool that reads scores, and day of registration, its maker's Discord as on the queue card, and "Ban {maker}" |

#### Scenario: a private tool on the list
- **GIVEN** PlayerFour's tool "Example Notes" is Private and was never asked to be listed
- **WHEN** the maintainer opens `/Admin/CommunityTools`
- **THEN** "Example Notes" is under All tools with the chip "Not listed"
- **AND** it is not in the review queue

### Requirement: REVIEW-010 Manage opens the tool's page as the maintainer
Manage MUST open the tool's page, which MUST carry the banner "You're editing {maker}'s tool as an admin. {maker}
isn't told." whenever the person viewing it is not the tool's maker, and MUST tell the maker nothing.

#### Scenario: managing another maker's tool
- **GIVEN** "Example Notes" belongs to PlayerFour
- **WHEN** the maintainer chooses Manage on its row
- **THEN** the page of "Example Notes" opens with the banner "You're editing PlayerFour's tool as an admin. PlayerFour isn't told."

### Requirement: REVIEW-011 Ban maker bars an account from making tools
"Ban {maker}", in a tool's opened row, MUST ask "Ban {maker} from making tools?", saying that their tools can't read
anybody from that moment, that they can't make a new one until the ban is lifted, and that nothing is deleted and a
listed tool stays listed, with an optional Notes box of up to 1,000 characters. Confirming MUST
record the ban against the maker's account with when it was made and who made it, the notes trimmed and blank notes
kept as none, then show "Maker banned" and "Lift ban" on every row of that maker's tools and say the message the table
gives. The notes MUST NOT be shown on any page. Banning a maker already banned MUST keep the first ban as it was.

| Outcome | The page says |
|---|---|
| the ban is recorded | "{maker} can no longer make tools." |
| the maintainer tried to ban themselves | "You can't ban yourself from making tools.", in English in every locale, and nothing is recorded |

#### Scenario: banning a maker
- **GIVEN** PlayerFive made the tools "Example Ads" and "Example Ads Two"
- **WHEN** the maintainer bans PlayerFive with the notes "Ads on the site"
- **THEN** the page says "PlayerFive can no longer make tools."
- **AND** both rows show "Lift ban"

### Requirement: REVIEW-012 What a maker ban does
A ban MUST have the effects the table gives, for every tool the banned account made, from the next time each is read,
and MUST delete nothing.

| | While the maker is banned |
|---|---|
| registering a new tool | refused: "You can't register a tool. If you think that's wrong, ask in the PIU Scores Discord.", in English in every locale |
| the players each tool may read | none, its maker included (see SHARE-001), and no session of theirs is handed to it (see PGSESS-001) |
| each tool's connected players, wherever they are counted | 0 |
| each tool's keys | keep authenticating (see APIAUTH-004) |
| each tool's listing state and its place in the directory | unchanged (see REVIEW-008); the maker may still ask for a listing, and the maintainer approve it |
| each tool's shares, invite links, keys, activity and delivery history | kept as they were |
| a ban outliving the account's deletion | it stays (see PURGE-005) |

#### Scenario: a banned maker registers a tool
- **GIVEN** PlayerFive is banned from making tools
- **WHEN** they try to register the tool "Example Ads Three"
- **THEN** they are told "You can't register a tool. If you think that's wrong, ask in the PIU Scores Discord."
- **AND** no tool is registered

#### Scenario: a banned maker's tool asks for a player
- **GIVEN** PlayerSix connected to PlayerFive's tool "Example Ads" before PlayerFive was banned
- **WHEN** "Example Ads" asks the API for PlayerSix's scores
- **THEN** PlayerSix is not one of the players it may read

### Requirement: REVIEW-013 Lift ban gives the maker their tools back
"Lift ban" MUST remove the ban and its notes at once, with no confirmation, say "{maker} can make tools again, and
theirs read players again.", and leave every one of the maker's tools as it was before the ban, reading again the
players SHARE-001 allows, and the maker free to register tools.

#### Scenario: lifting a ban
- **GIVEN** PlayerSix stayed connected to "Example Ads" while PlayerFive was banned
- **WHEN** the maintainer lifts PlayerFive's ban
- **THEN** the page says "PlayerFive can make tools again, and theirs read players again."
- **AND** "Example Ads" may read PlayerSix again

### Requirement: REVIEW-014 Only the maintainer reviews tools and bans makers
Approving, rejecting, banning, lifting a ban and reading the list of bans MUST be refused to anyone but the maintainer
with "That tool doesn't exist, or isn't yours.", and the review queue and the list of every tool MUST answer no tools
to anyone else.

#### Scenario: a player sends an approval
- **GIVEN** PlayerOne is signed in and is not the maintainer
- **WHEN** an approval of their own tool "Example Planner" is sent as PlayerOne
- **THEN** it is refused with "That tool doesn't exist, or isn't yours."
- **AND** "Example Planner" stays awaiting review
