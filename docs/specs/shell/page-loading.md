---
prefix: PAGE
claims:
  routes: [/not-found, "/{*NotFoundPath}", /Error]
---
# Page loading - the first response, the live connection, reconnecting and error pages

## Purpose

Every page drawn under the app bar - every page except the Welcome page (`/Welcome`, also at `/Login`), a recap (see
DECK-016), `/Privacy`, the error page and the storybook (see NAV-001) - arrives in two steps. The first response is
real HTML: the app bar with its panel and menus, the bottom nav, and, on a handful of pages, the page's whole content.
A live connection to the server then opens, and brings to life what needs it: the menu's import and the buttons inside
the pages that run on it. This spec says what works before that connection is up and while it is down, what the
reconnect card says, what an address no page answers gets back, and what a player sees when the server fails. It also
covers the assets and headers every response carries. The theme a page wears (see THEME-002), its head (see SEO-001),
the search itself (see SEARCH-015) and what the menu holds (see NAV-023) have specs of their own. Two outside services
are loaded on every page under the app bar, Google Fonts and, on the live site, Microsoft Clarity; their behavior is not
described here.

## Requirements

### Requirement: PAGE-001 The first response carries the app bar
Every page under the app bar MUST arrive in its first response with the app bar, the menu, the mix pill, the avatar
menu and the bottom nav as real HTML, already in the theme the page wears (see THEME-002), and MUST NOT be drawn a
second time when its live connection opens.

#### Scenario: a visitor on a slow connection
- **GIVEN** a visitor opens `/TierLists`
- **WHEN** the first response arrives, before the live connection is up
- **THEN** the app bar and the bottom nav are on screen in the theme the page wears, and the menu opens

### Requirement: PAGE-002 A few pages arrive whole, the rest fill in when the connection is up
The pages in the table MUST arrive with their content in the first response and MUST NOT need the live connection
to show it, apart from the parts a page's own spec names as waiting for it (the chart page's are in CPAGE-008);
every other page under the app bar MUST show its content only once its live connection is up. Every
page under the app bar MUST open a live connection, the pages in the table included.

| Page | Address |
|---|---|
| The chart page | `/Charts/{MixSlug}/{SongSlug}/{DifficultySlug}` |
| Charts | `/Charts` (see CHLIST-009) |
| Songs | `/Songs`, `/Songs/{song}` (see SONGPAGE-009) |
| Song Artists and Step Artists | `/Artists`, `/Artists/{artist}`, `/StepArtists`, `/StepArtists/{artist}` (see ARTIST-009) |
| Weekly Charts | `/WeeklyCharts` |
| Sessions | `/Player/{UserIdParam:guid}/Sessions` (what each part waits for is in SESSION-025) |
| Tier Lists, for a visitor who is not signed in | `/TierLists`, `/TierLists/{ChartTypeRoute}/{LevelRoute}` (what each part waits for is in TIERS-028) |
| Mixes | `/Mixes`, `/Mixes/{mix}`, `/Mixes/{mix}/{version}` (see MIXPAGE-010) |
| PIU Scores Leaderboards | `/Leaderboards`, `/Leaderboards/Rankings`, `/Leaderboards/Challenges`, `/Leaderboards/Numbers`, `/Leaderboards/Numbers/{Number}`, `/Leaderboards/HowItsCounted` |
| PUMBILITY Calculator | `/PumbilityCalculator`, `/PumbilityCalculator/{MixSlug}` (see PMBCALC-005) |
| Phoenix Score Calculator | `/PhoenixCalculator`, `/PhoenixCalculator/{MixSlug}` (see PSCALC-006) |
| March of Murlocs season | `/MarchOfMurlocs`, `/MarchOfMurlocs/{SeasonId}` |
| March of Murlocs rules | `/MarchOfMurlocs/Rules` |
| The 404 page | any address no page answers (see PAGE-009) |

#### Scenario: a reader that runs no script
- **GIVEN** a reader that runs no script requests the chart page of Conflict S20
- **WHEN** the first response arrives
- **THEN** the chart's name and its content are in the HTML

#### Scenario: a page that runs on the connection
- **GIVEN** a visitor opens `/Titles`
- **WHEN** the first response arrives, before the live connection is up
- **THEN** the app bar is on screen and the titles are not

