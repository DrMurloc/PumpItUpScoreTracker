---
prefix: RECENT
---
# Recent pages - where you were, kept on your device

## Purpose

A player goes back to the same few pages, and to the same few folders of the tier lists. So before anything is typed,
the panel the search and the menu share shows the pages and the folders they opened last, one press away. Both are kept
in the browser and nowhere else, a list for each account, and go when the player signs out. Songs, charts and other
players are not kept: those are found by typing. This spec says what is kept, what is shown and how it goes. The panel
itself (see NAV-026, NAV-029), what an empty box offers somebody who has been nowhere yet (see SEARCH-014) and what
typing finds (see SEARCH-015) are stated elsewhere.

## Requirements

### Requirement: RECENT-001 An empty box shows the pages you opened last
While the search box is empty, the panel MUST show under "Recent pages" the five pages opened last, or four below 700
pixels wide, the newest first and each page once, whether or not the page's live connection is up. A row MUST show the
page's icon and name and where it lives, as a page the search finds does (see SEARCH-017), and a community's
leaderboard the community's name and "Leaderboard". With no page to show, the heading MUST NOT be shown.

#### Scenario: back to PUMBILITY
- **GIVEN** PlayerOne opened `/Titles`, then `/Pumbility`, then `/WeeklyCharts`
- **WHEN** they press Ctrl+K on `/WeeklyCharts`
- **THEN** "Recent pages" lists PUMBILITY, then Titles
- **AND** PUMBILITY is marked, so Enter goes back to it (see SEARCH-025)

### Requirement: RECENT-002 And the tier list folders, as one row of balls
Under the pages the panel MUST show "Recent folders": one row holding the difficulty balls of the tier list folders
opened last, the newest first and each once, as many as the table says. A ball MUST open its folder, as taking the
folder's row does (see SEARCH-026). With no folder to show, the row and its heading MUST NOT be there.

| Screen | Folders |
|---|---|
| below 700 pixels | 6 |
| 700 to 1059 pixels | 5 |
| 1060 to 1359 pixels | 6 |
| 1360 pixels and up | 7 |

#### Scenario: three folders in one evening
- **GIVEN** PlayerOne has opened Singles 21, Doubles 22 and Doubles 23, in that order, and is on `/Charts` now
- **WHEN** they open the panel
- **THEN** "Recent folders" is one row reading D23, D22, S21

### Requirement: RECENT-003 What is kept
Opening a page the search knows (see SEARCH-017) MUST keep it as the newest, however the player got there - from the
panel, by a link or by its address - and as the table says. The twenty newest pages and the twenty newest folders MUST
be kept.

| Opened | Kept |
|---|---|
| a page of the menu, or another page the search finds | that page |
| a community's leaderboard | a page of its own for each community |
| a tier list folder | that folder, never a page |
| Tier Lists itself, on a mix whose folders have addresses (see RECENT-004) | nothing |
| a part of a page, reached by a `#` in its address, such as Daily Step | the page it is on |
| Home | nothing |

#### Scenario: a community's board
- **GIVEN** PlayerTwo opened Example Crew's leaderboard from a link in a chat
- **WHEN** they open the panel on `/Charts`
- **THEN** "Recent pages" lists Example Crew, marked "Leaderboard"

### Requirement: RECENT-004 A folder picked on the page is kept too
A folder reached without a page load, by the tier list's own folder picker or its ◄ and ► (see TIERS-003), MUST be kept
as one opened by its address is. On a mix with legacy scoring, whose tier lists write no address (see TIERS-021), a
folder MUST NOT be kept.

#### Scenario: stepping through two folders
- **GIVEN** PlayerThree opened Doubles 20 on Phoenix 2 and pressed ► to Doubles 21
- **WHEN** they open the panel
- **THEN** "Recent folders" holds D20

### Requirement: RECENT-005 What is never kept
The addresses below MUST NOT be kept, so none of them can come up on a screen somebody else is looking at.

| Never kept | Such as |
|---|---|
| a song or a chart | a chart's page |
| another player | their player page, their Sessions page |
| the ways in and out | sign-in, account setup, signing out |
| an address that is a secret | an invite to a community, a link that makes its reader a tournament's staff |
| what is no page to go back to | the 404 page, the error page, an admin page |

#### Scenario: an invite link
- **GIVEN** PlayerFour opened an invite link to Example Crew
- **WHEN** they open the panel on the next page
- **THEN** "Recent pages" does not list the invite

### Requirement: RECENT-006 The page you are on is not in either list
The page or the folder the player is on MUST be left out of what is shown, and the next newest one MUST take its spot.

#### Scenario: on the folder itself
- **GIVEN** PlayerOne's newest folders are Singles 21, Doubles 22 and Singles 22, and they are on `/TierLists/Single/21`
- **WHEN** they open the panel
- **THEN** "Recent folders" starts with D22

### Requirement: RECENT-007 A page is shown the way it is today
The names on the rows MUST be read when they are shown, in the page's language. A page or a folder the mix in view does
not have, and a Private community the player has left, MUST be left out, and MUST be back once it can be opened again.

#### Scenario: PUMBILITY on XX
- **GIVEN** PlayerOne's newest pages are PUMBILITY and Titles, both opened on Phoenix 2
- **WHEN** they switch to XX and open the panel on `/Charts`
- **THEN** "Recent pages" lists Titles and not PUMBILITY

### Requirement: RECENT-008 Kept in this browser, a list for each account
Both lists MUST be kept in the browser alone: PIU Scores MUST NOT be sent them, and they MUST NOT follow the player to
another device. Each account MUST have its own lists and see no other's, and visitors who have not signed in MUST share
one of their own. A browser that keeps nothing, as some private windows do, MUST show what somebody who has been
nowhere sees.

#### Scenario: two players on one computer
- **GIVEN** PlayerFive used this browser, closed it without signing out, and their sign-in has ended since
- **WHEN** PlayerSix signs in on it and opens the panel
- **THEN** nothing PlayerFive opened is listed

### Requirement: RECENT-009 One page can be taken out
Each row of "Recent pages" MUST carry an ✕, "Forget {page}", shown while the row is marked and always below 960 pixels
wide, that takes that page out at once without opening it. Delete MUST do the same to the marked row while the box is
empty. The next newest page MUST take its spot, and a page taken out MUST be kept again the next time it is opened.

#### Scenario: taking one out
- **GIVEN** PlayerOne's "Recent pages" lists PUMBILITY, Titles and Rivals
- **WHEN** they press the ✕ on Titles
- **THEN** it lists PUMBILITY and Rivals, and the panel is still open

### Requirement: RECENT-010 Clear takes out everything
"Clear", beside "Recent pages", or beside "Recent folders" when no page is listed, MUST empty both lists of this
account in this browser at once.

#### Scenario: a clean start
- **GIVEN** PlayerOne's panel lists five pages and four folders
- **WHEN** they press Clear
- **THEN** neither list is shown, and "Start here" is (see SEARCH-014)

### Requirement: RECENT-011 Signing out empties them
Every way of signing out of a browser MUST empty the account's two lists there: Logout, wherever it is pressed (see
SIGNIN-011), confirming the account's deletion (see DELDATA-013), and a merge that keeps the other account (see
MERGE-012). The lists of other accounts and of visitors MUST stay.

#### Scenario: the arcade's computer
- **GIVEN** PlayerFive opened four pages on a shared computer
- **WHEN** they sign out, and later sign in there again
- **THEN** none of the four is listed