### Requirement: PAGE-003 Scrolling, links, the menu and the search work without the live connection
Before a page's live connection is up, and while it is down, scrolling, every link, the bottom nav, the panel with its
menu and its search, and the mix pill's and the avatar's menus (see NAV-025) MUST work, on every screen; the search's
players alone need the server to be in reach (see SEARCH-022). The menu's import (see MENUIMP-013) and the buttons
inside a page that runs on the connection MUST work only while it is up.

#### Scenario: following a menu link during an outage
- **GIVEN** PlayerOne's live connection on `/TierLists` has dropped
- **WHEN** they open the menu and pick a link
- **THEN** the linked page loads

#### Scenario: searching before the page is connected
- **GIVEN** a visitor has just opened `/TierLists`, and its live connection is not up yet
- **WHEN** they type "d22" in the search and press Enter, or Go on a phone
- **THEN** `/TierLists/Double/22` loads

### Requirement: PAGE-004 Every link click is a full page load
Every link click inside the site MUST load the linked page as a new document, never by patching the page in place.

#### Scenario: from the tier list to Weekly Charts
- **GIVEN** a visitor is on `/TierLists`
- **WHEN** they click a link to `/WeeklyCharts`
- **THEN** the browser loads `/WeeklyCharts` as a new page, with its own first response and live connection

### Requirement: PAGE-005 A dropped connection is retried twelve times in about twenty-five seconds
When a page's live connection drops, the page MUST try to reconnect up to twelve times: the first four attempts at
once, then one every three seconds; when all twelve fail, the card MUST offer to try again (see PAGE-006).

#### Scenario: a brief drop
- **GIVEN** PlayerTwo's phone loses its connection to the site for eight seconds while on `/Charts`, and the server keeps running
- **WHEN** the connection comes back
- **THEN** one of the three-second attempts reconnects the page
- **AND** the card goes away

### Requirement: PAGE-006 The reconnect card says what still works and what to press
While a page's live connection is in trouble, a card MUST show in the corner under the app bar, leaving the page
uncovered and undimmed, and MUST read as the table says for the connection's state; the card MUST be hidden while the
connection is up. While the menu's panel is open the card MUST stand at the bottom right, and an open sheet MUST cover
it (see NAV-026, NAV-029). While a dialog is open that keeps the rest of the page from being pressed, such as Chart
Details or a sheet of `/Account` (see ACCOUNT-021), the card MUST stand on top of it, at the bottom right, and its button
MUST answer. What's typed in that dialog MUST still be there once the connection is back.

| The live connection | Title | Second line | Button |
|---|---|---|---|
| is reconnecting | "Reconnecting…", with a spinner | "Scrolling and links still work. Buttons don't." | none |
| is reconnecting, past the first attempts | "Reconnecting…", with a spinner | "Scrolling and links still work. Buttons don't.", then "Attempt {0} of {1}" with the attempt and 12 | none |
| ran out of attempts | "Couldn't reconnect." | "Scrolling and links still work. Buttons need a reconnect." | "Try again": reconnects, or resumes the session when the server paused it |
| was paused by the server | "Session paused." | "Scrolling and links still work. Resume to use buttons." | "Resume" |
| could not be resumed | "Couldn't resume the session." | "Scrolling and links still work. Buttons need a reload." | "Reload the page" |
| was refused by the server | "Your session ended." | "Scrolling and links still work. Buttons need a reload." | "Reload the page" |

#### Scenario: a laptop wakes from sleep
- **GIVEN** PlayerOne's laptop slept for two hours on `/Charts`
- **WHEN** it wakes and the server refuses the old connection
- **THEN** the card reads "Your session ended." and "Scrolling and links still work. Buttons need a reload."
- **AND** "Reload the page" reloads `/Charts`

#### Scenario: a setting open on a phone
- **GIVEN** PlayerTwo has Site colors open in the sheet of `/Account` on a phone
- **WHEN** the live connection is lost for good
- **THEN** the card reads "Couldn't reconnect." on top of the sheet
- **AND** "Try again" can be pressed

### Requirement: PAGE-007 The server keeps a dropped page for up to an hour
The server MUST keep a page whose live connection dropped for up to one hour, so that a reconnect within that time
brings the page back as it was; a reconnect after the hour MUST be refused. A page that resumes (see PAGE-006) MUST keep
its tab's title: the one its first response carried (see SEO-001), or the one its live part has set since.

#### Scenario: back within the hour
- **GIVEN** PlayerThree's phone lost signal on a filled-in form for twenty minutes
- **WHEN** they press "Try again"
- **THEN** the page reconnects with what they had typed still in the form

#### Scenario: a tab that slept
- **GIVEN** PlayerOne left `/WeeklyCharts` open in a tab named "Weekly Charts | PIU Scores", and the server paused it
- **WHEN** they press "Resume"
- **THEN** the tab still reads "Weekly Charts | PIU Scores"

### Requirement: PAGE-008 A failure inside the live connection shows the error bar
Where the site runs outside development (`ASPNETCORE_ENVIRONMENT`), the error bar a failure inside a page's live
connection brings up MUST read "An error has occurred. This application may no longer respond until reloaded.",
in English in every locale, with a "Reload" link and a ✕, and MUST NOT carry the failure's own text.

#### Scenario: a page fails mid-click
- **GIVEN** a button on `/TierLists` fails on the server
- **WHEN** PlayerTwo presses it
- **THEN** the error bar reads "An error has occurred. This application may no longer respond until reloaded."

### Requirement: PAGE-009 An address no page answers gets a true 404 with the MISS page
An address that no page, API endpoint or file answers, other than those PAGE-011 names, MUST be answered as not
found, with the 404 page under the app bar, as the table says; the words "MISS" and "CREDIT(S) 404 [4/0]" and the
picture's description MUST stay in English in every locale, and the rest of the page MUST be in the reader's
language (see LANG-002). The 404 page opened at its own address `/not-found` MUST show the same page, answered as a
success.

| On the 404 page | What it shows |
|---|---|
| The line above the picture | "404 — Page not found" |
| The picture | the "Why Don't You Get Up and Dance, Man?" title screen with a MISS judgment over it |
| The line under it | "There's nothing at this address — it may have moved with a mix, or it never existed. The search knows every chart." |
| "Find a chart" | opens the search (see PAGE-010) |
| "Home" | a link to `/` (see WELCOME-001) |
| "Tier Lists" | a link to `/TierLists` |
| The foot | "CREDIT(S) 404 [4/0]" |

#### Scenario: a mistyped address
- **GIVEN** a visitor follows a link to `/this-route-does-not-exist`
- **WHEN** the page loads
- **THEN** the answer is not found
- **AND** the 404 page shows under the app bar with "404 — Page not found"

### Requirement: PAGE-010 The 404 page's Find a chart opens the search
"Find a chart" MUST open the panel with the cursor in the search box (see NAV-025), on every screen and before the
page's live connection is up.

#### Scenario: on a phone
- **GIVEN** a visitor on a phone is on the 404 page
- **WHEN** they press "Find a chart"
- **THEN** the sheet is open with the cursor in its search box

### Requirement: PAGE-011 Addresses under api/ and dev/ get a bare 404
An unanswered address whose path starts with the segment `api` or `dev`, in any letter case, MUST be answered as not
found without the 404 page; what the API answers there is stated by the API conventions (see APICONV-007).

#### Scenario: a tool asks for an endpoint that does not exist
- **GIVEN** a partner tool requests `/api/v2/no-such-endpoint`
- **WHEN** the request is answered
- **THEN** the answer is not found
- **AND** it carries no 404 page

### Requirement: PAGE-012 A page that cannot find what its address names answers with the 404 page
A page whose address names a chart, a mix or another subject that does not exist MUST answer as not found with the
404 page, as PAGE-009 describes, except the addresses in the table; each page's own spec says which addresses it
cannot answer (the chart page's: see CPAGE-003).

| Address | Answers instead |
|---|---|
| `/Songs/{song}`, `/Artists/{artist}`, `/StepArtists/{artist}`, `/Mixes/{mix}` or `/Mixes/{mix}/{version}` for a name there isn't | still not found, with "Nothing at this address" and a way to all songs in place of the 404 page |
| `/MixChanges/{from}/{to}` with a slug that names no mix | the page of the mix in view (see MIXPAGE-009) |
| `/Randomizer/Live/{Slug}` for a draw that does not exist | its own message, as a page that succeeded (see SPECTATE-008) |
| `/Tournament/{TournamentId}/Match/{Slug}` for a match that does not exist | the tournament's page (see TDRAW-021) |
| `/MarchOfMurlocs/{SeasonId}` or `/MarchOfMurlocs/Session/{id}` for one that does not exist | as a page that succeeded (see MOM-022, MOMBRK-001) |

#### Scenario: an unknown chart
- **GIVEN** no song named "no-such-song" is in the Phoenix catalog
- **WHEN** a visitor opens `/Charts/phoenix/no-such-song/s20`
- **THEN** the answer is not found
- **AND** the 404 page shows under the app bar

### Requirement: PAGE-013 Outside development a server failure answers with the error page
Where the site runs outside development (`ASPNETCORE_ENVIRONMENT`), a request the server fails on MUST be answered
as a server error (500) with the error page at `/Error` - an API request too (see APICONV-006) - and the error page
MUST NOT be kept by a browser or any cache. The error page MUST read as the table says, in English in every locale,
and MUST carry no app bar.

| On the error page | What it shows |
|---|---|
| Heading | "Error." |
| Under it | "An error occurred while processing your request." |
| Request ID | "Request ID:" and an id for the failed request, when that request was a GET; nothing for any other method |
| The rest | a "Development Mode" section explaining that the development environment shows detailed information |

#### Scenario: a page fails before its first response
- **GIVEN** the database is unreachable when a visitor opens the chart page of Conflict S20
- **WHEN** the server fails building the page
- **THEN** the visitor sees the error page, "Error." and "An error occurred while processing your request."
- **AND** a request ID

### Requirement: PAGE-014 An error never shows a player its stack trace
The error page and the error bar MUST NOT show the failure's own text, and pages outside the maintainer's admin pages
MUST NOT show a stack trace.

#### Scenario: a failure on a public page
- **GIVEN** a request for `/WeeklyCharts` fails with a database timeout
- **WHEN** the visitor sees the error page
- **THEN** no exception message or stack trace is on it

### Requirement: PAGE-015 Stylesheets and scripts are never served stale
Every stylesheet and script the site ships MUST be requested under a name that carries a hash of its content, so a
release that changes a file changes its address and no browser can serve the old copy; the framework's own boot
script is the one exception.

#### Scenario: a release changes the site's stylesheet
- **GIVEN** PlayerOne's browser holds yesterday's stylesheet
- **WHEN** they open `/TierLists` after a release that changed it
- **THEN** the page asks for the stylesheet under its new name and gets the new copy

### Requirement: PAGE-016 The site answers over HTTPS
A request over plain HTTP MUST be redirected to HTTPS, and where the site runs outside development
(`ASPNETCORE_ENVIRONMENT`), answers over HTTPS MUST tell the browser to use HTTPS for the site from then on
(`Strict-Transport-Security`).

#### Scenario: an old http link
- **GIVEN** a forum post links to the site over plain HTTP
- **WHEN** a visitor follows it
- **THEN** they are redirected to the same address over HTTPS

### Requirement: PAGE-017 Every answer carries the baseline security headers
Every answer the site gives without a server failure MUST carry the headers in the table.

| Header | Value | What it does |
|---|---|---|
| `X-Content-Type-Options` | `nosniff` | a browser takes a file as the type the site says it is |
| `Referrer-Policy` | `strict-origin-when-cross-origin` | another site is told only the site's address, never the page's |
| `X-Frame-Options` | `DENY` | no site can show a PIU Scores page inside its own |

#### Scenario: another site frames a page
- **GIVEN** a page elsewhere embeds `/TierLists` in a frame
- **WHEN** the browser loads it
- **THEN** the browser refuses to show it

### Requirement: PAGE-018 Every page under the app bar loads its typeface and analytics from outside
Every page under the app bar MUST load the Roboto typeface from Google Fonts, for every visitor, signed in or not, and
where the site runs in production (`ASPNETCORE_ENVIRONMENT`), and nowhere else, the Microsoft Clarity analytics script.

#### Scenario: a first visit
- **GIVEN** the site runs in production, and a visitor has never opened it
- **WHEN** they open `/TierLists`
- **THEN** the page asks Google Fonts for Roboto
- **AND** it loads the Microsoft Clarity script

#### Scenario: a copy on a developer's machine
- **GIVEN** the site runs in development
- **WHEN** someone, or a browser test, opens `/TierLists`
- **THEN** the page doesn't load the Microsoft Clarity script

### Requirement: PAGE-019 The site says whether it's up, and which build is running
`GET /health` MUST answer anybody, on the live site too, with `status` and `commit`: the commit the running build was made
from. `status` MUST be `Healthy`, with `200`, when the database answered a question within five seconds, and `Unhealthy`,
with `503`, when it didn't. The answer MUST say nothing else, no error among it.

#### Scenario: right after a deploy
- **GIVEN** a build of commit `4f2c81d` has just been deployed, and the database answers
- **WHEN** somebody opens `/health`
- **THEN** the answer is `200`, with `Healthy` and `4f2c81d`
